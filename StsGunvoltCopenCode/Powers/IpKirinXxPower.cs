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

/// <summary>Kirin XX: Kirin's sprite, greyed and cold.</summary>
public class IpKirinXxPower : KirinRitePower
{
    public override DuoMember? Member => null;
    public override string SpriteName => "ip_kirin_xx";
    public static readonly Color Tint = new(0.7f, 0.75f, 0.95f);

    public override Color SpriteTint => Tint;
    protected override string CutinArt => "kirin_xx";

    protected override CardModel CreateRite(Player player, bool upgraded)
    {
        var rite = Owner.CombatState!.CreateCard<PaleMistRefined>(player);
        if (upgraded) CardCmd.Upgrade(rite, CardPreviewStyle.None);
        return rite;
    }
}
