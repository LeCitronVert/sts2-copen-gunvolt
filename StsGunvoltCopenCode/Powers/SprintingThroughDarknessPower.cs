using MegaCrit.Sts2.Core.Entities.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Sprinting Through Darkness: while Gunvolt is Tagged-In, he gathers Kudos for Copen (with his own unblocked hit count)
/// and gives them to Copen when Copen Tags-In (<see cref="EpKudos"/>). Doesn't stack.
/// </summary>
public class SprintingThroughDarknessPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}
