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

#if STS2_BETA
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
        =>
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
