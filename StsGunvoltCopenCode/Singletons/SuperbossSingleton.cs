using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Encounters;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Singletons;

/// <summary>A superboss fight's end fades his music out (the run's own music comes back).</summary>
public class SuperbossSingleton() : CustomSingletonModel(HookType.Run)
{
    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (room.Encounter is SuperbossEncounter) SuperbossMusic.Stop();
        return Task.CompletedTask;
    }
}
