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

/// <summary>MOTHER: your attack damage +(Kudos / 10)%, per copy.</summary>
public class IpMotherPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_mother";
    public override (int Width, int Height, int Frames) SpriteStrip => (65, 87, 1);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!Benefits(dealer) || !props.IsPoweredAttack() || Owner.Player is not { } player) return 1m;
        return 1m + EpKudos.Get(player).Kudos / 1000m;
    }
}
