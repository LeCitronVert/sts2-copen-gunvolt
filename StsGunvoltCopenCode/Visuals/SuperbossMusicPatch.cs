using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>While <see cref="SuperbossMusic"/> plays, the game's own music doesn't start (entering the fight, combat start).</summary>
[HarmonyPatch(typeof(NRunMusicController))]
public static class SuperbossMusicPatch
{
    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateMusic))]
    public static bool UpdateMusic() => !SuperbossMusic.IsActive;

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateTrack), new Type[] { })]
    public static bool UpdateTrack() => !SuperbossMusic.IsActive;

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.UpdateCustomTrack))]
    public static bool UpdateCustomTrack() => !SuperbossMusic.IsActive;

    [HarmonyPrefix, HarmonyPatch(nameof(NRunMusicController.PlayCustomMusic))]
    public static bool PlayCustomMusic() => !SuperbossMusic.IsActive;
}
