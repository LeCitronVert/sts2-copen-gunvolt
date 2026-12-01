using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>
/// Out of combat, whatever happens to the Tagged-In character's HP happens to the partner too: heals, HP loss and max
/// HP changes (events, rest sites, relics…). In combat, only the Tagged-In character is affected.
/// <para>The game's out-of-combat heals don't run HP hooks, so this listens to the creature's own HP events instead.
/// They fire on every client in the same order, so the partner's HP stays in sync.</para>
/// <para>The partner can't die out of combat: HP loss leaves them at 1 at least. A KO'd partner (0 HP, e.g. after an
/// event killed the Tagged-In one) stays KO'd: neither heals nor HP loss reach them until the next combat ends.</para>
/// </summary>
public static class DuoHpMirror
{
    private static readonly ConditionalWeakTable<Creature, Player> Subscribed = new();

    /// <summary>Set while <see cref="Creature.SetMaxHpInternal"/> runs, so its clamp of the current HP isn't mirrored twice.</summary>
    [ThreadStatic] private static Creature? _maxHpChanging;

    public static void EnsureSubscribed(Player player)
    {
        if (!DuoSave.IsDuo(player)) return;
        DuoSave.EnsureInitialized(player);
        var creature = player.Creature;
        if (Subscribed.TryGetValue(creature, out _)) return;
        Subscribed.Add(creature, player);
        creature.CurrentHpChanged += (oldHp, newHp) => OnCurrentHpChanged(player, creature, oldHp, newHp);
    }

    private static bool ShouldMirror(Player player, Creature creature) =>
        !CombatManager.Instance.IsInProgress && player.Creature == creature && !EpKudos.Get(player).Swapping;

    private static void OnCurrentHpChanged(Player player, Creature creature, int oldHp, int newHp)
    {
        if (_maxHpChanging == creature || !ShouldMirror(player, creature)) return;
        if (DuoSave.PartnerHp[player] <= 0) return; // KO'd: gets back up after the next combat
        var delta = newHp - oldHp;
        var max = DuoSave.PartnerMaxHp[player];
        DuoSave.PartnerHp[player] = Math.Clamp(DuoSave.PartnerHp[player] + delta, 1, Math.Max(1, max));
        EpKudos.NotifyChanged(player);
    }

    [HarmonyPatch(typeof(Creature), nameof(Creature.SetMaxHpInternal))]
    public static class MaxHpPatch
    {
        [HarmonyPrefix]
        public static void Prefix(Creature __instance, out int __state)
        {
            __state = __instance.MaxHp;
            _maxHpChanging = __instance;
        }

        [HarmonyPostfix]
        public static void Postfix(Creature __instance, int __state)
        {
            _maxHpChanging = null;
            if (__instance.Player is not { } player || !DuoSave.IsDuo(player) || !ShouldMirror(player, __instance)) return;
            if (DuoSave.PartnerMaxHp[player] < 0) return; // Run setup: not initialized yet

            var delta = __instance.MaxHp - __state;
            if (delta == 0) return;
            var newMax = Math.Max(1, DuoSave.PartnerMaxHp[player] + delta);
            DuoSave.PartnerMaxHp[player] = newMax;
            if (DuoSave.PartnerHp[player] > 0) DuoSave.PartnerHp[player] = Math.Clamp(DuoSave.PartnerHp[player], 1, newMax);
            EpKudos.NotifyChanged(player);
        }
    }
}
