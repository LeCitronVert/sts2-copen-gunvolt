using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Plays Copen's skill cut-in.</summary>
public class CopenCutin : CutinTestCard
{
    public override DuoMember? CutinMember => DuoMember.Copen;
}
