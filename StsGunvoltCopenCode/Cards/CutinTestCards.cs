using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Test tokens (console only): 0 cost, no effect, they just play a skill cut-in, whatever the cut-in setting.
/// Played by another character, they show that character's select illustration instead.
/// </summary>
public abstract class CutinTestCard() : GvcCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public override bool ForceCutin => true;

    // No art of their own: the mod's placeholder portrait
    public override string CustomPortraitPath => "card.png".BigCardImagePath();
    public override string PortraitPath => "card.png".CardImagePath();
    public override string BetaPortraitPath => "card.png".CardImagePath();

    protected override Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) => Task.CompletedTask;
}

/// <summary>Plays Gunvolt's skill cut-in.</summary>
public class GunvoltCutin : CutinTestCard
{
    public override DuoMember? CutinMember => DuoMember.Gunvolt;
}

/// <summary>Plays Copen's skill cut-in.</summary>
public class CopenCutin : CutinTestCard
{
    public override DuoMember? CutinMember => DuoMember.Copen;
}
