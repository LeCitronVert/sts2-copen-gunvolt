using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Pauses and resumes the run's music around the mod's own tracks (Talk, Songs, Anthem), the superbosses' included
/// (<see cref="SuperbossMusic"/>).
/// <para>Never <see cref="NRunMusicController.StopMusic"/>: that's the leave-the-run teardown (stops the ambience,
/// forgets the track, unloads the act's FMOD banks). Nothing brings the music back after it, so every later fight is
/// silent, and the campfire going out (the rest site's last action) hangs the game inside FMOD.</para>
/// <para>Not <see cref="NRunMusicController.StopCustomMusic"/> to resume either: it always resumes on the after-combat
/// part ("Progress" 7) and drops a boss's own music.</para>
/// </summary>
public static class RunMusic
{
    /// <summary>Silences the run's music track only (what <see cref="NRunMusicController.PlayCustomMusic"/> does).</summary>
    public static void Pause()
    {
        SuperbossMusic.Pause();
        if (NRunMusicController.Instance is not { } controller || NonInteractiveMode.IsActive) return;
        Traverse.Create(controller).Field<Node>("_proxy").Value?.Call("stop_music");
    }

    /// <summary>
    /// Brings the run's music back: the encounter's own music during a fight that has one (bosses), else the act's
    /// track on the current room's part (battle, after-combat, rest…).
    /// </summary>
    public static void Resume()
    {
        // A superboss's own track is the fight's music: it comes back instead of the game's
        if (SuperbossMusic.IsActive)
        {
            SuperbossMusic.Resume();
            return;
        }
        if (NRunMusicController.Instance is not { } controller || NonInteractiveMode.IsActive) return;
        var traverse = Traverse.Create(controller);
        var proxy = traverse.Field<Node>("_proxy").Value;
        if (proxy == null) return;
        proxy.Call("stop_music");

        if (CombatManager.Instance.IsInProgress
            && CombatManager.Instance.DebugOnlyGetState()?.Encounter is { HasBgm: true } encounter)
        {
            proxy.Call("update_music", encounter.CustomBgm);
            return;
        }

        var track = traverse.Field<string?>("_currentTrack").Value;
        if (track == null) return;
        proxy.Call("update_music", track);
        if (traverse.Field<IRunState>("_runState").Value?.CurrentRoom is { } room)
        {
            // GetTrack returns the private MusicProgressTrack enum: the parameter takes its number
            var progress = Convert.ToInt32(traverse.Method("GetTrack", room.RoomType).GetValue());
            proxy.Call("update_global_parameter", "Progress", progress);
        }
    }
}
