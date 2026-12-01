using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Gunvolt's Oversurge cards: Tags-In Gunvolt, any number of upgrades (one copy per deck).</summary>
public abstract class OversurgeCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : GvcCard(cost, type, rarity, target)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;
    public override bool IsOversurge => true;
}

// ── Oversurge attacks ────────────────────────────────────────────────────────

/// <summary>EP 20: deal 1 damage to ALL enemies 3 times. Per level: +1 damage, +1 EP.</summary>
public class Astrasphere() : OversurgeCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1M, ValueProp.Move), new DynamicVar("Hits", 3M), new DynamicVar(EpVar, 20M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await SkillFx.Astrasphere(Owner.Creature);
        for (var i = 0; i < DynamicVars["Hits"].IntValue; i++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, play)
                .TargetingAllOpponents(combatState)
                .WithHitFx("vfx/vfx_attack_lightning")
                .Execute(choiceContext);
            foreach (var enemy in combatState.HittableEnemies) SkillFx.PlayOn(enemy, "astrasphere_hit");
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1M);
        DynamicVars[EpVar].UpgradeValueBy(1M);
    }
}

/// <summary>EP 20: deal 10 damage. Per level: +2 damage, +2 EP.</summary>
public class Luxcalibur() : OversurgeCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10M, ValueProp.Move), new DynamicVar(EpVar, 20M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await SkillFx.Luxcalibur(Owner.Creature);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_giant_horizontal_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
        DynamicVars[EpVar].UpgradeValueBy(2M);
    }
}

/// <summary>EP 30: deal 22 damage to ALL enemies. Per level: +3 damage, +4 EP.</summary>
public class VoltaicChains() : OversurgeCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(22M, ValueProp.Move), new DynamicVar(EpVar, 30M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await SkillFx.VoltaicChains(combatState.HittableEnemies.ToList());
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3M);
        DynamicVars[EpVar].UpgradeValueBy(4M);
    }
}

/// <summary>
/// EP All: deal 1 damage, +EP/10 and +Copen's Kudos/100 additional damage. EX Skill.
/// Per level: -1 to the EP divisor and -10 to the Kudos divisor (both stop at 1); once both are at 1, +3 base damage.
/// </summary>
public class GrandStrizer() : OversurgeCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool IsExSkill => true;
    public override bool SpendsAllEp => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(1M),
        new ExtraDamageVar(1M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => ((GrandStrizer)card).Bonus(((GrandStrizer)card).EpPreview)),
        new DynamicVar("EpDivisor", 10M),
        new DynamicVar("KudosDivisor", 100M),
    ];

    /// <summary>The additional damage from <paramref name="ep"/> and Copen's current Kudos.</summary>
    private int Bonus(int ep)
    {
        var kudos = EpKudos.Get(Owner).Kudos;
        return ep / Math.Max(1, DynamicVars["EpDivisor"].IntValue) + kudos / Math.Max(1, DynamicVars["KudosDivisor"].IntValue);
    }

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var damage = DynamicVars.CalculationBase.BaseValue + Bonus(EpSpent);
        await SkillFx.GrandStrizer(Owner.Creature);
        await DamageCmd.Attack(damage)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_giant_horizontal_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        var ep = DynamicVars["EpDivisor"];
        var kudos = DynamicVars["KudosDivisor"];
        if (ep.IntValue > 1 || kudos.IntValue > 1)
        {
            if (ep.IntValue > 1) ep.UpgradeValueBy(-1M);
            if (kudos.IntValue > 1) kudos.UpgradeValueBy(-Math.Min(10M, kudos.BaseValue - 1M));
        }
        else
        {
            DynamicVars.CalculationBase.UpgradeValueBy(3M);
        }
    }
}

/// <summary>
/// EP 10: deal 4 damage to the front-most enemy, then to the others in turn, 1 less per enemy struck.
/// Per level: +1 damage, +2 EP.
/// </summary>
public class Crashbolt() : OversurgeCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4M, ValueProp.Move), new DynamicVar(EpVar, 10M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await SkillFx.CrashboltCharge(Owner.Creature);
        var damage = DynamicVars.Damage.BaseValue;
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            if (damage <= 0) break;
            if (enemy.IsDead) continue;
            SkillFx.CrashboltStrike(enemy);
            await DamageCmd.Attack(damage)
                .FromCard(this, play)
                .Targeting(enemy)
                .WithHitFx("vfx/vfx_attack_lightning")
                .Execute(choiceContext);
            damage--;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1M);
        DynamicVars[EpVar].UpgradeValueBy(2M);
    }
}

/// <summary>Deal 1 damage. Per level: +3 damage.</summary>
public class Dragonsphere() : OversurgeCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(1M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await SkillFx.Dragonsphere(Owner.Creature, play.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3M);
}

// ── Oversurge skills ─────────────────────────────────────────────────────────

/// <summary>EP 40: the next card you play this turn is played 1 additional time. Per level: +1 time, +5 EP.</summary>
public class Shadowstriker() : OversurgeCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<ShadowstrikerPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Times", 1M), new DynamicVar(EpVar, 40M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<ShadowstrikerPower>(choiceContext, Owner.Creature, DynamicVars["Times"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade()
    {
        DynamicVars["Times"].UpgradeValueBy(1M);
        DynamicVars[EpVar].UpgradeValueBy(5M);
    }
}

/// <summary>Halves EP consumption for 2 turns. Per level: +1 turn.</summary>
public class SeptimalSurge() : OversurgeCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<SeptimalSurgePower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(1M);
}

/// <summary>EP All: heal HP equal to EP/10. Per level: +1 HP.</summary>
public class GalvanicPatch() : OversurgeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool SpendsAllEp => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("HealAmount").WithMultiplier((card, _) => ((GalvanicPatch)card).EpPreview / 10),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var heal = DynamicVars.CalculationBase.BaseValue + EpSpent / 10;
        if (heal > 0) await CreatureCmd.Heal(Owner.Creature, heal);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1M);
}

/// <summary>
/// Oversurge. Same as Flashfield, upgraded only for Block; after upgrading another Oversurge card, this one is
/// upgraded once too (<see cref="LockOnFlashfieldUpgradePatch"/>).
/// </summary>
public class LockOnFlashfield() : OversurgeCard(0, CardType.Skill, CardRarity.Ancient, TargetType.Self),
    IReturnsToHandUnlessOverheated
{
    public override DuoMember? CutinMember => null;

    public override bool AppliesTags => true;

    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<TagPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(7M, ValueProp.Move),
        new DynamicVar(EpVar, 20M),
        new DynamicVar("Tags", 1M),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (CombatState is { } combatState)
        {
            await PowerCmd.Apply<TagPower>(choiceContext, combatState.HittableEnemies, DynamicVars["Tags"].BaseValue,
                Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2M);
}

// ── Oversurge powers ─────────────────────────────────────────────────────────

/// <summary>EP 40: your Oversurge Attacks hit 1 additional time. Per level: +1 time, +5 EP.</summary>
public class SeptimalBurst() : OversurgeCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<SeptimalBurstPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Times", 1M), new DynamicVar(EpVar, 40M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<SeptimalBurstPower>(choiceContext, Owner.Creature, DynamicVars["Times"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade()
    {
        DynamicVars["Times"].UpgradeValueBy(1M);
        DynamicVars[EpVar].UpgradeValueBy(5M);
    }
}

/// <summary>EP consumption is 0 and Copen's Kudos are protected for 2 turns. Per level: +1 turn.</summary>
public class InfiniteSurge() : OversurgeCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromKeyword(GvcKeywords.Apex)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<InfiniteSurgePower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(1M);
}

// ── Gunvolt's other cards ────────────────────────────────────────────────────

/// <summary>Tags-In Gunvolt. Copen and Gunvolt gain 1 (2) Buffer each.</summary>
public class SeptimalShield() : GvcCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<BufferPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<BufferPower>(1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var amount = DynamicVars["BufferPower"].BaseValue;
        await PowerCmd.Apply<BufferPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
        await DuoTagIn.ApplyToPartner<BufferPower>(choiceContext, Owner, amount, this);
    }

    protected override void OnUpgrade() => DynamicVars["BufferPower"].UpgradeValueBy(1M);
}

/// <summary>Tags-In Gunvolt. Reduce incoming damage by 1, and 1 further per Tagged enemy. 2 (1) cost.</summary>
public class HandmadeNecklace() : GvcCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<TagPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<HandmadeNecklacePower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Tags-In Gunvolt. Lumen sings for 4 (6) turns: 1 energy now and 1 at the start of every turn.</summary>
public class BeyondTheBlue() : GvcCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 4M), new EnergyVar(1)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PlayerCmd.GainEnergy(1m, Owner);
        await PowerCmd.Apply<BeyondTheBluePower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(2M);
}
