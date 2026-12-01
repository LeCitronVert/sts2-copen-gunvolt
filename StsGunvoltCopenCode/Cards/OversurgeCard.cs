using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Gunvolt's Oversurge cards: Tags-In Gunvolt, any number of upgrades (one copy per deck).</summary>
public abstract class OversurgeCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : GvcCard(cost, type, rarity, target)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;
    public override bool IsOversurge => true;
}
