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
/// Asimov, Azure Striker: your Oversurge cards are played once more per copy (EP paid once), but Exhaust
/// (<see cref="Singletons.DuoCombatSingleton.ModifyCardPlayResultLocation"/>).
/// </summary>
public class IpAsimovAzureStrikerPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_asimov_azure_striker";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (44, 84, 1);

    /// <summary>Whether this IP makes <paramref name="card"/> Exhaust (the card's owner's own IP, while active).</summary>
    public bool Affects(CardModel card) => IsActive && card.Owner.Creature == Owner && card is GvcCard { IsOversurge: true };

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        Affects(card) ? playCount + 1 : playCount;
}
