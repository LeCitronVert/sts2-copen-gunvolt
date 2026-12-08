using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using StsGunvoltCopen.StsGunvoltCopenCode.Events;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Superboss;

/// <summary>
/// After the last Act 3 boss, RunManager.EnterNextAct (run on every client once everyone is done with the rewards)
/// normally opens the Architect's room. When <see cref="SuperbossRules.ShouldOffer"/>, the superboss crossroads
/// (<see cref="SuperbossEvent"/>) opens first. Leaving it (Rush, or after the superboss fight) calls EnterNextAct again,
/// which now goes to the Architect as usual.
/// </summary>
[HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterNextAct))]
public static class SuperbossActPatch
{
    private static RunState? State =>
        Traverse.Create(RunManager.Instance).Property<RunState?>("State").Value;

    [HarmonyPrefix]
    public static bool Prefix(ref Task __result)
    {
        if (State is not { } state || !SuperbossRules.ShouldOffer(state)) return true;
        SuperbossRules.MarkOffered(state);
        __result = EnterCrossroads();
        return false;
    }

    /// <summary>Like the base game entering the Architect's room after the last boss.</summary>
    private static async Task EnterCrossroads()
    {
        var manager = RunManager.Instance;
        using (new NetLoadingHandle(manager.NetService))
        {
            await manager.FadeOut();
            Traverse.Create(manager).Method("ClearScreens").GetValue();
            // The act change from this act already happened once: without this, the next vote (Rush, or the
            // superboss's rewards) is ignored as a repeat and the run is stuck
            Traverse.Create(manager.ActChangeSynchronizer).Field("_lastTransitioningActIndex").SetValue(-1);
            // Like entering a map point: the combat replay restarts (the last boss's end stopped it). Without it, the
            // superboss fight's turn loop throws ("RecordInitialState must be called first") and the combat hangs
            if (manager.CombatReplayWriter.IsEnabled) manager.CombatReplayWriter.RecordInitialState(manager.ToSave(null));
            await manager.EnterRoom(new EventRoom(ModelDb.Event<SuperbossEvent>()));
            await manager.FadeIn();
        }
    }
}
