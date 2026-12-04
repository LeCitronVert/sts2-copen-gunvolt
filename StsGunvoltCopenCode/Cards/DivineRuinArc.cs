using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// 92nd Rite - Divine Ruin Arc: deal 50 (60) damage to ALL enemies. Kirin cleaves and her shockwave goes through
/// them all (<see cref="KirinRiteFx.DivineRuinArc"/>).
/// </summary>
public class DivineRuinArc() : KirinRite(50, 10)
{
    protected override string HitVfx => "vfx/vfx_attack_slash";

    // The Mecha Knight's heavy cleave
    protected override string HitSfx => "event:/sfx/enemy/enemy_attacks/mechaknight/mechaknight_heavy_attack";

    protected override Task Perform(Creature owner, IReadOnlyList<Creature> enemies, Func<Task> strike) =>
        KirinRiteFx.DivineRuinArc(owner, enemies, Colors.White, strike);
}
