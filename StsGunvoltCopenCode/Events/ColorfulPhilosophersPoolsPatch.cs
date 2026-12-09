using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Events;

/// <summary>
/// Colorful Philosophers only rolls from a hardcoded list of the vanilla card pools, so append ours.
/// The event still filters by unlocked pools and the player's own pool, then trims to 3 with its Rng.
/// Option text lives under "COLORFUL_PHILOSOPHERS.pages.INITIAL.options.CARD_POOL∴(pool ID).*" in events.json.
/// If ShionTheBruiser is loaded too, both postfixes stack.
/// </summary>
[HarmonyPatch(typeof(ColorfulPhilosophers), "CardPoolColorOrder", MethodType.Getter)]
public static class ColorfulPhilosophersPoolsPatch
{
    [HarmonyPostfix]
    public static IEnumerable<CardPoolModel> Postfix(IEnumerable<CardPoolModel> __result) =>
        __result.Append(ModelDb.CardPool<CopenGunvoltCardPool>()).ToList();
}
