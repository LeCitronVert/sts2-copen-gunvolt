using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.RestSiteOptions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Relics;

/// <summary>Indigo Duo, upgraded: 100% of max EP, 300 Kudos, 4 additional rest site actions.</summary>
public class IndigoDestiny : IndigoRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override int EpPercent => 100;
    protected override int Kudos => 300;
    protected override int ExtraRestActions => 4;
}
