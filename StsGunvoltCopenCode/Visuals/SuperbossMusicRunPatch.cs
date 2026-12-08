using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>The superboss music never outlives the run (game over, abandoning, a new run).</summary>
[HarmonyPatch(typeof(RunManager))]
public static class SuperbossMusicRunPatch
{
    [HarmonyPostfix, HarmonyPatch(nameof(RunManager.OnEnded))]
    public static void OnEnded() => SuperbossMusic.Stop(fade: false);

    [HarmonyPostfix, HarmonyPatch(nameof(RunManager.Launch))]
    public static void Launch() => SuperbossMusic.Stop(fade: false);
}
