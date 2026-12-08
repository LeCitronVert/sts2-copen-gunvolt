using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Nova's Septimal Surge (his second phase; Gunvolt's Septimal Surge icon): <see cref="PsychoFusion"/> costs 1 more,
/// and Nova deals double damage.
/// </summary>
public class NovaSeptimalSurgePower : StsGunvoltCopenPower
{
    public const int PsychoFusionExtraCost = 1;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => "septimal_surge_power.png".PowerImagePath();
    public override string CustomBigIconPath => "septimal_surge_power.png".BigPowerImagePath();

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner ? 2m : 1m;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card is not PsychoFusion) return false;
        modifiedCost = originalCost + PsychoFusionExtraCost;
        return true;
    }
}
