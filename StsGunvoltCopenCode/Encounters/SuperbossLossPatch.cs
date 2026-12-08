using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Encounters;

/// <summary>
/// The superbosses' game over lines (encounters.json "(ID).loss") also get {wasWere}: "were" for the duo ("Copen
/// and Gunvolt were struck down..."), "was" for anyone else. The game already gives {character}, {characterGender}
/// and the pronouns.
/// </summary>
[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.GetLossMessageFor))]
public static class SuperbossLossPatch
{
    [HarmonyPostfix]
    public static void Postfix(EncounterModel __instance, CharacterModel character, LocString __result)
    {
        if (__instance is not SuperbossEncounter) return;
        __result.Add("wasWere", character is CopenGunvolt ? "were" : "was");
    }
}
