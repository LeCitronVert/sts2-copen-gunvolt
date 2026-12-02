using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>
/// Ancients heal the Tagged-In character for their missing HP (80% of it with Weary Traveler), and
/// <see cref="DuoHpMirror"/> gives the partner the same share of their own missing HP, not the Tagged-In one's amount.
/// Neow starts both from 0. The game heals synchronously, before <c>BeforeEventStarted</c> first awaits, so the flag is
/// set for exactly that heal.
/// </summary>
[HarmonyPatch(typeof(AncientEventModel), "BeforeEventStarted")]
public static class AncientHealPatch
{
    [HarmonyPrefix]
    public static void Prefix(AncientEventModel __instance, bool isPreFinished)
    {
        if (isPreFinished || !DuoSave.IsDuo(__instance.Owner)) return;
        DuoSave.EnsureInitialized(__instance.Owner);
        DuoHpMirror.AncientHealing = new DuoHpMirror.AncientHeal(
            __instance.Owner!.Creature,
            __instance is Neow,
            RunManager.Instance.HasAscension(AscensionLevel.WearyTraveler) ? 0.8m : 1m);
    }

    [HarmonyPostfix]
    public static void Postfix() => DuoHpMirror.AncientHealing = null;
}
