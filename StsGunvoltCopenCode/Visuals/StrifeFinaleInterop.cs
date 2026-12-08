using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Called by ShionTheBruiser's Act 4 (Strife) finale through BaseLib's ModInterop (it has stubs when this mod is missing):
/// the duo's Finish This, "Final X-Shredder". Visual only: <c>hit</c> shows one of the finale's damage numbers.
/// Keep the names and signatures: they're matched by name from the other mod.
/// </summary>
public static class StrifeFinaleInterop
{
    /// <summary>Whether Gunvolt is the one Tagged-In (for the card's line).</summary>
    public static bool IsGunvoltTaggedIn(Player player) =>
        DuoSave.IsDuo(player) && DuoSave.Active(player) == DuoMember.Gunvolt;

    /// <summary>
    /// The duo's Final X-Shredder (<see cref="SkillFx.FinalXShredder"/>): <paramref name="hit"/> is called 12 times.
    /// False if it couldn't play (the finale then plays its generic attack).
    /// </summary>
    public static Task<bool> FinalXShredder(Creature owner, Creature target, Func<Task> hit) =>
        SkillFx.FinalXShredder(owner, target, hit);

    /// <summary>
    /// Spawned duo visuals (a duo who isn't in the party) shown as berserk Gunvolt (Tagged-In, Fateful Reincarnation's
    /// look); their Final X-Shredder then has him as the one shown. False if it couldn't.
    /// </summary>
    public static bool MakeSpawnedBerserk(Node2D visuals) =>
        visuals is MegaCrit.Sts2.Core.Nodes.Combat.NCreatureVisuals creatureVisuals && DuoVisuals.MakeSpawnedBerserk(creatureVisuals);

    /// <summary>
    /// The same for a duo who isn't in the party: <paramref name="visuals"/> are the duo's visuals the finale spawned
    /// (an NCreatureVisuals). False if it couldn't play.
    /// </summary>
    public static Task<bool> FinalXShredderSpawned(Node2D visuals, Creature target, Func<Task> hit) =>
        visuals is MegaCrit.Sts2.Core.Nodes.Combat.NCreatureVisuals creatureVisuals
            ? SkillFx.FinalXShredder(creatureVisuals, target, hit)
            : Task.FromResult(false);
}
