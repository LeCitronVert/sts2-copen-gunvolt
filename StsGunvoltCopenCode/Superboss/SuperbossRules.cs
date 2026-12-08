using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Superboss;

/// <summary>
/// When the superbosses (sheet tabs "Boss: Nova", "Boss: Asimov" and "Pre Superboss dialogue") are offered: right after
/// the last Act 3 boss, before the Architect, once per run, if no death preventing effect was used this run (Lizard
/// Tail, Fairy in a Bottle, Anthem, Shion's Endure...: anything that goes through the game's death prevention, except
/// the duo's partner Tagging-In on a KO, <see cref="SuperbossDeathTrackerPatch"/>). Multiplayer meets Nova,
/// singleplayer meets Asimov.
/// <para>Only reads run state kept in the save, so every client agrees.</para>
/// </summary>
public static class SuperbossRules
{
    /// <summary>The crossroads (<see cref="Events.SuperbossEvent"/>) was entered this run.</summary>
    public static readonly SavedSpireField<Player, bool> Offered = new(() => false, "GvcSuperbossOffered");

    /// <summary>A death preventing effect saved this player this run.</summary>
    public static readonly SavedSpireField<Player, bool> DeathPrevented = new(() => false, "GvcDeathPrevented");

    public static bool IsMultiplayer(IRunState state) => state.Players.Count > 1;

    /// <summary>
    /// At the end of the run's third act, after its boss: whether the crossroads opens. Acts added after it (the
    /// ShionTheBruiser mod's Act 4) don't count: only the third act's boss leads here.
    /// </summary>
    public static bool ShouldOffer(RunState state) =>
        state.CurrentActIndex == 2
        && state.CurrentRoom is CombatRoom { RoomType: RoomType.Boss }
        && state.Players.All(p => !Offered[p] && !DeathPrevented[p]);

    public static void MarkOffered(RunState state)
    {
        foreach (var player in state.Players) Offered[player] = true;
    }
}
