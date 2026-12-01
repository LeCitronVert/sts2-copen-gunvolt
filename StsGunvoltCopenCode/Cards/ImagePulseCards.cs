using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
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
/// "Image Pulse: X." cards. Playing one summons its IP (<see cref="ImagePulsePower"/>) and the card is put aside in the
/// <see cref="ImagePulsePile"/>; it goes to the Discard Pile once the IP is destroyed. The effect is the card's own (<see cref="TriggerPulse"/>),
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

    /// <summary>Whether this IP does something at the end of your turn (<see cref="TriggerPulse"/>).</summary>
    public virtual bool TriggersAtTurnEnd => true;

    /// <summary>Whether this IP does something at the start of your turn (<see cref="TriggerPulseTurnStart"/>).</summary>
    public virtual bool TriggersAtTurnStart => false;

    /// <summary>This copy's end-of-turn effect.</summary>
    public virtual Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power) => Task.CompletedTask;

    /// <summary>This copy's start-of-turn effect.</summary>
    public virtual Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        Task.CompletedTask;

    /// <summary>Whether Mission Control shares something of this IP at the start / end of your turn (<see cref="SharePulse"/>).</summary>
    public virtual bool SharesAtTurnStart => false;

    public virtual bool SharesAtTurnEnd => false;

    /// <summary>
    /// Mission Control: the part of this copy's effect that benefits its player, for <paramref name="beneficiary"/>
    /// (another player). Effects on the enemies aren't shared.
    /// </summary>
    public virtual Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart) => Task.CompletedTask;

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (await Summon(choiceContext) is not { } power)
        {
            // Nothing was equipped: discarded like any other card (it then skips its result pile)
            if (Pile?.Type == PileType.Play) await CardPileCmd.Add(this, PileType.Discard);
            return;
        }

        // Played again while already equipped (double plays): the extra copy is a clone
        if (Owner.Creature.Powers.OfType<ImagePulsePower>().Any(p => p.Cards.Contains(this)))
        {
            var copy = (ImagePulseCard)CreateClone();
            await CardPileCmd.AddGeneratedCardToCombat(copy, ImagePulsePile.ImagePulse, Owner);
            power.AddCard(copy);
            return;
        }

        power.AddCard(this);
    }

    /// <summary>Put aside in the Image Pulse pile while its IP is active (it goes back to the Discard Pile after).</summary>
    protected override CardLocation GetResultLocationForCardPlay() =>
        new(Owner, ImagePulsePile.ImagePulse, CardPilePosition.Bottom);
}

/// <summary>Image Pulse: Copen. At the end of your turn, gain 2 (3) Block and 20 (30) Kudos.</summary>
public class IpKohaku() : ImagePulseCard(1, CardRarity.Common)
{
    public override DuoMember? PulseMember => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Apex)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(2M, ValueProp.Unpowered),
        new DynamicVar("Kudos", 20M),
    ];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKohakuPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        Benefit(Owner, power);

    public override bool SharesAtTurnEnd => true;

    public override Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart) => turnStart ? Task.CompletedTask : Benefit(beneficiary, power);

    private async Task Benefit(Player player, ImagePulsePower power)
    {
        await CreatureCmd.GainBlock(player.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
        EpKudos.GainKudos(player, DynamicVars["Kudos"].IntValue, power.Title.GetFormattedText());
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(1M);
        DynamicVars["Kudos"].UpgradeValueBy(10M);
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
        if (Owner.Creature.CombatState is not { } combatState) return;
        foreach (var enemy in combatState.HittableEnemies.Where(e => e.HasPower<RazorSlicedPower>()).ToList())
        {
            await CreatureCmd.Damage(choiceContext, enemy, DynamicVars["HpLoss"].BaseValue,
                ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature, null, null);
        }
    }

    protected override void OnUpgrade() => DynamicVars["HpLoss"].UpgradeValueBy(1M);
}

/// <summary>Image Pulse: Copen. At the end of your turn, deal 4 (5) Razor damage to ALL enemies.</summary>
public class IpCopenAdeptSlayer() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Razor)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4M, ValueProp.Unpowered)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpCopenAdeptSlayerPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        RazorHelper.RazorDamageAll(choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1M);
}
