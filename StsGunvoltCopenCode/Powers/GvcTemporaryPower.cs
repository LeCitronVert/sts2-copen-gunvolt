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
/// Gives (or takes, <see cref="IsPositive"/> false) <c>Amount</c> of <typeparamref name="T"/> until the end of the
/// owner's turn (or its <see cref="Turns"/>th turn), like the game's temporary Strength powers. Stacking it again
/// starts the count over. Shared by the duo, like the stat it lends (<see cref="IDuoSharedPower"/>).
/// </summary>
public abstract class GvcTemporaryPower<T> : StsGunvoltCopenPower, IDuoSharedPower where T : PowerModel
{
    protected virtual bool IsPositive => true;
    private int Sign => IsPositive ? 1 : -1;

    /// <summary>How many of the owner's turn ends it lasts.</summary>
    public virtual int Turns => 1;

    /// <summary>The owner's turn ends since it was last applied or stacked.</summary>
    private int _turnsEnded;

    public override PowerType Type => IsPositive ? PowerType.Buff : PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        await PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), target, Sign * amount, applier, cardSource, silent: true);
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this) return;
        _turnsEnded = 0;
        if (amount == Amount) return;
        await PowerCmd.Apply<T>(choiceContext, Owner, Sign * amount, applier, cardSource, silent: true);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        if (++_turnsEnded < Turns) return;
        Flash();
        var amount = Amount;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<T>(choiceContext, Owner, -Sign * amount, Owner, null);
    }
}
