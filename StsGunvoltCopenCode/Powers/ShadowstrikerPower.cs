using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Shadowstriker: the next card you play this turn is played <c>Amount</c> additional times. Gunvolt's muted blue
/// doubles stand at his sides until then (<see cref="SkillFx.ShowDoubles"/>). Never more than <see cref="MaxExtraPlays"/>
/// additional plays, however many times it's stacked.
/// </summary>
public class ShadowstrikerPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public const int MaxExtraPlays = 2;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>Caps the stacks at <see cref="MaxExtraPlays"/>.</summary>
    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner || canonicalPower is not ShadowstrikerPower || amount <= 0m) return false;
        modifiedAmount = Math.Min(amount, Math.Max(0, MaxExtraPlays - Amount));
        return modifiedAmount != amount;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner ? playCount + Math.Min(Amount, MaxExtraPlays) : playCount;

    public override async Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card.Owner.Creature == Owner) await PowerCmd.Remove(this);
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        SkillFx.ShowDoubles(Owner);
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) await PowerCmd.Remove(this);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SkillFx.HideDoubles(oldOwner);
        return Task.CompletedTask;
    }
}
