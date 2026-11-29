using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Helpers;

/// <summary>
/// Razor damage: a normal attack, then each enemy hit gains Razor Sliced equal to the unblocked damage it took
/// (twice with Bullit Dash). Each 3 Razor Sliced are consumed for 1 Vulnerable.
/// </summary>
public static class RazorHelper
{
    public static async Task RazorAttack(PlayerChoiceContext choiceContext, CardModel card, CardPlay play,
        Creature target, decimal damage, string hitVfx = "vfx/vfx_attack_slash")
    {
        var attack = await DamageCmd.Attack(damage)
            .FromCard(card, play)
            .Targeting(target)
            .WithHitFx(hitVfx)
            .Execute(choiceContext);

        var owner = card.Owner.Creature;
        var multiplier = 1;
        if (owner.GetPower<BullitDashPower>() is { } bullitDash)
        {
            multiplier = 2;
            await PowerCmd.Decrement(bullitDash);
        }

        // Unblocked damage per enemy, over every hit of the attack
        var unblocked = attack.Results
            .SelectMany(hit => hit)
            .Where(result => result.Receiver.IsEnemy && result.UnblockedDamage > 0)
            .GroupBy(result => result.Receiver)
            .Select(group => (Enemy: group.Key, Amount: group.Sum(r => r.UnblockedDamage)));

        foreach (var (enemy, amount) in unblocked.ToList())
        {
            await ApplyRazorSliced(choiceContext, enemy, amount * multiplier, owner, card);
        }
    }

    public static async Task ApplyRazorSliced(PlayerChoiceContext choiceContext, Creature enemy, int amount,
        Creature applier, CardModel? cardSource)
    {
        if (amount <= 0 || enemy.IsDead) return;
        await PowerCmd.Apply<RazorSlicedPower>(choiceContext, enemy, amount, applier, cardSource);

        if (enemy.GetPower<RazorSlicedPower>() is not { } sliced) return;
        var vulnerable = sliced.Amount / RazorSlicedPower.StacksPerVulnerable;
        if (vulnerable <= 0) return;

        await PowerCmd.ModifyAmount(choiceContext, sliced, -vulnerable * RazorSlicedPower.StacksPerVulnerable,
            applier, cardSource, silent: true);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, vulnerable, applier, cardSource);
    }
}
