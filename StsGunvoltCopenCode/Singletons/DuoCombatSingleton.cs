using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Singletons;

/// <summary>
/// The duo's combat-only hooks (the game only sends them to combat subscribers). See <see cref="DuoRunSingleton"/>
/// for the run-wide ones.
/// </summary>
public class DuoCombatSingleton() : CustomSingletonModel(HookType.Combat)
{
    // ── Kudos gains ──────────────────────────────────────────────────────────

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer?.Player is { } player && dealer == player.Creature && target.IsEnemy && result.UnblockedDamage > 0)
        {
            EpKudos.GainKudos(player, EpKudos.KudosPerDamage * result.UnblockedDamage,
                cardSource?.TitleLocString.GetFormattedText()
                ?? new LocString("static_hover_tips", "STSGUNVOLTCOPEN-KUDOS_CREDIT.damage").GetFormattedText());
        }
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0m) return Task.CompletedTask;

        // Debuff applied to an enemy
        if (power.Owner.IsEnemy && power.Type == PowerType.Debuff && applier?.Player is { } applierPlayer
            && applier == applierPlayer.Creature)
        {
            EpKudos.GainKudos(applierPlayer, EpKudos.KudosPerDebuff, power.Title.GetFormattedText());
        }

        // Razor Sliced / Tag applied: that enemy's stacks don't decay this turn
        if (power is IDecayingEnemyPower decaying && power.Owner.IsEnemy) decaying.AppliedThisTurn = true;

        // Buff gained (Tag-In moving buffs around doesn't count)
        if (power.Owner.Player is { } owner && power.Owner == owner.Creature && power.Type == PowerType.Buff
            && power is not INoKudosPower && !EpKudos.Get(owner).Swapping)
        {
            EpKudos.GainKudos(owner, EpKudos.KudosPerBuff, power.Title.GetFormattedText());
        }
        return Task.CompletedTask;
    }

    // ── EP ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Gunvolt Tagged-In: EP absorbs unblocked attack damage (<see cref="EpKudos.AbsorbDamage"/>). The game only calls
    /// this for real damage, never for previews, so spending EP here is safe.
    /// </summary>
#if STS2_BETA
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (!CombatManager.Instance.IsInProgress || amount < 1m || !props.IsPoweredAttack()) return amount;
        if (target.Player is not { } player || target != player.Creature || dealer == target) return amount;
        // Damage previews (beta) run this too: they show the absorption without spending EP
#if STS2_BETA
        var preview = timing != DamagePreviewTiming.None;
#else
        const bool preview = false;
#endif
        return amount - EpKudos.AbsorbDamage(player, (int)amount, preview);
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        foreach (var player in CombatManager.Instance.DebugOnlyGetState()?.Players ?? [])
        {
            await EpKudos.AfterAbsorb(player);
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await EpKudos.OnTurnStart(player, player.Creature.CombatState?.RoundNumber ?? 1);
    }

    /// <summary>Flashfield and co. go back to the hand unless the play Overheated (decided before the play).</summary>
    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources,
        CardLocation cardLocation)
    {
        // IP: Asimov, Azure Striker: Oversurge cards Exhaust
        if (card.Owner.Creature.GetPower<IpAsimovAzureStrikerPower>() is { } azure && azure.Affects(card))
        {
            return cardLocation with { pileType = PileType.Exhaust };
        }

        if (card is not (GvcCard gvcCard and IReturnsToHandUnlessOverheated)) return cardLocation;
        if (cardLocation.pileType != PileType.Discard) return cardLocation;
        if (EpKudos.IsOverheated(card.Owner) || EpKudos.WillOverheat(card.Owner, gvcCard.EpCost)) return cardLocation;
        return cardLocation with { pileType = PileType.Hand, position = CardPilePosition.Top };
    }

    // ── Tags ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Oversurge Attacks and Skills consume every Tag on the enemies before their effect (not with Angelic Adept, nor
    /// for the Oversurge cards that apply Tags).
    /// </summary>
    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card is not GvcCard { IsOversurge: true, AppliesTags: false } card) return;
        if (card.Type is not (CardType.Attack or CardType.Skill) || card.CombatState is not { } combatState) return;
        if (card.Owner.Creature.HasPower<AngelicAdeptPower>()) return;

        foreach (var enemy in combatState.Enemies.ToList())
        {
            if (enemy.GetPower<TagPower>() is { } tags) await PowerCmd.Remove(tags);
        }
    }

    // ── Razor Sliced / Tag decay ─────────────────────────────────────────────

    /// <summary>
    /// Start of the enemy's turn: an enemy that got neither Razor Sliced nor Tag during the player's turn loses 1 of
    /// each (Break Shift: all of its Razor Sliced).
    /// </summary>
    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Enemy) return;
        var breakShift = combatState.Players.Any(p => p.Creature.HasPower<BreakShiftPower>());
        foreach (var enemy in combatState.Enemies.ToList())
        {
            var sliced = enemy.GetPower<RazorSlicedPower>();
            var tags = enemy.GetPower<TagPower>();
            var refreshed = sliced is { AppliedThisTurn: true } || tags is { AppliedThisTurn: true };
            if (sliced != null) sliced.AppliedThisTurn = false;
            if (tags != null) tags.AppliedThisTurn = false;
            if (refreshed || enemy.IsDead) continue;

            if (sliced != null)
            {
                if (breakShift) await PowerCmd.Remove(sliced);
                else await PowerCmd.Decrement(sliced);
            }
            if (tags != null) await PowerCmd.Decrement(tags);
        }
    }
}
