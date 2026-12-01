using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Gunvolt's Strikes (the Gunvolt 1 darts): Tag-In Gunvolt, Strike tag (Memoria of He doubles them), most apply Tag.
/// </summary>
public abstract class GunvoltStrike(int cost, CardRarity rarity, TargetType target)
    : GvcCard(cost, CardType.Attack, rarity, target)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    /// <summary>How many Tags the card applies ("Tag X."), 0 for none.</summary>
    protected virtual decimal TagCount => 1M;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        TagCount > 0 ? [HoverTipFactory.FromPower<TagPower>()] : [];

    protected async Task ApplyTags(PlayerChoiceContext choiceContext, IEnumerable<Creature> enemies)
    {
        var alive = enemies.Where(e => e.IsAlive).Distinct().ToList();
        if (TagCount <= 0 || alive.Count == 0) return;
        await PowerCmd.Apply<TagPower>(choiceContext, alive, TagCount, Owner.Creature, this);
    }

    protected Task<AttackCommand> Hit(PlayerChoiceContext choiceContext, CardPlay play, Creature target, decimal damage) =>
        DamageCmd.Attack(damage)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
}

/// <summary>Remove ALL enemies' Block, then deal 2 (4) damage to them. Tag 1.</summary>
public class NagaStrike() : GunvoltStrike(1, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(2M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            if (enemy.Block > 0) await CreatureCmd.LoseBlock(choiceContext, enemy, enemy.Block, Owner.Creature);
        }
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
        await ApplyTags(choiceContext, combatState.HittableEnemies);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2M);
}

/// <summary>Deal 2 (3) damage to a random enemy 5 times. Tag 1 (each enemy hit).</summary>
public class MizuchiStrike() : GunvoltStrike(1, CardRarity.Common, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(2M, ValueProp.Move), new DynamicVar("Hits", 5M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(DynamicVars["Hits"].IntValue)
            .FromCard(this, play)
            .TargetingRandomOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
        await ApplyTags(choiceContext, attack.Results.SelectMany(hit => hit).Select(r => r.Receiver).Where(c => c.IsEnemy));
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1M);
}

/// <summary>Deal 3 (5) damage. Apply 1 (2) Weak and Vulnerable. Tag 1.</summary>
public class TechnosStrike() : GunvoltStrike(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>(),
        HoverTipFactory.FromPower<TagPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(3M, ValueProp.Move), new DynamicVar("Debuff", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Hit(choiceContext, play, play.Target, DynamicVars.Damage.BaseValue);
        if (play.Target.IsDead) return;
        var amount = DynamicVars["Debuff"].BaseValue;
        await PowerCmd.Apply<WeakPower>(choiceContext, play.Target, amount, Owner.Creature, this);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, play.Target, amount, Owner.Creature, this);
        await ApplyTags(choiceContext, [play.Target]);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
        DynamicVars["Debuff"].UpgradeValueBy(1M);
    }
}

/// <summary>Deal 1 (2) damage 7 times. Tag 1.</summary>
public class OrochiStrike() : GunvoltStrike(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1M, ValueProp.Move), new DynamicVar("Hits", 7M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(DynamicVars["Hits"].IntValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
        await ApplyTags(choiceContext, [play.Target]);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1M);
}

/// <summary>Deal 8 (11) damage. Damage ALL other enemies equal to the damage dealt. Tag 1.</summary>
public class VasukiStrike() : GunvoltStrike(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var attack = await Hit(choiceContext, play, target, DynamicVars.Damage.BaseValue);
        var dealt = attack.Results.SelectMany(hit => hit).Where(r => r.Receiver == target).Sum(r => r.TotalDamage);
        if (dealt > 0 && CombatState is { } combatState)
        {
            var others = combatState.HittableEnemies.Where(e => e != target).ToList();
            if (others.Count > 0)
            {
                await CreatureCmd.Damage(choiceContext, others, dealt, ValueProp.Unpowered, Owner.Creature, this, play);
            }
        }
        await ApplyTags(choiceContext, [target]);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3M);
}

/// <summary>Deal 18 (22) damage.</summary>
public class DullahanStrike() : GunvoltStrike(1, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override decimal TagCount => 0M;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(18M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Hit(choiceContext, play, play.Target, DynamicVars.Damage.BaseValue);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4M);
}
