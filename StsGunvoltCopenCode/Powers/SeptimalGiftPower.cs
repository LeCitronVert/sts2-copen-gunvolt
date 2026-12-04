using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Septimal Gift on a character without EP of their own: <c>Amount</c> EP. EP cards spend them when there are enough
/// (<see cref="EpKudos.PayEp"/>), and they absorb unblocked attack damage after Mistic Noct's
/// (<see cref="EpKudos.AbsorbDamage"/>). Lost when the character enters Overheat.
/// </summary>
public class SeptimalGiftPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is OverheatPower && power.Owner == Owner && amount > 0) await PowerCmd.Remove(this);
    }
}
