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
/// Dogvolt: Gunvolt can't Tag-In for <c>Amount</c> turns, or until Copen is KO'd (<see cref="DuoTagIn.AfterDeathPrevented"/>).
/// Meanwhile, Copen's Kudos can't be lost (<see cref="EpKudos.TakeKudosHit"/>). Gunvolt waits behind Copen in his dog form
/// (<see cref="DuoVisuals"/>).
/// </summary>
public class DogvoltPower : TurnsPower, IDuoSharedPower, IBlocksGunvoltTagIn
{
    public override PowerType Type => PowerType.Buff;
}
