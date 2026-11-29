using MegaCrit.Sts2.Core.Entities.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Bullit Shift: every 3 Razor Sliced applied give this power's amount of Strength to Copen instead of 1 Vulnerable to
/// the enemy (<see cref="Helpers.RazorHelper"/>).
/// </summary>
public class BullitShiftPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
