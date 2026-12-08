using MegaCrit.Sts2.Core.Entities.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Asimov's Septimal Surge (his second phase; Gunvolt's Septimal Surge icon). A marker: casting it doubled his
/// Strength and Dexterity and gave him Plating (Monsters/Asimov.cs); while his Plating holds he doesn't Block, and his
/// attacks are fiercer.
/// </summary>
public class AsimovSeptimalSurgePower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => "septimal_surge_power.png".PowerImagePath();
    public override string CustomBigIconPath => "septimal_surge_power.png".BigPowerImagePath();
}
