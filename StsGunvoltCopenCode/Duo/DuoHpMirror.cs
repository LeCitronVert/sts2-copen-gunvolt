using MegaCrit.Sts2.Core.Commands;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>
/// Out of combat, whatever happens to the Tagged-In character's HP happens to the partner too: heals, HP loss and max
/// HP changes (events, rest sites, relics…). In combat, only the Tagged-In character is affected. Heals give the partner
/// their full amount, even when the Tagged-In character was capped by their max HP (<see cref="HealPatch"/>).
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

    /// <summary>Set while a rest site heals this creature (<see cref="RestHealPatch"/>): the partner gets the same share of their own max HP.</summary>
    internal static Creature? RestHealing;

    /// <summary>An Ancient's act-start heal (<see cref="AncientHealPatch"/>): what the partner's share of it depends on.</summary>
    internal sealed record AncientHeal(Creature Creature, bool FromZero, decimal Share);

    /// <summary>
    /// Set while an Ancient heals this creature: the partner heals the same share of their own missing HP (Neow: of their
    /// max HP, from 0), and Neow's reset to 0 isn't mirrored.
    /// </summary>
    internal static AncientHeal? AncientHealing;

    /// <summary>Set while <see cref="Creature.HealInternal"/> runs: the partner gets the heal's full amount instead.</summary>
    [ThreadStatic] private static Creature? _healing;

    public static void EnsureSubscribed(Player player)
    {
        if (!DuoSave.IsDuo(player)) return;
        DuoSave.EnsureInitialized(player);
        var creature = player.Creature;
        if (Subscribed.TryGetValue(creature, out _)) return;
        Subscribed.Add(creature, player);
        creature.CurrentHpChanged += (oldHp, newHp) => OnCurrentHpChanged(player, creature, oldHp, newHp);
    }

    /// <summary>Set while one character's own HP changes (<see cref="GainMaxHp"/>, IP: Mytyl): nothing is mirrored.</summary>
    private static Creature? _ownOnly;

    private static bool ShouldMirror(Player player, Creature creature) =>
        !CombatManager.Instance.IsInProgress && player.Creature == creature && !EpKudos.Get(player).Swapping
        && _ownOnly != creature;

    /// <summary>
    /// <paramref name="member"/> alone gains <paramref name="amount"/> max HP (and as much HP), in or out of combat. A KO'd
    /// partner gets the max HP but stays at 0. Other characters: a normal max HP gain.
    /// </summary>
    public static async Task GainMaxHp(Player player, DuoMember member, int amount)
    {
        if (amount <= 0) return;
        if (!DuoSave.IsDuo(player) || DuoSave.Active(player) == member)
        {
            _ownOnly = player.Creature;
            try { await CreatureCmd.GainMaxHp(player.Creature, amount); }
            finally { _ownOnly = null; }
            return;
        }
        DuoSave.EnsureInitialized(player);
        DuoSave.PartnerMaxHp[player] += amount;
        if (DuoSave.PartnerHp[player] > 0) DuoSave.PartnerHp[player] += amount;
        EpKudos.NotifyChanged(player);
    }

    /// <summary>
    /// Heals <paramref name="member"/> alone, in or out of combat (a KO'd partner stays KO'd). Other characters: a normal heal.
    /// </summary>
    public static async Task HealOnly(Player player, DuoMember member, int amount)
    {
        if (amount <= 0) return;
        if (!DuoSave.IsDuo(player) || DuoSave.Active(player) == member)
        {
            if (player.Creature.IsDead) return;
            _ownOnly = player.Creature;
            try { await CreatureCmd.Heal(player.Creature, amount); }
            finally { _ownOnly = null; }
            return;
        }
        if (DuoSave.PartnerHp[player] <= 0) return;
        DuoSave.PartnerHp[player] = Math.Min(Math.Max(1, DuoSave.PartnerMaxHp[player]), DuoSave.PartnerHp[player] + amount);
        EpKudos.NotifyChanged(player);
    }

    private static void OnCurrentHpChanged(Player player, Creature creature, int oldHp, int newHp)
    {
        if (_maxHpChanging == creature || _healing == creature || AncientHealing?.Creature == creature
            || !ShouldMirror(player, creature)) return;
        if (DuoSave.PartnerHp[player] <= 0) return; // KO'd: gets back up after the next combat
        var delta = newHp - oldHp;
        var max = DuoSave.PartnerMaxHp[player];
        DuoSave.PartnerHp[player] = Math.Clamp(DuoSave.PartnerHp[player] + delta, 1, Math.Max(1, max));
        EpKudos.NotifyChanged(player);
    }

    /// <summary>
    /// Heals reach the partner in full, not just what the Tagged-In character could take: at a rest site with Gunvolt at
    /// 29/30 and Copen at 1/40, Copen still gets the whole heal (and gets it even if the Tagged-In one is at full HP).
    /// </summary>
    [HarmonyPatch(typeof(Creature), nameof(Creature.HealInternal))]
    public static class HealPatch
    {
        [HarmonyPrefix]
        public static void Prefix(Creature __instance) => _healing = __instance;

        [HarmonyPostfix]
        public static void Postfix(Creature __instance, decimal amount)
        {
            _healing = null;
            if (__instance.Player is not { } player || !DuoSave.IsDuo(player)) return;
            if (!ShouldMirror(player, __instance)) return;
            if (DuoSave.PartnerMaxHp[player] < 0) return; // Run setup: not initialized yet
            var max = Math.Max(1, DuoSave.PartnerMaxHp[player]);
            if (AncientHealing is { } ancient && ancient.Creature == __instance)
            {
                // Same formula as the game: missing HP × the Ascension's share, rounded down
                var start = ancient.FromZero ? 0 : DuoSave.PartnerHp[player];
                if (start <= 0 && !ancient.FromZero) return; // KO'd: gets back up after the next combat
                DuoSave.PartnerHp[player] = Math.Clamp((int)(start + (max - start) * ancient.Share), 1, max);
                EpKudos.NotifyChanged(player);
                return;
            }
            if (amount <= 0m) return;
            if (DuoSave.PartnerHp[player] <= 0) return; // KO'd: gets back up after the next combat
            // Rest site: the same share of the partner's own max HP (30% of 40 and 30% of 30, not 12 for both)
            if (RestHealing == __instance && __instance.MaxHp > 0) amount = Math.Round(amount * max / __instance.MaxHp);
            DuoSave.PartnerHp[player] = (int)Math.Clamp(DuoSave.PartnerHp[player] + amount, 1m, max);
            EpKudos.NotifyChanged(player);
        }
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
