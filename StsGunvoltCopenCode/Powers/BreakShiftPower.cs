using MegaCrit.Sts2.Core.Entities.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Break Shift: Razor Sliced no longer turns into Vulnerable, and is gone at the start of the enemy's turn unless it or
/// Tag was applied to that enemy during the turn. Copen's Razor damage to an enemy with Razor Sliced deals additional
/// damage equal to its Razor Sliced x this power's amount, and consumes it (<see cref="Helpers.RazorHelper"/>).
/// </summary>
public class BreakShiftPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
