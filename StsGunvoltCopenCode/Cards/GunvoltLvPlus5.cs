using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Gunvolt Lv.+5: +5% (6%) damage for Gunvolt, permanently.</summary>
public class GunvoltLvPlus5() : LevelCard(CardRarity.Rare, 10, 5, "gunvolt_lv_3")
{
    public override DuoMember Member => DuoMember.Gunvolt;
}
