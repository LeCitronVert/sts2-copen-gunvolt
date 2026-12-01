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

/// <summary>Zonda: her female form on odd turns (Weak), his male form on even turns (Vigor).</summary>
public class IpZondaPower : ImagePulsePower
{
    public override DuoMember? Member => null;

    private bool OddTurn => (Owner.CombatState?.RoundNumber ?? 1) % 2 == 1;

    public override string SpriteName => OddTurn ? "ip_zonda_female" : "ip_zonda_male";
    // Female Zonda's art faces left, male Zonda's faces right
    public override bool SpriteFacesLeft => OddTurn;

    public override (int Width, int Height, int Frames) SpriteStrip => OddTurn ? (67, 72, 1) : (49, 76, 1);
}
