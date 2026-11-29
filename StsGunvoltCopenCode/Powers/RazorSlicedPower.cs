using MegaCrit.Sts2.Core.Entities.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Applied by Razor damage. Each 3 stacks applied are consumed for 1 Vulnerable (see <see cref="Helpers.RazorHelper"/>).
/// </summary>
public class RazorSlicedPower : StsGunvoltCopenPower
{
    public const int StacksPerVulnerable = 3;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
