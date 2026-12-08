using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>
/// Damage forecast of a card that Tags-In the partner ("Tags-In Gunvolt" while Copen is in, and the reverse): it's
/// computed as the partner will deal it, so with the partner's own buffs (<see cref="DuoTagIn.IsMemberBuff"/>, kept
/// aside in <see cref="DuoCombatState.PartnerBuffs"/>) instead of the Tagged-In character's, and with
/// <see cref="DuoSave.Active"/> answering the partner. Shared buffs (Strength...) count either way.
/// Only previews (no <see cref="CardPlay"/>): when the card is played, the Tag-In has already happened. Nothing is
/// swapped or changed, it only reads (same result on every client).
/// Mirrors the game's Hook.ModifyDamage (enchantment, then additive, multiplicative and cap hooks; a multi-target
/// preview shows one number only when every enemy gets the same).
/// </summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyDamage))]
public static class DuoDamagePreviewPatch
{
    public static bool Prefix(IRunState runState, ICombatState? combatState, Creature? target, Creature? dealer,
        decimal damage, ValueProp props, CardModel? cardSource, CardPlay? cardPlay,
        ModifyDamageHookType modifyDamageHookType, CardPreviewMode previewMode,
        out IEnumerable<AbstractModel> modifiers, ref decimal __result)
    {
        modifiers = [];
        if (cardPlay != null || combatState == null || cardSource is not GvcCard { TagsIn: { } member } card) return true;
        if (card.Owner is not { } player || dealer != player.Creature || !DuoSave.IsDuo(player)) return true;
        if (DuoSave.Active(player) == member) return true;

        var creature = player.Creature;
        var partnerBuffs = EpKudos.Get(player).PartnerBuffs;
        var listeners = runState.IterateHookListeners(combatState)
            .Where(l => !(l is PowerModel power && power.Owner == creature && DuoTagIn.IsMemberBuff(power)))
            .Concat(partnerBuffs.Where(p => p.Owner == creature))
            .ToList();

        DuoSave.SetPreviewActive(player, member);
        try
        {
            var value = damage;
            if (card.Enchantment is { } enchantment)
            {
                if (modifyDamageHookType.HasFlag(ModifyDamageHookType.Additive))
                    value += enchantment.EnchantDamageAdditive(value, props);
                if (modifyDamageHookType.HasFlag(ModifyDamageHookType.Multiplicative))
                    value *= enchantment.EnchantDamageMultiplicative(value, props);
            }

            if (target == null && previewMode == CardPreviewMode.MultiCreatureTargeting
                && card.TargetType is TargetType.AllEnemies or TargetType.RandomEnemy
                && card.Pile?.Type is PileType.Hand or PileType.Play)
            {
                var perEnemy = combatState.HittableEnemies
                    .Select(enemy => Compute(listeners, enemy, dealer, value, props, card, modifyDamageHookType))
                    .ToList();
                if (perEnemy.Count > 0 && perEnemy.All(r => (int)r.Damage == (int)perEnemy[0].Damage))
                {
                    modifiers = perEnemy.SelectMany(r => r.Modifiers).Distinct().ToList();
                    __result = Math.Max(0m, perEnemy[0].Damage);
                    return false;
                }
            }

            var single = Compute(listeners, target, dealer, value, props, card, modifyDamageHookType);
            modifiers = single.Modifiers;
            __result = Math.Max(0m, single.Damage);
            return false;
        }
        finally
        {
            DuoSave.SetPreviewActive(null, default);
        }
    }

    private static (decimal Damage, List<AbstractModel> Modifiers) Compute(List<AbstractModel> listeners,
        Creature? target, Creature? dealer, decimal damage, ValueProp props, CardModel card, ModifyDamageHookType type)
    {
        var modifiers = new List<AbstractModel>();
        if (type.HasFlag(ModifyDamageHookType.Additive))
        {
            foreach (var listener in listeners)
            {
                var add = listener.ModifyDamageAdditive(target, damage, props, dealer, card, null);
                damage += add;
                if (add != 0m) modifiers.Add(listener);
            }
        }
        if (type.HasFlag(ModifyDamageHookType.Multiplicative))
        {
            foreach (var listener in listeners)
            {
                var mult = listener.ModifyDamageMultiplicative(target, damage, props, dealer, card, null);
                damage *= mult;
                if (mult != 1m) modifiers.Add(listener);
            }
        }
        if (type.HasFlag(ModifyDamageHookType.Cap))
        {
            var cap = decimal.MaxValue;
            foreach (var listener in listeners)
            {
                var listenerCap = listener.ModifyDamageCap(target, props, dealer, card, null);
                if (listenerCap >= cap) continue;
                cap = listenerCap;
                if (damage > listenerCap)
                {
                    damage = listenerCap;
                    modifiers.Add(listener);
                }
            }
        }
        return (damage, modifiers);
    }
}
