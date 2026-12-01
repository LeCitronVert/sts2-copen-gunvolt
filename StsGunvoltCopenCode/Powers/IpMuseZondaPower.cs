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

/// <summary>Muse Zonda: incoming damage reduced by each copy's %, and Anthem can't trigger (<see cref="DuoTagIn.DecideOnDeath"/>).</summary>
public class IpMuseZondaPower : ImagePulsePower
{
    public override DuoMember? Member => null;
    public override string SpriteName => "ip_muse_zonda";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (32, 58, 1);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!Benefits(target)) return 1m;
        return Cards.Aggregate(1m, (m, card) => m * (1m - card.DynamicVars["Percent"].BaseValue / 100m));
    }
}
