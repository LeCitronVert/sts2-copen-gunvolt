using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Encounters;

/// <summary>
/// Shared base of the superboss fights, entered from <see cref="Events.SuperbossEvent"/>, never from an act's pool.
/// Boss room (boss rewards; its "Proceed" leads to the Architect, Superboss/SuperbossActPatch.cs), in the Architect's
/// room "for now" (sheet). Their music is the mod's own (Visuals/SuperbossMusic.cs).
/// </summary>
public abstract class SuperbossEncounter() : CustomEncounterModel(RoomType.Boss)
{
    public override bool IsValidForAct(ActModel act) => false;

    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, Rng rng) =>
        new("the_architect_event_encounter", rng);

    /// <summary>The battle music (audio/(name)_battle.mp3) and the cutscene's (audio/(name)_dialogue.mp3).</summary>
    public abstract string MusicName { get; }
}
