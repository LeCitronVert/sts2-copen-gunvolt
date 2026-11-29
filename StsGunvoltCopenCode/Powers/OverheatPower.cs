using MegaCrit.Sts2.Core.Entities.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// EP cards can't be played. For the duo it lasts until EP is full again (<see cref="EpKudos.GainEp"/>); for other
/// characters it counts down each turn (<see cref="EpKudos.OnTurnStart"/>).
/// </summary>
public class OverheatPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
