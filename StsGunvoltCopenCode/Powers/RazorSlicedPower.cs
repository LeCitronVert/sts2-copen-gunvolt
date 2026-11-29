using MegaCrit.Sts2.Core.Entities.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Applied by Razor damage. Each 3 stacks applied are consumed for 1 Vulnerable (Bullit Shift: 1 Strength for Copen
/// instead; Break Shift: not consumed). See <see cref="Helpers.RazorHelper"/>.
/// Loses 1 at the start of the enemy's turn unless the enemy got Razor Sliced or Tag that turn (<see cref="IDecayingEnemyPower"/>).
/// </summary>
public class RazorSlicedPower : StsGunvoltCopenPower, IDecayingEnemyPower
{
    public const int StacksPerVulnerable = 3;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public bool AppliedThisTurn { get; set; }
}
