using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Arc Unleash (Oversurge, Gunvolt): Copen's Attacks consume 10 EP but deal <c>Amount</c> more damage (Overheating
/// after the card if there wasn't enough EP). While Overheated they're normal attacks. Other characters: all their
/// Attacks.
/// </summary>
public class ArcUnleashPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public const int EpCost = 10;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private int _pendingOverheat;
    private CardModel? _charged;

    /// <summary>Whether <paramref name="card"/> is played by Copen (after its own Tag-In).</summary>
    private bool IsCopenAttack(CardModel card)
    {
        if (card.Owner?.Creature != Owner || card.Type != CardType.Attack) return false;
        var player = card.Owner;
        if (!DuoSave.IsDuo(player)) return true;
        var member = (card as GvcCard)?.TagsIn ?? DuoSave.Active(player);
        return member == DuoMember.Copen;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (!IsCopenAttack(card) || card.Owner is not { } player || EpKudos.IsOverheated(player)) return Task.CompletedTask;
        Flash();
        _charged = card;
        _pendingOverheat = EpKudos.PayEp(player, EpCost);
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || cardSource == null || cardSource != _charged) return 0m;
        return Amount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card != _charged || cardPlay.Card.Owner is not { } player) return;
        _charged = null;
        var turns = _pendingOverheat;
        _pendingOverheat = 0;
        await EpKudos.EnterOverheat(choiceContext, player, turns);
    }
}
