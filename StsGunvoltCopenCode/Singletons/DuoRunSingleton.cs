using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Singletons;

/// <summary>
/// The duo's hooks that the game routes through the run state (they run in and out of combat).
/// <see cref="DuoCombatSingleton"/> has the combat-only ones. A hook is only ever overridden in one of the two,
/// since run hooks also reach combat subscribers during combat.
/// </summary>
public class DuoRunSingleton() : CustomSingletonModel(HookType.Run)
{
    public override Task BeforeRoomEntered(AbstractRoom room)
    {
        foreach (var player in RunManager.Instance.DebugOnlyGetState()?.Players ?? [])
        {
            DuoHpMirror.EnsureSubscribed(player);
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCombatStart()
    {
        if (CombatManager.Instance.DebugOnlyGetState() is not { } combatState) return Task.CompletedTask;
        foreach (var player in combatState.Players)
        {
            DuoHpMirror.EnsureSubscribed(player);
            EpKudos.ResetForCombat(player);
        }
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        foreach (var player in room.CombatState.Players)
        {
            DuoTagIn.AfterCombat(player);
        }
        AnthemMusic.Stop();
        SongMusic.Stop();
        return Task.CompletedTask;
    }

    // ── KO and Anthem ────────────────────────────────────────────────────────

    public override bool ShouldDie(Creature creature)
    {
        if (creature.Player is not { } player || !DuoSave.IsDuo(player) || creature != player.Creature) return true;
        return DuoTagIn.DecideOnDeath(player) == DuoTagIn.DeathOutcome.None;
    }

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature.Player is { } player) await DuoTagIn.AfterDeathPrevented(player);
    }

    // ── Kudos loss ───────────────────────────────────────────────────────────

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!CombatManager.Instance.IsInProgress) return Task.CompletedTask;
        if (target.Player is not { } player || target != player.Creature) return Task.CompletedTask;
        if (result.UnblockedDamage <= 0 || !props.IsPoweredAttack()) return Task.CompletedTask;
        EpKudos.TakeKudosHit(player);
        return Task.CompletedTask;
    }

    // ── Rest sites ───────────────────────────────────────────────────────────

    /// <summary>
    /// Rest heals are scaled on the duo's combined max HP; <see cref="DuoHpMirror"/> then applies the heal to both.
    /// </summary>
    public override decimal ModifyRestSiteHealAmount(Creature creature, decimal amount)
    {
        if (creature.Player is not { } player || !DuoSave.IsDuo(player) || creature.MaxHp <= 0) return amount;
        DuoSave.EnsureInitialized(player);
        return amount * (creature.MaxHp + DuoSave.PartnerMaxHp[player]) / creature.MaxHp;
    }

    // ── Copen Lv. / Gunvolt Lv. ──────────────────────────────────────────────

    /// <summary>
    /// Level cards and Mighty GV never join the deck: they become a permanent damage bonus, or upgrades of every Oversurge
    /// card, instead.
    /// </summary>
    public override bool ShouldAddToDeck(CardModel card) => card is not (LevelCard or MightyGv);

    public override Task AfterAddToDeckPrevented(CardModel card)
    {
        if (card is LevelCard level) DuoSave.AddLevelBonus(card.Owner, level.Member, level.Percent);
        if (card is MightyGv mighty) mighty.UpgradeDeck();
        return Task.CompletedTask;
    }

    /// <summary>Every fight: the permanent damage bonuses show up as powers.</summary>
    public override async Task AfterRoomEntered(AbstractRoom room)
    {
        if (room is not CombatRoom combatRoom) return;
        foreach (var player in combatRoom.CombatState.Players)
        {
            await LevelCard.ApplyBonusPower(player, DuoMember.Copen, DuoSave.CopenLevelBonus[player]);
            await LevelCard.ApplyBonusPower(player, DuoMember.Gunvolt, DuoSave.GunvoltLevelBonus[player]);
        }
    }
}
