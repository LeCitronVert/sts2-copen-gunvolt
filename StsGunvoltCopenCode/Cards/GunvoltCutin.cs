using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Plays Gunvolt's skill cut-in.</summary>
public class GunvoltCutin : CutinTestCard
{
    public override DuoMember? CutinMember => DuoMember.Gunvolt;
}
