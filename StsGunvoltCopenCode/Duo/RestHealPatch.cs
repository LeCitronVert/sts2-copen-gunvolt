using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>
/// Rest site heals: the Tagged-In character heals the usual 30% of their own max HP, and <see cref="DuoHpMirror"/> gives
/// the partner the same share of theirs (12 + 9 with 40 and 30 max HP). The game heals synchronously, before
/// <see cref="HealRestSiteOption.ExecuteRestSiteHeal"/> first awaits, so the flag is set for exactly that heal.
/// </summary>
[HarmonyPatch(typeof(HealRestSiteOption), nameof(HealRestSiteOption.ExecuteRestSiteHeal))]
public static class RestHealPatch
{
    [HarmonyPrefix]
    public static void Prefix(Player player) => DuoHpMirror.RestHealing = player.Creature;

    [HarmonyPostfix]
    public static void Postfix() => DuoHpMirror.RestHealing = null;
}
