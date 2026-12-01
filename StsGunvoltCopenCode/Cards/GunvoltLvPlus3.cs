using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Gunvolt Lv.+3: +3% (4%) damage for Gunvolt, permanently.</summary>
public class GunvoltLvPlus3() : LevelCard(CardRarity.Uncommon, 6, 2, "gunvolt_lv_2")
{
    public override DuoMember Member => DuoMember.Gunvolt;
}
