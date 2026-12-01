using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Asimov: +<see cref="KudosBonus"/> to every Kudos gain while Copen is Tagged-In (<see cref="EpKudos.GainKudos"/>),
/// +<see cref="EpBonus"/> EP per card played while Gunvolt is. Other characters get both. Per copy.
/// </summary>
public class IpAsimovPower : ImagePulsePower
{
    public const int KudosBonus = 20;
    public const int EpBonus = KudosBonus / 2;

    public override DuoMember? Member => null;
    public override string SpriteName => "ip_asimov";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (31, 72, 1);

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner || Owner.Player is not { } player) return;
        if (DuoSave.IsDuo(player) && DuoSave.Active(player) != DuoMember.Gunvolt) return;
        await EpKudos.GainEp(player, EpBonus);
    }
}
