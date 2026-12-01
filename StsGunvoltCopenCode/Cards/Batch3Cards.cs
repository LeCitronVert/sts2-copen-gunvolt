using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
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

// ── Copen ────────────────────────────────────────────────────────────────────

/// <summary>Tags-In Copen. ApeX 300: deal 18 (22) damage to ALL enemies.</summary>
public class TwinShredder() : GvcCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(18M, ValueProp.Move), new DynamicVar(ApexVar, 300M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4M);
}

/// <summary>Tags-In Copen. EX Skill. Deal 10 (12) damage to ALL enemies, +10 (12) per 100 Kudos.</summary>
public class ColossalMaelstrom() : GvcCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(10M),
        new ExtraDamageVar(10M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) =>
            EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / 100),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_giant_horizontal_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(2M);
        DynamicVars.ExtraDamage.UpgradeValueBy(2M);
    }
}

/// <summary>
/// Tags-In Copen. EX Skill. Deal 4 (6) damage to ALL enemies, plus each enemy's Vulnerable; then their Vulnerable is
/// removed.
/// </summary>
public class OrbitalEdge() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            if (enemy.IsDead) continue;
            var vulnerable = enemy.GetPower<VulnerablePower>();
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue + (vulnerable?.Amount ?? 0))
                .FromCard(this, play)
                .Targeting(enemy)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
            if (enemy.IsAlive && enemy.GetPower<VulnerablePower>() is { } stillVulnerable)
            {
                await PowerCmd.Remove(stillVulnerable);
            }
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2M);
}

/// <summary>
/// Tags-In Copen. EX Skill. Deal 1 damage. The enemy loses Strength equal to its Vulnerable for 1 (2) turns, then its
/// Vulnerable is removed (<see cref="ShroudSpearPower"/>).
/// </summary>
public class ShroudSpear() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1M, ValueProp.Move), new DynamicVar("Turns", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (target.IsDead || target.GetPower<VulnerablePower>() is not { } vulnerable) return;
        var amount = vulnerable.Amount;
        await PowerCmd.Apply<ShroudSpearPower>(choiceContext, target, amount, Owner.Creature, this);
        if (target.GetPower<ShroudSpearPower>() is { } shroud)
        {
            shroud.TurnsLeft = Math.Max(shroud.TurnsLeft, DynamicVars["Turns"].IntValue);
        }
        if (target.GetPower<VulnerablePower>() is { } stillVulnerable) await PowerCmd.Remove(stillVulnerable);
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(1M);
}

/// <summary>Tags-In Copen. Deal 8 (10) damage and apply 1 (2) Weak to ALL enemies.</summary>
public class RisingCyclone() : GvcCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8M, ValueProp.Move), new PowerVar<WeakPower>(1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        var alive = combatState.HittableEnemies.ToList();
        if (alive.Count > 0)
        {
            await PowerCmd.Apply<WeakPower>(choiceContext, alive, DynamicVars["WeakPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
        DynamicVars["WeakPower"].UpgradeValueBy(1M);
    }
}

/// <summary>
/// Tags-In Copen. Exhaust every card in your hand; draw that many cards and gain that much energy.
/// Exhaust. Upgrade: Retain.
/// </summary>
public class WhirlingChopper() : GvcCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var hand = PileType.Hand.GetPile(Owner).Cards.Where(c => c != this).ToList();
        if (hand.Count == 0) return;
        foreach (var card in hand) await CardCmd.Exhaust(choiceContext, card);
        await CardPileCmd.Draw(choiceContext, hand.Count, Owner);
        await PlayerCmd.GainEnergy(hand.Count, Owner);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

/// <summary>
/// Tags-In Copen. Deal 14 damage, plus your Kudos / 5 (4). If it doesn't kill, lose all your Kudos.
/// </summary>
public class DoomsdayCharge() : GvcCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(14M),
        new ExtraDamageVar(1M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) =>
            EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / Math.Max(1, card.DynamicVars["KudosDivisor"].IntValue)),
        new DynamicVar("KudosDivisor", 5M),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_giant_horizontal_slash")
            .Execute(choiceContext);
        if (play.Target.IsAlive) EpKudos.SpendAllKudos(Owner);
    }

    protected override void OnUpgrade() => DynamicVars["KudosDivisor"].UpgradeValueBy(-1M);
}

/// <summary>
/// Tags-In Copen. ApeX 50: deal 1 (3) damage and lose 50 Kudos; repeat until the enemy dies or you have fewer than 50.
/// </summary>
public class GatlingBlitz() : GvcCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    /// <summary>Safety stop (each hit earns Kudos back, but always less than it costs).</summary>
    private const int MaxHits = 200;

    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1M, ValueProp.Move), new DynamicVar(ApexVar, 50M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var cost = DynamicVars[ApexVar].IntValue;
        for (var i = 0; i < MaxHits && play.Target.IsAlive && EpKudos.HasKudos(Owner, cost); i++)
        {
            EpKudos.SpendKudos(Owner, cost);
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, play)
                .Targeting(play.Target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2M);
}

/// <summary>Tags-In Copen. Gain 1 Strength this turn, plus the enemy's Vulnerable. 1 (0) cost.</summary>
public class RollingRipper() : GvcCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Strength", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var amount = DynamicVars["Strength"].BaseValue + (play.Target.GetPower<VulnerablePower>()?.Amount ?? 0);
        await PowerCmd.Apply<RollingRipperPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// Tags-In Copen. Gain Block and Thorns (this turn) equal to the enemy's Vulnerable, then remove it. 3 (2) cost.
/// </summary>
public class OpticBarrier() : GvcCard(3, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<ThornsPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (play.Target.GetPower<VulnerablePower>() is not { } vulnerable) return;
        var amount = vulnerable.Amount;
        await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Move, play);
        await PowerCmd.Apply<OpticBarrierPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
        await PowerCmd.Remove(vulnerable);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// ── Gunvolt ──────────────────────────────────────────────────────────────────

/// <summary>
/// Oversurge. Deal 4 damage. The enemy loses Strength equal to the unblocked damage dealt, until the end of its turn
/// (<see cref="LightningAssaultPower"/>). Per level: +1 damage.
/// </summary>
public class LightningAssault() : OversurgeCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
        var unblocked = attack.Results.SelectMany(hit => hit).Where(r => r.Receiver == target).Sum(r => r.UnblockedDamage);
        if (unblocked > 0 && target.IsAlive)
        {
            await PowerCmd.Apply<LightningAssaultPower>(choiceContext, target, unblocked, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1M);
}

/// <summary>
/// Oversurge. Holds charges equal to your missing EP - 50. Kills an enemy with less HP than its charges; can only be
/// played on such an enemy. Per level: the -50 goes down by 10; once it's gone, +3 charges per level instead.
/// No cut-in: Gunvolt grabs the enemy and throws it into the edge of the screen (<see cref="SkillFx.VoltaicBuster"/>).
/// </summary>
public class VoltaicBuster() : OversurgeCard(3, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy), IRestrictedTarget
{
    public override DuoMember? CutinMember => null;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Penalty", 50M),
        new DynamicVar("Bonus", 0M),
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("Charges").WithMultiplier((card, _) => ((VoltaicBuster)card).Charges),
    ];

    /// <summary>Missing EP (none for other characters: they always have enough) - penalty + bonus.</summary>
    public int Charges
    {
        get
        {
            var missing = DuoSave.IsDuo(Owner) && CombatState != null ? EpKudos.MaxEp(Owner) - EpKudos.Get(Owner).Ep : 0;
            return Math.Max(0, missing - DynamicVars["Penalty"].IntValue + DynamicVars["Bonus"].IntValue);
        }
    }

    public bool CanKill(Creature target) => target.IsAlive && target.IsEnemy && target.CurrentHp < Charges;

    public bool CanTarget(Creature target) => CanKill(target);

    protected override bool IsPlayable =>
        base.IsPlayable && (CombatState == null || CombatState.HittableEnemies.Any(CanKill));

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        // Replays and odd cases: only a valid target dies
        if (!CanKill(play.Target)) return;
        await SkillFx.VoltaicBuster(Owner.Creature, play.Target);
        await CreatureCmd.Kill(play.Target);
        SkillFx.RestoreVoltaicBusterTarget(play.Target);
    }

    protected override void OnUpgrade()
    {
        if (DynamicVars["Penalty"].IntValue > 0) DynamicVars["Penalty"].UpgradeValueBy(-10M);
        else DynamicVars["Bonus"].UpgradeValueBy(3M);
    }
}

/// <summary>Cards that can only target some enemies (Voltaic Buster, Dual Cutter).</summary>
public interface IRestrictedTarget
{
    bool CanTarget(Creature target);
}

/// <summary>Restricted cards can only target an enemy they accept (<see cref="IRestrictedTarget"/>).</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.IsValidTarget))]
public static class RestrictedTargetPatch
{
    public static void Postfix(CardModel __instance, Creature? target, ref bool __result)
    {
        if (__result && __instance is IRestrictedTarget restricted && __instance.CombatState != null && target != null)
        {
            __result = restricted.CanTarget(target);
        }
    }
}

/// <summary>Oversurge. Copen's Attacks consume 10 EP but deal 1 more damage. Per level: +1 damage.</summary>
public class ArcUnleash() : OversurgeCard(1, CardType.Power, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromPower<ArcUnleashPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<ArcUnleashPower>(choiceContext, Owner.Creature, DynamicVars["Damage"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(1M);
}

// ── Songs ────────────────────────────────────────────────────────────────────

/// <summary>Tags-In Gunvolt. Lumen sings for 4 (6) turns: Gunvolt's Strikes deal double damage.</summary>
public class MemoriaOfHe() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<MemoriaOfHePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 4M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<MemoriaOfHePower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(2M);
}

/// <summary>
/// Lumen and Lola sing for 4 turns: whoever Tags-In gains 1 (2) Strength and 1 Dexterity (<see cref="IndigoDuetPower"/>).
/// </summary>
public class IndigoDuet() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromKeyword(GvcKeywords.TagIn), HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Turns", 4M), new DynamicVar("Strength", 1M), new DynamicVar("Dexterity", IndigoDuetPower.Dexterity)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<IndigoDuetPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);
        if (Owner.Creature.GetPower<IndigoDuetPower>() is { } duet)
        {
            duet.Strength = Math.Max(duet.Strength, DynamicVars["Strength"].IntValue);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Strength"].UpgradeValueBy(1M);
}

/// <summary>
/// The Djinn sings: Anthem is guaranteed if you're KO'd this fight, and until then gain 3 Vigor at the start of each
/// turn (<see cref="DjinnsWishPower"/>). Removed from your deck when played. Always plays Luxia's cut-in.
/// Upgrade: Retain.
/// </summary>
public class DjinnsWish() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? CutinMember => DuoMember.Copen;
    public override bool ForceCutin => true;
    protected override bool ShouldPlayCutin(CardPlay play) => true;

    protected override (string Art, Vector2 Face, Color Color)? CutinArt =>
        ("luxia", new Vector2(0.39f, 0.31f), new Color("6a3fb0"));

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<AnthemPower>(), HoverTipFactory.FromPower<VigorPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(3M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<DjinnsWishPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, this);
        if (DeckVersion is { } deckCard)
        {
            await CardPileCmd.RemoveFromDeck(deckCard);
            DeckVersion = null;
        }
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

/// <summary>
/// Tags-In Gunvolt. Lumen sings for Gunvolt for 3 turns: he deals double damage, uses no EP and can't lose HP. When it
/// ends, Gunvolt is KO'd and plays Vanishing World, which kills EVERYONE (<see cref="FatefulReincarnationPower"/>).
/// Plays Lumen's Anthem cut-in. Upgrade: Retain.
/// </summary>
public class FatefulReincarnation() : GvcCard(0, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;
    public override DuoMember? CutinMember => DuoMember.Gunvolt;
    public override bool ForceCutin => true;
    protected override bool ShouldPlayCutin(CardPlay play) => true;

    protected override (string Art, Vector2 Face, Color Color)? CutinArt =>
        ("lumen", new Vector2(0.47f, 0.29f), new Color("4fd8ff"));

    /// <summary>Lumen's Anthem: the cut-in reads "Anthem", like her Anthem's.</summary>
    protected override string? CutinSkillName =>
        new MegaCrit.Sts2.Core.Localization.LocString("powers", "STSGUNVOLTCOPEN-ANTHEM_POWER.title").GetFormattedText();

    protected override float CutinFinalHold => 1f;

    /// <summary>Her song starts, then the cut-in a moment later.</summary>
    protected override async Task BeforeCutin()
    {
        SongMusic.PlayEarly("fateful_reincarnation");
        await Cmd.Wait(1.2f);
    }

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<FatefulReincarnationPower>(), HoverTipFactory.FromCard<VanishingWorld>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 3M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<FatefulReincarnationPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

/// <summary>
/// Vanishing World (Status, played by Fateful Reincarnation): kills EVERYONE, players first. Death prevention still
/// works (Fairy in a Bottle, Anthem...). A game over from it goes straight back to the title
/// (<see cref="SkillFx.SkipGameOverScreen"/>); otherwise the screen slowly comes back to normal.
/// </summary>
public class VanishingWorld() : GvcCard(0, CardType.Status, CardRarity.Status, TargetType.None)
{
    protected override bool HasUpgrade => false;

    // Never played by hand, only auto-played (the Unplayable keyword would stop the auto-play too)
    protected override bool IsPlayable => false;

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        var title = TitleLocString.GetFormattedText().ToUpperInvariant();
        var scene = await SkillFx.VanishingWorld(Owner.Creature, DuoSave.IsDuo(Owner), title);

        // Players first: once the enemies are all dead the fight is over and nobody else can die
        var everyone = combatState.PlayerCreatures.Where(c => c.IsAlive)
            .Concat(combatState.Enemies.Where(c => c.IsAlive))
            .ToList();
        SkillFx.SkipGameOverScreen = true;
        try
        {
            await CreatureCmd.Kill(everyone);
        }
        finally
        {
            SkillFx.SkipGameOverScreen = false;
        }
        if (combatState.PlayerCreatures.Any(c => c.IsAlive)) await scene.Restore();
    }
}
