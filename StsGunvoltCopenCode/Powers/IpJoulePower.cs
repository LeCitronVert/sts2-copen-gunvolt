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

public class IpJoulePower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_joule";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (21, 52, 1);

    /// <summary>
    /// Gunvolt's EP absorbed damage and he didn't Overheat (<see cref="EpKudos.AfterAbsorb"/>): each copy gives its EP back.
    /// </summary>
    public async Task AfterAbsorbWithoutOverheat(Player player)
    {
        Flash();
        foreach (var card in Cards) await EpKudos.GainEp(player, card.DynamicVars[IpJoule.EpGainVar].IntValue);
    }
}
