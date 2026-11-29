using MegaCrit.Sts2.Core.Entities.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Angelic Adept: your Oversurge cards no longer consume Tags (<see cref="Singletons.DuoCombatSingleton.BeforeCardPlayed"/>),
/// and each Tag also lowers the Tagged enemy's damage by 10% per stack (<see cref="TagPower"/>).
/// </summary>
public class AngelicAdeptPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public const decimal ReductionPerTag = 0.1m;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
