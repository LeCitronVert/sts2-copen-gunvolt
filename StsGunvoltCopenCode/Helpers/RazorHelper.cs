using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Helpers;

/// <summary>
/// Razor damage: a normal attack, then each enemy hit gains Razor Sliced equal to the unblocked damage it took
/// (twice with Bullit Dash). Each 3 Razor Sliced applied are consumed for 1 Vulnerable, or for Strength with Bullit
/// Shift, or not at all with Break Shift.
/// <para>Break Shift: an enemy hit by Razor damage while it has Razor Sliced takes additional damage equal to its Razor
/// Sliced x Break Shift's amount, and its Razor Sliced is consumed (before this hit's Razor Sliced is applied).</para>
/// Multi-hit Razor cards call <see cref="RazorAttack"/> once per hit, so every hit applies (and consumes) on its own.
/// </summary>
public static class RazorHelper
{
    /// <param name="hitVfxNode">A custom hit effect (then <paramref name="hitVfx"/> is usually null).</param>
    public static async Task RazorAttack(PlayerChoiceContext choiceContext, CardModel card, CardPlay play,
        Creature target, decimal damage, string? hitVfx = "vfx/vfx_attack_slash",
        Func<Creature, Godot.Node2D?>? hitVfxNode = null)
    {
        var command = DamageCmd.Attack(damage)
            .FromCard(card, play)
            .Targeting(target)
            .WithHitFx(hitVfx, ModSfx.CopenSlice);
        if (hitVfxNode != null) command = command.WithHitVfxNode(hitVfxNode);
        var attack = await command.Execute(choiceContext);
        await AfterRazorHits(choiceContext, card.Owner.Creature, card, attack.Results.SelectMany(hit => hit), play);
    }

    /// <summary>Razor damage to ALL enemies.</summary>
    public static async Task RazorAttackAll(PlayerChoiceContext choiceContext, CardModel card, CardPlay play,
        decimal damage, string hitVfx = "vfx/vfx_attack_slash")
    {
        if (card.CombatState is not { } combatState) return;
        var attack = await DamageCmd.Attack(damage)
            .FromCard(card, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx(hitVfx, ModSfx.CopenSlice)
            .Execute(choiceContext);
        await AfterRazorHits(choiceContext, card.Owner.Creature, card, attack.Results.SelectMany(hit => hit), play);
    }

    /// <summary>Razor damage to ALL enemies from something other than a card play (Image Pulses): unpowered damage.</summary>
    public static async Task RazorDamageAll(PlayerChoiceContext choiceContext, Creature owner, decimal damage)
    {
        if (owner.CombatState is not { } combatState) return;
        var results = await CreatureCmd.Damage(choiceContext, combatState.HittableEnemies.ToList(), damage,
            ValueProp.Unpowered, owner, null, null);
        await AfterRazorHits(choiceContext, owner, null, results, null);
    }

    private static async Task AfterRazorHits(PlayerChoiceContext choiceContext, Creature owner, CardModel? card,
        IEnumerable<DamageResult> results, CardPlay? play)
    {
        var hits = results.Where(result => result.Receiver.IsEnemy).ToList();

        // Break Shift: the Razor Sliced already there turns into additional damage
        if (owner.GetPower<BreakShiftPower>() is { } breakShift)
        {
            foreach (var enemy in hits.Select(r => r.Receiver).Distinct().ToList())
            {
                if (enemy.IsDead || enemy.GetPower<RazorSlicedPower>() is not { } sliced) continue;
                var bonus = sliced.Amount * breakShift.Amount;
                await PowerCmd.Remove(sliced);
                await CreatureCmd.Damage(choiceContext, enemy, bonus, ValueProp.Unpowered, owner, card, play);
            }
        }

        var multiplier = 1;
        if (owner.GetPower<BullitDashPower>() is { } bullitDash)
        {
            multiplier = 2;
            await PowerCmd.Decrement(bullitDash);
        }

        // Unblocked damage per enemy, over every hit of the attack
        var unblocked = hits
            .Where(result => result.UnblockedDamage > 0)
            .GroupBy(result => result.Receiver)
            .Select(group => (Enemy: group.Key, Amount: group.Sum(r => r.UnblockedDamage)))
            .ToList();

        foreach (var (enemy, amount) in unblocked)
        {
            await ApplyRazorSliced(choiceContext, enemy, amount * multiplier, owner, card);
        }
    }

    public static async Task ApplyRazorSliced(PlayerChoiceContext choiceContext, Creature enemy, int amount,
        Creature applier, CardModel? cardSource)
    {
        if (amount <= 0 || enemy.IsDead) return;
        await PowerCmd.Apply<RazorSlicedPower>(choiceContext, enemy, amount, applier, cardSource);

        // Break Shift: Razor Sliced stays as it is
        if (applier.HasPower<BreakShiftPower>()) return;
        if (enemy.GetPower<RazorSlicedPower>() is not { } sliced) return;
        var triggers = sliced.Amount / RazorSlicedPower.StacksPerVulnerable;
        if (triggers <= 0) return;

        await PowerCmd.ModifyAmount(choiceContext, sliced, -triggers * RazorSlicedPower.StacksPerVulnerable,
            applier, cardSource, silent: true);
        if (applier.GetPower<BullitShiftPower>() is { } bullitShift)
        {
            var allowed = bullitShift.Take(triggers);
            if (allowed > 0)
            {
                await PowerCmd.Apply<StrengthPower>(choiceContext, applier, allowed * bullitShift.Amount, applier, cardSource);
            }
        }
        else
        {
            await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, triggers, applier, cardSource);
        }
    }
}
