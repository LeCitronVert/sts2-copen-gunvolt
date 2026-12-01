using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

// ── Gunvolt sidelined ────────────────────────────────────────────────────────

/// <summary>Tags-In Copen. Gunvolt can't Tag-In for 3 turns, or until Copen is KO'd. Upgrade: Retain.</summary>
public class Dogvolt() : GvcCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.TagIn)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 3M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<DogvoltPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

/// <summary>
/// Tags-In Copen. Gunvolt can't Tag-In (you lose if Copen is KO'd). Exhaust all of Gunvolt's cards. Copen deals double
/// damage. 2 (1) cost.
/// </summary>
public class Pupvolt() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.TagIn)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<PupvoltPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

        // Gunvolt's cards: the ones that Tag him in
        var piles = new[] { PileType.Hand, PileType.Draw, PileType.Discard };
        var cards = piles.SelectMany(p => p.GetPile(Owner).Cards)
            .Where(c => c != this && c is GvcCard { TagsIn: DuoMember.Gunvolt })
            .ToList();
        foreach (var card in cards) await CardCmd.Exhaust(choiceContext, card);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// Tags-In Copen. Played automatically when drawn (upgraded: also at the start of combat). Copen can absorb damage with
/// Gunvolt's EP, and Gunvolt grants him a cycle of effects at the end of each turn (<see cref="AvengerFormPower"/>).
/// If Copen is KO'd with it on, every copy leaves your deck.
/// </summary>
public class AvengerForm() : GvcCard(0, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromKeyword(GvcKeywords.Apex),
        HoverTipFactory.FromKeyword(GvcKeywords.ImagePulse), HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("EpGain", AvengerFormPower.Ep),
        new DynamicVar("Strength", AvengerFormPower.Strength),
        new DynamicVar("Dexterity", AvengerFormPower.Dexterity),
        new DynamicVar("BlockGain", AvengerFormPower.Block),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<AvengerFormPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (card != this || CombatState == null || Pile?.Type != PileType.Hand) return;
        await CardCmd.AutoPlay(choiceContext, this, null);
    }

    /// <summary>Upgraded: played from the Draw Pile before the first hand is drawn.</summary>
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (!IsUpgraded || player != Owner || combatState.RoundNumber != 1 || Pile?.Type != PileType.Draw) return;
        await CardCmd.AutoPlay(choiceContext, this, null);
    }
}

// ── Copen ────────────────────────────────────────────────────────────────────

/// <summary>Tags-In Copen. Copen's Razor damage is doubled (tripled).</summary>
public class BlasterMaster() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Razor)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Multiplier", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<BlasterMasterPower>(choiceContext, Owner.Creature, DynamicVars["Multiplier"].BaseValue - 1M,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Multiplier"].UpgradeValueBy(1M);
}

/// <summary>Tags-In Copen. Deal 14 (16) Razor damage. Apply Doom equal to the enemy's Vulnerable, then remove it.</summary>
public class PhantomScythe() : GvcCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Razor];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<DoomPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        await RazorHelper.RazorAttack(choiceContext, this, play, target, DynamicVars.Damage.BaseValue,
            "vfx/vfx_giant_horizontal_slash");
        if (target.IsDead || target.GetPower<VulnerablePower>() is not { } vulnerable) return;
        var amount = vulnerable.Amount;
        await PowerCmd.Apply<DoomPower>(choiceContext, target, amount, Owner.Creature, this);
        if (target.GetPower<VulnerablePower>() is { } stillVulnerable) await PowerCmd.Remove(stillVulnerable);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2M);
}

/// <summary>Tags-In Copen. EX Skill. Deal 10 damage to a random enemy for each 100 Kudos you have.</summary>
public class NeonRay() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    // The sheet gives no upgrade
    protected override bool HasUpgrade => false;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10M, ValueProp.Move),
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("Hits").WithMultiplier((card, _) => EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / 100),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        var hits = EpKudos.Get(Owner).Kudos / 100;
        for (var i = 0; i < hits && combatState.HittableEnemies.Any(); i++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, play)
                .TargetingRandomOpponents(combatState)
                .WithHitFx("vfx/vfx_attack_lightning")
                .Execute(choiceContext);
        }
    }
}

/// <summary>Tags-In Copen. This turn, gain Block equal to the unblocked attack damage you deal. Exhaust (upgrade: no Exhaust).</summary>
public class VectorScrapper() : GvcCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<VectorScrapperPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

/// <summary>Tags-In Copen. Deal 10 (12) damage. If the enemy has 10 Vulnerable or more, apply 3 (5) Debilitate.</summary>
public class RisingInferno() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<DebilitatePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10M, ValueProp.Move),
        new DynamicVar("Vulnerable", 10M),
        new PowerVar<DebilitatePower>(3M),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
        if (target.IsAlive && (target.GetPower<VulnerablePower>()?.Amount ?? 0) >= DynamicVars["Vulnerable"].IntValue)
        {
            await PowerCmd.Apply<DebilitatePower>(choiceContext, target, DynamicVars["DebilitatePower"].BaseValue,
                Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
        DynamicVars["DebilitatePower"].UpgradeValueBy(2M);
    }
}

/// <summary>Tags-In Copen. Enemies lose 1 Strength this turn per debuff they have. 1 (0) cost.</summary>
public class SpiralDune() : GvcCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        // Counted first, so the Strength loss itself doesn't count
        var debuffs = combatState.HittableEnemies
            .Select(e => (Enemy: e, Count: e.Powers.Count(p => p.Type == MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff)))
            .Where(x => x.Count > 0)
            .ToList();
        foreach (var (enemy, count) in debuffs)
        {
            await PowerCmd.Apply<SpiralDunePower>(choiceContext, enemy, count, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// Tags-In Copen. EX Skill. Deal 30 (35) damage for each condition fulfilled: the enemy has 10 Vulnerable, Copen has 600
/// Kudos or more, the enemy is at 30% HP or under.
/// </summary>
public class FatalRound() : GvcCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public const string ApexThresholdVar = "ApexThreshold";

    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    public override int HighestApex => DynamicVars[ApexThresholdVar].IntValue;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0M),
        new ExtraDamageVar(30M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, target) => ((FatalRound)card).Conditions(target)),
        new DynamicVar("Vulnerable", 10M),
        new DynamicVar(ApexThresholdVar, 600M),
        new DynamicVar("HpPercent", 30M),
    ];

    /// <summary>How many conditions hold (only the Kudos one without a target).</summary>
    private int Conditions(Creature? target)
    {
        var met = 0;
        if (EpKudos.KudosAfterTagIn(Owner, DuoMember.Copen) >= DynamicVars[ApexThresholdVar].IntValue) met++;
        if (target == null) return met;
        if ((target.GetPower<VulnerablePower>()?.Amount ?? 0) >= DynamicVars["Vulnerable"].IntValue) met++;
        if (target.CurrentHp * 100 <= target.MaxHp * DynamicVars["HpPercent"].IntValue) met++;
        return met;
    }

    protected override bool LooksLethal(CardPlay play) =>
        play.Target is { } target && target.CurrentHp + target.Block <= DynamicVars.ExtraDamage.BaseValue * Conditions(target);

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var conditions = Conditions(play.Target);
        if (conditions <= 0) return;
        await DamageCmd.Attack(DynamicVars.ExtraDamage.BaseValue * conditions)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_giant_horizontal_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(5M);
}

/// <summary>
/// Tags-In Copen. Only on an enemy with Vulnerable and 3 Tags: deal 14 (16) damage and reduce its Strength by 1 (2).
/// </summary>
public class DualCutter() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), IRestrictedTarget
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<TagPower>(),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14M, ValueProp.Move), new DynamicVar("Tags", TagPower.MaxTags), new DynamicVar("Strength", 1M)];

    public bool CanTarget(Creature target) =>
        target.IsAlive && target.IsEnemy && target.HasPower<VulnerablePower>()
        && (target.GetPower<TagPower>()?.Amount ?? 0) >= DynamicVars["Tags"].IntValue;

    protected override bool IsPlayable =>
        base.IsPlayable && (CombatState == null || CombatState.HittableEnemies.Any(CanTarget));

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (target.IsAlive)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, target, -DynamicVars["Strength"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
        DynamicVars["Strength"].UpgradeValueBy(1M);
    }
}

/// <summary>
/// Tags-In Copen. Until your next turn, Copen gains 50% (75%) of Gunvolt's current EP, which absorb damage
/// (<see cref="MisticNoctPower"/>). Other characters: of <see cref="EpKudos.BaseMaxEp"/>.
/// </summary>
public class MisticNoct() : GvcCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Percent", 50M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var ep = DuoSave.IsDuo(Owner) ? EpKudos.Get(Owner).Ep : EpKudos.BaseMaxEp;
        var amount = ep * DynamicVars["Percent"].IntValue / 100;
        if (amount <= 0) return;
        await PowerCmd.Apply<MisticNoctPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Percent"].UpgradeValueBy(25M);
}

/// <summary>Image Pulse: Copen. At the start of your turn, put an EX Skill from your Draw Pile into your hand; it costs 1 less this combat. 2 (1) cost.</summary>
public class IpLolaBot() : ImagePulseCard(2, CardRarity.Common)
{
    public override DuoMember? PulseMember => DuoMember.Copen;
    public override bool TriggersAtTurnEnd => false;
    public override bool TriggersAtTurnStart => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.ExSkill)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpLolaBotPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    /// <summary>The top-most EX Skill of the Draw Pile (its order is already shuffled).</summary>
    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (PileType.Draw.GetPile(Owner).Cards.FirstOrDefault(c => c is GvcCard { IsExSkill: true }) is not { } card) return;
        await CardPileCmd.Add(card, PileType.Hand);
        card.EnergyCost.AddThisCombat(-1, reduceOnly: true);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// ── Gunvolt ──────────────────────────────────────────────────────────────────

/// <summary>
/// Tags-In Gunvolt. When added to your deck or played, this is removed instead, and every Oversurge card you have is
/// permanently upgraded 3 (5) times (<see cref="Singletons.DuoRunSingleton.ShouldAddToDeck"/>).
/// </summary>
public class MightyGv() : GvcCard(0, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Oversurge)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Times", 3M)];

    private int Times => DynamicVars["Times"].IntValue;

    /// <summary>Every Oversurge card in the deck, <see cref="Times"/> times.</summary>
    public void UpgradeDeck() => Upgrade(Owner.Deck.Cards, CardPreviewStyle.HorizontalLayout);

    private void Upgrade(IEnumerable<CardModel> cards, CardPreviewStyle style)
    {
        foreach (var card in cards.OfType<GvcCard>().Where(c => c.IsOversurge).ToList())
        {
            for (var i = 0; i < Times && card.IsUpgradable; i++) CardCmd.Upgrade(card, style);
        }
    }

    protected override Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        // Permanently (the deck) and for this fight (the copies in combat)
        UpgradeDeck();
        Upgrade(Owner.PlayerCombatState?.AllCards ?? [], CardPreviewStyle.None);
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => DynamicVars["Times"].UpgradeValueBy(2M);
}

/// <summary>Tags-In Gunvolt. While Overheated, EP comes back twice (three times) as fast.</summary>
public class QuillSignet() : GvcCard(1, CardType.Power, CardRarity.Common, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromPower<OverheatPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Multiplier", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<QuillSignetPower>(choiceContext, Owner.Creature, DynamicVars["Multiplier"].BaseValue - 1M,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Multiplier"].UpgradeValueBy(1M);
}

/// <summary>Tags-In Gunvolt. EP absorbing damage costs 25% (30%) less; stacks up to 75%.</summary>
public class PrevasionChain() : GvcCard(3, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Percent", 25M), new DynamicVar("MaxPercent", PrevasionChainPower.MaxPercent)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<PrevasionChainPower>(choiceContext, Owner.Creature, DynamicVars["Percent"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Percent"].UpgradeValueBy(5M);
}

/// <summary>Image Pulse: Gunvolt. When Gunvolt Tags-In, gain 20 Kudos and 10 EP. 2 (1) cost.</summary>
public class IpQuinn() : ImagePulseCard(2, CardRarity.Common)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.TagIn), HoverTipFactory.FromKeyword(GvcKeywords.Apex), HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Kudos", 20M), new DynamicVar("EpGain", 10M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpQuinnPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// Image Pulse: Gunvolt. When Gunvolt loses HP, deal that much (twice that) damage to ALL enemies. When it's unequipped,
/// deal all of it to ALL enemies again (<see cref="IpXiaoWuPower"/>).
/// </summary>
public class IpXiaoWu() : ImagePulseCard(1, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Multiplier", 1M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpXiaoWuPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Multiplier"].UpgradeValueBy(1M);
}

// ── Multiplayer ──────────────────────────────────────────────────────────────

/// <summary>
/// Multiplayer only. Lumen and Lola Sing for every player for 4 (6) turns: draw a card now and at the start of each
/// turn after (<see cref="CychroniclePower"/>).
/// </summary>
public class Cychronicle() : GvcCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 4M), new CardsVar(1)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        foreach (var creature in combatState.PlayerCreatures.Where(c => c.IsAlive && c.Player != null).ToList())
        {
            await PowerCmd.Apply<CychroniclePower>(choiceContext, creature, DynamicVars["Turns"].BaseValue,
                Owner.Creature, this);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, creature.Player!);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(2M);
}

/// <summary>Multiplayer only. Every player benefits from your Tagged-In character's Image Pulses. 3 (2) cost.</summary>
public class MissionControl() : GvcCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.ImagePulse)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<MissionControlPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
