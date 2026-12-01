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
