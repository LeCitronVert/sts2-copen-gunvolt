using MegaCrit.Sts2.Core.Entities.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Bullit Dash: your next Razor damage applies Razor Sliced twice. One stack per Razor card play
/// (see <see cref="Helpers.RazorHelper"/>).
/// </summary>
public class BullitDashPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
