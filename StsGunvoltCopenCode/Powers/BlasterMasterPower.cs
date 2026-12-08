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
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Blaster Master: Copen's Razor damage is multiplied by 1 + <c>Amount</c> (x2, x3 upgraded), only for the first card
/// dealing Razor damage each turn (all of that card's hits).
/// </summary>
public class BlasterMasterPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>The first card that dealt Copen's Razor damage this turn.</summary>
    private CardModel? _boostedCard;

    /// <summary>That card's play is over: no more boost this turn.</summary>
    private bool _spent;

    private bool IsCopenRazor(Creature? dealer, CardModel? cardSource, ValueProp props)
    {
        if (dealer != Owner || cardSource == null || !props.IsPoweredAttack()) return false;
        if (!cardSource.CanonicalKeywords.Contains(GvcKeywords.Razor)) return false;
        return Owner.Player is not { } player || !DuoSave.IsDuo(player) || DuoSave.Active(player) == DuoMember.Copen;
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!IsCopenRazor(dealer, cardSource, props)) return 1m;
        if (_spent || (_boostedCard != null && _boostedCard != cardSource)) return 1m;
        return 1m + Amount;
    }

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (_boostedCard == null && !_spent && IsCopenRazor(dealer, cardSource, props))
        {
            _boostedCard = cardSource;
            Flash();
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_boostedCard != null && cardPlay.Card == _boostedCard) _spent = true;
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return Task.CompletedTask;
        _boostedCard = null;
        _spent = false;
        return Task.CompletedTask;
    }
}
