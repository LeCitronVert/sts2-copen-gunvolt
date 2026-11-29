using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// "Image Pulse: X." cards. Playing one summons its IP (<see cref="ImagePulsePower"/>) and the card leaves play; a clone
/// of it goes to the Discard Pile once the IP is destroyed. The effect is the card's own (<see cref="TriggerPulse"/>),
/// at the end of each of your turns.
/// </summary>
public abstract class ImagePulseCard(int cost, CardRarity rarity) : GvcCard(cost, CardType.Skill, rarity, TargetType.Self)
{
    /// <summary>The character the IP works for (null: both). "Image Pulse: Copen." Tags-In Copen too.</summary>
    public abstract DuoMember? PulseMember { get; }

    public override DuoMember? TagsIn => PulseMember;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.ImagePulse];

    /// <summary>Applies this IP's power (adds a copy if it's already active) and returns it.</summary>
    protected abstract Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext);

    /// <summary>This copy's end-of-turn effect.</summary>
    public abstract Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power);

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        // The clone is what comes back when the IP is destroyed (the played card leaves combat)
        var returning = (ImagePulseCard)CreateClone();
        if (await Summon(choiceContext) is { } power) power.AddCard(returning);
    }

    /// <summary>Removed from play while its IP is active.</summary>
    protected override CardLocation GetResultLocationForCardPlay() =>
        new(Owner, PileType.None, CardPilePosition.Bottom);
}

/// <summary>Image Pulse: Copen. At the end of your turn, gain 2 Block and 20 Kudos.</summary>
public class IpKohaku() : ImagePulseCard(1, CardRarity.Common)
{
    public override DuoMember? PulseMember => DuoMember.Copen;

    //todo : upgrade not specified
    protected override bool HasUpgrade => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Apex)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(2M, ValueProp.Unpowered),
        new DynamicVar("Kudos", 20M),
    ];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKohakuPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
        EpKudos.GainKudos(Owner, DynamicVars["Kudos"].IntValue);
    }
}

/// <summary>Image Pulse: Copen. At the end of your turn, enemies with Razor Sliced lose 2 (3) HP.</summary>
public class IpNull() : ImagePulseCard(1, CardRarity.Common)
{
    public override DuoMember? PulseMember => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<RazorSlicedPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HpLoss", 2M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpNullPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        // The stored clone is in no pile, so its own CombatState is null: go through the owner
        if (Owner.Creature.CombatState is not { } combatState) return;
        foreach (var enemy in combatState.HittableEnemies.Where(e => e.HasPower<RazorSlicedPower>()).ToList())
        {
            await CreatureCmd.Damage(choiceContext, enemy, DynamicVars["HpLoss"].BaseValue,
                ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature, null, null);
        }
    }

    protected override void OnUpgrade() => DynamicVars["HpLoss"].UpgradeValueBy(1M);
}

/// <summary>Image Pulse: Copen. At the end of your turn, deal 4 (5) damage and apply 4 (5) Razor Sliced to ALL enemies.</summary>
public class IpCopenAdeptSlayer() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<RazorSlicedPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4M, ValueProp.Unpowered),
        new DynamicVar("Sliced", 4M),
    ];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpCopenAdeptSlayerPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        // The stored clone is in no pile, so its own CombatState is null: go through the owner
        if (Owner.Creature.CombatState is not { } combatState) return;
        var enemies = combatState.HittableEnemies.ToList();
        await CreatureCmd.Damage(choiceContext, enemies, DynamicVars.Damage.BaseValue, ValueProp.Unpowered,
            Owner.Creature, null, null);
        foreach (var enemy in enemies)
        {
            await RazorHelper.ApplyRazorSliced(choiceContext, enemy, DynamicVars["Sliced"].IntValue, Owner.Creature, null);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1M);
        DynamicVars["Sliced"].UpgradeValueBy(1M);
    }
}
