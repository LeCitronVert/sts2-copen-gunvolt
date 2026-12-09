using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Relics;

/// <summary>
/// Sea Glass (Orobas) names the character through its Title ("Copen and Gunvolt").
/// Our character uses its class name there instead, read from "SEA_GLASS.(Character ID).character" in relics.json.
/// Its own name comes from "SEA_GLASS.(Character ID).title", which the game reads by itself.
/// Display only: the relic's saved CharacterId is untouched.
/// </summary>
[HarmonyPatch(typeof(SeaGlass), nameof(SeaGlass.CharacterId), MethodType.Setter)]
public static class SeaGlassClassNamePatch
{
    [HarmonyPostfix]
    public static void Postfix(SeaGlass __instance)
    {
        if (__instance.CharacterId == null) return;

        var key = $"{__instance.Id.Entry}.{__instance.CharacterId.Entry}.character";
        if (!LocString.Exists("relics", key)) return;

        ((StringVar)__instance.DynamicVars["Character"]).StringValue = new LocString("relics", key).GetFormattedText();
    }
}
