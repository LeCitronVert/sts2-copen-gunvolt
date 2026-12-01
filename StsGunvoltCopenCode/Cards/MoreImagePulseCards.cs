using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

// Second batch of Image Pulses.

/// <summary>Image Pulse: Copen. At the start of every turn, gain 1 (2) Vigor.</summary>
public class IpNori() : ImagePulseCard(1, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Copen;
    public override bool TriggersAtTurnEnd => false;
    public override bool TriggersAtTurnStart => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VigorPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(1M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpNoriPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);

    public override bool SharesAtTurnStart => true;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        if (!turnStart) return;
        await PowerCmd.Apply<VigorPower>(choiceContext, beneficiary.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);
    }

    protected override void OnUpgrade() => DynamicVars["VigorPower"].UpgradeValueBy(1M);
}

/// <summary>Image Pulse: Copen / Gunvolt. Heal 1 (2) HP at the end of every turn.</summary>
public abstract class HealingImagePulseCard(int cost, CardRarity rarity) : ImagePulseCard(cost, rarity)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(1M)];

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);

    public override bool SharesAtTurnEnd => true;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        if (!turnStart) await CreatureCmd.Heal(beneficiary.Creature, DynamicVars.Heal.BaseValue);
    }

    protected override void OnUpgrade() => DynamicVars.Heal.UpgradeValueBy(1M);
}

public class IpMytyl() : HealingImagePulseCard(2, CardRarity.Rare)
{
    public override DuoMember? PulseMember => DuoMember.Copen;

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpMytylPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
}

public class IpJoule() : HealingImagePulseCard(2, CardRarity.Rare)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpJoulePower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
}

/// <summary>Image Pulse. End of every odd turn: 1 (2) Weak to ALL enemies. Start of every even turn: gain 1 (2) Vigor.</summary>
public class IpZonda() : ImagePulseCard(2, CardRarity.Common)
{
    public override DuoMember? PulseMember => null;

    private bool OddTurn => (Owner.Creature.CombatState?.RoundNumber ?? 1) % 2 == 1;

    public override bool TriggersAtTurnEnd => OddTurn;
    public override bool TriggersAtTurnStart => !OddTurn;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VigorPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<WeakPower>(1M), new PowerVar<VigorPower>(1M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpZondaPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (Owner.Creature.CombatState is not { } combatState) return;
        await PowerCmd.Apply<WeakPower>(choiceContext, combatState.HittableEnemies, DynamicVars["WeakPower"].BaseValue,
            Owner.Creature, null);
    }

    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);

    // Mission Control: male Zonda's Vigor (the Weak is on the enemies)
    public override bool SharesAtTurnStart => !OddTurn;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        if (!turnStart || OddTurn) return;
        await PowerCmd.Apply<VigorPower>(choiceContext, beneficiary.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["WeakPower"].UpgradeValueBy(1M);
        DynamicVars["VigorPower"].UpgradeValueBy(1M);
    }
}

/// <summary>Image Pulse. Anthem can no longer trigger. Reduce all incoming damage by 20% (30%).</summary>
public class IpMuseZonda() : ImagePulseCard(2, CardRarity.Rare)
{
    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<AnthemPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Percent", 20M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpMuseZondaPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Percent"].UpgradeValueBy(10M);
}

/// <summary>Image Pulse. Copen Tagged-In: +20 to every Kudos gain. Gunvolt Tagged-In: +10 EP per card played. 2 (1) cost.</summary>
public class IpAsimov() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Apex), HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Kudos", IpAsimovPower.KudosBonus), new DynamicVar("EpGain", IpAsimovPower.EpBonus)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpAsimovPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Image Pulse: Gunvolt. Your Oversurge cards gain Replay 1, but Exhaust when played. 2 (1) cost.</summary>
public class IpAsimovAzureStriker() : ImagePulseCard(2, CardRarity.Rare)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Oversurge)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpAsimovAzureStrikerPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Image Pulse: Gunvolt. Your Attack damage +X%, X = your remaining EP %. 3 (2) cost.</summary>
public class IpNova() : ImagePulseCard(3, CardRarity.Rare)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpNovaPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Image Pulse: Copen. Your Attack damage +(Kudos / 10)%. 3 (2) cost.</summary>
public class IpMother() : ImagePulseCard(3, CardRarity.Rare)
{
    public override DuoMember? PulseMember => DuoMember.Copen;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Apex)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpMotherPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// Image Pulse: Gunvolt. Still active 5 turns after being equipped: plays 92nd Rite - Divine Ruin Arc (+) and is
/// unequipped (<see cref="KirinRitePower"/>).
/// </summary>
public class IpKirin() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromCard<DivineRuinArc>(IsUpgraded)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 5M), new DamageVar(50M, ValueProp.Move)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKirinPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(10M);
}

/// <summary>Image Pulse. Still active 8 turns after being equipped: plays 88th Rite - Pale Mist Refined (+) and is unequipped.</summary>
public class IpKirinXx() : ImagePulseCard(2, CardRarity.Rare)
{
    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromCard<PaleMistRefined>(IsUpgraded)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 8M), new DamageVar(99M, ValueProp.Move)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKirinXxPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(21M);
}

/// <summary>
/// Image Pulse. End of turn: heal 3 (4) HP if below 30% HP. Start of turn: remove 3 (4) Block from ALL enemies with
/// Block, then gain 3 (4) Vigor and 3 (4) Block.
/// </summary>
public class IpZed() : ImagePulseCard(2, CardRarity.Rare)
{
    private const decimal LowHp = 0.3m;

    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnStart => true;
    public override bool TriggersAtTurnEnd => Owner.Creature.CurrentHp < Owner.Creature.MaxHp * LowHp;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(3M),
        new DynamicVar("BlockLoss", 3M),
        new PowerVar<VigorPower>(3M),
        new BlockVar(3M, ValueProp.Unpowered),
    ];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpZedPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (Owner.Creature.CurrentHp < Owner.Creature.MaxHp * LowHp)
        {
            await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        }
    }

    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (Owner.Creature.CombatState is { } combatState)
        {
            foreach (var enemy in combatState.HittableEnemies.Where(e => e.Block > 0).ToList())
            {
                await CreatureCmd.LoseBlock(choiceContext, enemy, DynamicVars["BlockLoss"].BaseValue, Owner.Creature);
            }
        }
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
    }

    // Mission Control: the heal, Vigor and Block (the Block removal is on the enemies)
    public override bool SharesAtTurnStart => true;
    public override bool SharesAtTurnEnd => true;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        var creature = beneficiary.Creature;
        if (!turnStart)
        {
            if (creature.CurrentHp < creature.MaxHp * LowHp) await CreatureCmd.Heal(creature, DynamicVars.Heal.BaseValue);
            return;
        }
        await PowerCmd.Apply<VigorPower>(choiceContext, creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, null);
        await CreatureCmd.GainBlock(creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(1M);
        DynamicVars["BlockLoss"].UpgradeValueBy(1M);
        DynamicVars["VigorPower"].UpgradeValueBy(1M);
        DynamicVars.Block.UpgradeValueBy(1M);
    }
}

// ── Kirin's Rites (tokens played by her IPs) ─────────────────────────────────

/// <summary>Kirin's Rites: deal damage to ALL enemies. Tokens, Exhaust.</summary>
public abstract class KirinRite(int damage, int upgrade) : GvcCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(damage, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(upgrade);
}

/// <summary>92nd Rite - Divine Ruin Arc: deal 50 (60) damage to ALL enemies.</summary>
public class DivineRuinArc() : KirinRite(50, 10);

/// <summary>88th Rite - Pale Mist Refined: deal 99 (120) damage to ALL enemies.</summary>
public class PaleMistRefined() : KirinRite(99, 21);
