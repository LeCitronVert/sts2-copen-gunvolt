using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.RestSiteOptions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Relics;

/// <summary>
/// Starter relic. Gunvolt starts battles with 50% of his max EP, Copen with 100 Kudos. 2 additional actions at rest sites, where
/// you can also Talk with Gunvolt or Copen (<see cref="TalkOption"/>).
/// </summary>
public class IndigoDuo : IndigoRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override int EpPercent => 50;
    protected override int Kudos => 100;
    protected override int ExtraRestActions => 2;

    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<IndigoDestiny>();
}
