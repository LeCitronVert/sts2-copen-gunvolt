using MegaCrit.Sts2.Core.Rooms;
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

public class IpMytylPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_mytyl";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (23, 47, 1);

    /// <summary>Fight won with it equipped: each copy heals Copen (only him) by his Kudos / its divisor.</summary>
    public override async Task AfterCombatVictory(CombatRoom room)
    {
        if (Owner.Player is not { } player) return;
        foreach (var card in Cards.OfType<IpMytyl>().ToList())
        {
            await DuoHpMirror.HealOnly(player, DuoMember.Copen, card.HealAmount);
        }
    }
}
