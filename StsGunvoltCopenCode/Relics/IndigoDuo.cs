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
/// Starter relic. Gunvolt starts battles with 50 EP, Copen with 100 Kudos. 2 additional actions at rest sites, where
/// you can also Talk with Gunvolt or Copen (<see cref="TalkOption"/>).
/// </summary>
public class IndigoDuo : IndigoRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override int Ep => 50;
    protected override int Kudos => 100;
    protected override int ExtraRestActions => 2;

    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<IndigoDestiny>();
}

/// <summary>Indigo Duo, upgraded: 100 EP, 300 Kudos, 4 additional rest site actions.</summary>
public class IndigoDestiny : IndigoRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override int Ep => 100;
    protected override int Kudos => 300;
    protected override int ExtraRestActions => 4;
}

/// <summary>Shared logic of Indigo Duo and Indigo Destiny.</summary>
public abstract class IndigoRelic : StsGunvoltCopenRelic, IGvcCombatStartBonus
{
    protected abstract int Ep { get; }
    protected abstract int Kudos { get; }
    protected abstract int ExtraRestActions { get; }

    /// <summary>Additional actions already taken at the current rest site.</summary>
    private int _extraActionsUsed;

    public int StartingEp => Ep;
    public int StartingKudos => Kudos;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("EP", Ep),
        new DynamicVar("Kudos", Kudos),
        new DynamicVar("Actions", ExtraRestActions),
    ];

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        _extraActionsUsed = 0;
        return Task.CompletedTask;
    }

    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (player != Owner || !DuoSave.IsDuo(player)) return false;
        options.Add(new TalkOption(player, DuoMember.Gunvolt));
        options.Add(new TalkOption(player, DuoMember.Copen));
        return true;
    }

    /// <summary>Called once per rest site action taken: keeps the other options open for the extra actions.</summary>
    public override bool ShouldDisableRemainingRestSiteOptions(Player player)
    {
        if (player != Owner || _extraActionsUsed >= ExtraRestActions) return true;
        _extraActionsUsed++;
        Flash();
        return false;
    }
}
