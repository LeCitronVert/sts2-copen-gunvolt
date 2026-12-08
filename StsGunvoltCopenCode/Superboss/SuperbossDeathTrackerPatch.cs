using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Singletons;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Superboss;

/// <summary>
/// Every prevented player death (Lizard Tail, Fairy in a Bottle, Shion's Endure, Anthem...) goes through
/// Hook.AfterPreventingDeath with its preventer: remember it for <see cref="SuperbossRules"/>. The duo's own KO
/// (the partner Tagging-In, DuoRunSingleton) isn't a death prevention, but its Anthem revive is.
/// Runs before the preventer's own hook, while the duo's pending outcome is still set.
/// </summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterPreventingDeath))]
public static class SuperbossDeathTrackerPatch
{
    [HarmonyPrefix]
    public static void Prefix(AbstractModel preventer, Creature creature)
    {
        if (creature.Player is not { } player || creature != player.Creature) return;
        if (preventer is DuoRunSingleton && EpKudos.Get(player).PendingDeath != DuoTagIn.DeathOutcome.Anthem) return;
        SuperbossRules.DeathPrevented[player] = true;
    }
}
