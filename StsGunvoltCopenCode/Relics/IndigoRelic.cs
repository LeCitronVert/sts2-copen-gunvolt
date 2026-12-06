using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.RestSiteOptions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Relics;

/// <summary>Shared logic of Indigo Duo and Indigo Destiny.</summary>
public abstract class IndigoRelic : StsGunvoltCopenRelic, IGvcCombatStartBonus
{
    /// <summary>Starting EP, as a % of Gunvolt's max EP.</summary>
    protected abstract int EpPercent { get; }
    protected abstract int Kudos { get; }
    protected abstract int ExtraRestActions { get; }

    /// <summary>Additional actions already taken at the current rest site.</summary>
    private int _extraActionsUsed;

    public int StartingEpPercent => EpPercent;
    public int StartingKudos => Kudos;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("EP", EpPercent),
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
