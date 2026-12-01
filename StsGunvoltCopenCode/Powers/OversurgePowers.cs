using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>A power that lasts <c>Amount</c> of your turns (counting down at the end of each of them).</summary>
public abstract class TurnsPower : StsGunvoltCopenPower
{
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Decrement(this);
    }
}

/// <summary>
/// Shadowstriker: the next card you play this turn is played <c>Amount</c> additional times. Gunvolt's muted blue
/// doubles stand at his sides until then (<see cref="SkillFx.ShowDoubles"/>).
/// </summary>
public class ShadowstrikerPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner ? playCount + Amount : playCount;

    public override async Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card.Owner.Creature == Owner) await PowerCmd.Remove(this);
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        SkillFx.ShowDoubles(Owner);
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) await PowerCmd.Remove(this);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SkillFx.HideDoubles(oldOwner);
        return Task.CompletedTask;
    }
}

/// <summary>Septimal Surge: EP costs are halved (rounded up) for <c>Amount</c> turns (<see cref="EpKudos.EffectiveEpCost"/>).</summary>
public class SeptimalSurgePower : TurnsPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
}

/// <summary>
/// Infinite Surge: EP costs are 0 and Copen's Kudos can't be lost for <c>Amount</c> turns
/// (<see cref="EpKudos.EffectiveEpCost"/>, <see cref="EpKudos.TakeKudosHit"/>).
/// </summary>
public class InfiniteSurgePower : TurnsPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
}

/// <summary>Septimal Burst: your Oversurge Attacks are played <c>Amount</c> additional times (EP is paid once).</summary>
public class SeptimalBurstPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner && card is GvcCard { IsOversurge: true, Type: CardType.Attack }
            ? playCount + Amount
            : playCount;
}

/// <summary>Handmade Necklace (Gunvolt): incoming damage -<c>Amount</c>, -<c>Amount</c> more per Tagged enemy.</summary>
public class HandmadeNecklacePower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, MegaCrit.Sts2.Core.ValueProps.ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || dealer is not { IsEnemy: true } || Owner.CombatState is not { } combatState) return 0m;
        var tagged = combatState.Enemies.Count(e => e.IsAlive && e.HasPower<TagPower>());
        return -Amount * (1 + tagged);
    }
}
