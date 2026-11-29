using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Gunvolt's Tag: Tagged enemies deal 1 less attack damage per Tag, up to <see cref="MaxTags"/> Tags.
/// Playing an Oversurge Attack or Skill consumes every Tag (<see cref="Singletons.DuoCombatSingleton.BeforeCardPlayed"/>).
/// </summary>
public class TagPower : StsGunvoltCopenPower
{
    public const int MaxTags = 3;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack()) return 0m;
        return -Amount;
    }

    /// <summary>Caps the Tags at <see cref="MaxTags"/>.</summary>
    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner || canonicalPower is not TagPower || amount <= 0m) return false;
        modifiedAmount = Math.Min(amount, Math.Max(0, MaxTags - Amount));
        return modifiedAmount != amount;
    }
}
