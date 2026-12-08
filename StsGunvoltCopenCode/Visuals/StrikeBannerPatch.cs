using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using StsGunvoltCopen.StsGunvoltCopenCode.Encounters;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>A superboss fight's "Battle Start" banner plays <see cref="StrikeBanner"/> instead.</summary>
[HarmonyPatch(typeof(NCombatStartBanner), "AnimateVfx")]
public static class StrikeBannerPatch
{
    [HarmonyPrefix]
    public static bool Prefix(NCombatStartBanner __instance, ref Task __result)
    {
        var state = Traverse.Create(RunManager.Instance).Property<RunState?>("State").Value;
        if (state?.CurrentRoom is not CombatRoom { Encounter: SuperbossEncounter }) return true;
        __result = StrikeBanner.Play(__instance);
        return false;
    }
}
