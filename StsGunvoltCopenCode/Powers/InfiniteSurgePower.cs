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

/// <summary>
/// Infinite Surge: EP costs are 0 and Copen's Kudos can't be lost for <c>Amount</c> turns
/// (<see cref="EpKudos.EffectiveEpCost"/>, <see cref="EpKudos.TakeKudosHit"/>).
/// </summary>
public class InfiniteSurgePower : TurnsPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
}
