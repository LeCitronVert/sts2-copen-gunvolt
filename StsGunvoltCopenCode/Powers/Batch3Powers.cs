using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

// ── Temporary Strength / Thorns ──────────────────────────────────────────────

/// <summary>
/// Gives (or takes, <see cref="IsPositive"/> false) <c>Amount</c> of <typeparamref name="T"/> until the end of the
/// owner's turn, like the game's temporary Strength powers.
/// </summary>
public abstract class GvcTemporaryPower<T> : StsGunvoltCopenPower where T : PowerModel
{
    protected virtual bool IsPositive => true;
    private int Sign => IsPositive ? 1 : -1;

    public override PowerType Type => IsPositive ? PowerType.Buff : PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        await PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), target, Sign * amount, applier, cardSource, silent: true);
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this || amount == Amount) return;
        await PowerCmd.Apply<T>(choiceContext, Owner, Sign * amount, applier, cardSource, silent: true);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        Flash();
        var amount = Amount;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<T>(choiceContext, Owner, -Sign * amount, Owner, null);
    }
}

/// <summary>Rolling Ripper: Strength until the end of your turn.</summary>
public class RollingRipperPower : GvcTemporaryPower<StrengthPower>;

/// <summary>Optic Barrier: Thorns until the end of your turn.</summary>
public class OpticBarrierPower : GvcTemporaryPower<ThornsPower>;

/// <summary>Lightning Assault: the enemy loses Strength until the end of its turn.</summary>
public class LightningAssaultPower : GvcTemporaryPower<StrengthPower>
{
    protected override bool IsPositive => false;
}

/// <summary>
/// Shroud Spear: the enemy has lost <c>Amount</c> Strength for <see cref="TurnsLeft"/> of its turns (counted at the
/// end of each of them); it gets it back when this ends. A new Shroud Spear adds its Strength loss and keeps the
/// longer duration.
/// </summary>
public class ShroudSpearPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public int TurnsLeft { get; set; } = 1;

    public override async Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), target, -amount, applier, cardSource, silent: true);
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this || amount == Amount) return;
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -amount, applier, cardSource, silent: true);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        TurnsLeft--;
        if (TurnsLeft > 0) return;
        Flash();
        var amount = Amount;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, amount, Owner, null);
    }
}

// ── Gunvolt ──────────────────────────────────────────────────────────────────

/// <summary>
/// Arc Unleash (Oversurge, Gunvolt): Copen's Attacks consume 10 EP but deal <c>Amount</c> more damage (Overheating
/// after the card if there wasn't enough EP). While Overheated they're normal attacks. Other characters: all their
/// Attacks.
/// </summary>
public class ArcUnleashPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public const int EpCost = 10;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private int _pendingOverheat;
    private CardModel? _charged;

    /// <summary>Whether <paramref name="card"/> is played by Copen (after its own Tag-In).</summary>
    private bool IsCopenAttack(CardModel card)
    {
        if (card.Owner?.Creature != Owner || card.Type != CardType.Attack) return false;
        var player = card.Owner;
        if (!DuoSave.IsDuo(player)) return true;
        var member = (card as GvcCard)?.TagsIn ?? DuoSave.Active(player);
        return member == DuoMember.Copen;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (!IsCopenAttack(card) || card.Owner is not { } player || EpKudos.IsOverheated(player)) return Task.CompletedTask;
        Flash();
        _charged = card;
        _pendingOverheat = EpKudos.PayEp(player, EpCost);
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || cardSource == null || cardSource != _charged) return 0m;
        return Amount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card != _charged || cardPlay.Card.Owner is not { } player) return;
        _charged = null;
        var turns = _pendingOverheat;
        _pendingOverheat = 0;
        await EpKudos.EnterOverheat(choiceContext, player, turns);
    }
}

/// <summary>
/// Memoria of He (Lumen's Song, Gunvolt): Gunvolt's Strike cards deal double damage, for <c>Amount</c> turns. Paused
/// while Gunvolt is Tagged out (it's his buff).
/// </summary>
public class MemoriaOfHePower : TurnsPower
{
    public override PowerType Type => PowerType.Buff;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || cardSource == null) return 1m;
        return cardSource.Tags.Contains(CardTag.Strike) ? 2m : 1m;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}

// ── Both ─────────────────────────────────────────────────────────────────────

/// <summary>
/// Indigo Duet (Lumen and Lola's Song): for <c>Amount</c> turns, whoever Tags-In gains <see cref="Strength"/> Strength
/// and 1 Dexterity (<see cref="DuoTagIn.TagIn"/>). Sung for both, so it isn't paused by Tag-Ins.
/// </summary>
public class IndigoDuetPower : TurnsPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;

    /// <summary>Strength per Tag-In (the highest Indigo Duet played).</summary>
    public int Strength { get; set; } = 1;

    public const int Dexterity = 1;

    public async Task OnTagIn(PlayerChoiceContext choiceContext)
    {
        if (Amount <= 0) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Strength, Owner, null);
        await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, Dexterity, Owner, null);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Djinn's Wish (the Djinn's Song): the next KO this fight is guaranteed to trigger Anthem
/// (<see cref="DuoTagIn.DecideOnDeath"/>), and until then, gain <c>Amount</c> Vigor at the start of each turn.
/// </summary>
public class DjinnsWishPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Amount <= 0) return;
        Flash();
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner, Amount, Owner, null);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Fateful Reincarnation (Lumen's Song, Gunvolt): for <c>Amount</c> turns, Gunvolt deals double damage, his EP costs
/// are 0 (<see cref="EpKudos.EffectiveEpCost"/>) and he can't lose HP. Paused while he's Tagged out (it's his buff).
/// When it ends, Gunvolt is KO'd (no Anthem) and plays Vanishing World (<see cref="VanishingWorld"/>), which kills
/// everyone. Other characters: no KO first, they just play Vanishing World.
/// Gunvolt turns berserk, floating, with the Anthem aura, while it lasts (<see cref="DuoVisuals"/>).
/// </summary>
public class FatefulReincarnationPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && target != Owner ? 2m : 1m;

    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource) =>
        CombatManager.Instance.IsInProgress && target == Owner ? 0m : amount;

    public override decimal ModifyDamageCap(Creature? target, ValueProp props, Creature? dealer, CardModel? cardSource,
        CardPlay? cardPlay) =>
        target == Owner ? 0m : decimal.MaxValue;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        if (Amount > 1)
        {
            await PowerCmd.Decrement(this);
            return;
        }
        await Finale(choiceContext);
    }

    private async Task Finale(PlayerChoiceContext choiceContext)
    {
        if (Owner.Player is not { } player || Owner.CombatState is not { } combatState) return;
        // Vanishing World starts right away: its song, no HUD (not even the card being played)
        SongMusic.PlayForced("vanishing_world");
        SkillFx.HideCombatUi();
        await PowerCmd.Remove(this);

        // Gunvolt goes down and Copen Tags-In at once (no KO animation: Gunvolt reappears in the middle of the
        // screen for Vanishing World). With Copen already KO'd, he stays up and dies with everyone else.
        var duo = DuoSave.IsDuo(player);
        if (duo && DuoSave.Active(player) == DuoMember.Gunvolt && !DuoTagIn.IsKnockedOut(player, DuoMember.Copen))
        {
            DuoTagIn.KnockOutActive(player);
        }

        var vanishingWorld = combatState.CreateCard<VanishingWorld>(player);
        await CardCmd.AutoPlay(choiceContext, vanishingWorld, null);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}
