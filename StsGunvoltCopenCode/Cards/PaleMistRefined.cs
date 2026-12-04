using MegaCrit.Sts2.Core.Entities.Creatures;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// 88th Rite - Pale Mist Refined: deal 99 (120) damage to ALL enemies. Kirin XX dashes through them all, then the
/// mist of slashes falls on them (<see cref="KirinRiteFx.PaleMistRefined"/>).
/// </summary>
public class PaleMistRefined() : KirinRite(99, 21)
{
    protected override string HitVfx => "vfx/vfx_giant_horizontal_slash";

    protected override Task Perform(Creature owner, IReadOnlyList<Creature> enemies, Func<Task> strike) =>
        KirinRiteFx.PaleMistRefined(owner, enemies, IpKirinXxPower.Tint, strike);
}
