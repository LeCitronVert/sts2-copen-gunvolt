using BaseLib.Audio;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The Talk theme replaces the run music while a rest site chat (<see cref="RestChat"/>) is open. Local audio only;
/// does nothing if audio/talk.mp3 is missing.
/// </summary>
public static class TalkMusic
{
    private static readonly string Talk = Path.Join(MainFile.ResPath, "audio", "talk.mp3");

    private static AudioStreamPlayer? _player;

    public static void Play()
    {
        if (!ResourceLoader.Exists(Talk)) return;

        StopPlayer();
        PauseRunMusic();
        var sound = new ModSound(Talk, ModAudio.SoundType.Music);
        if (sound.GetOrLoadStream() is AudioStreamMP3 mp3) mp3.Loop = true;
        _player = ModAudio.PlaySoundInRun(sound);
    }

    public static void Stop()
    {
        if (_player == null) return;
        StopPlayer();
        ResumeRunMusic();
    }

    /// <summary>
    /// Silences the run's music track only (what <see cref="NRunMusicController.PlayCustomMusic"/> does), so
    /// <see cref="ResumeRunMusic"/> can bring it back. Never <see cref="NRunMusicController.StopMusic"/>:
    /// that's the leave-the-run teardown (stops the ambience, forgets the track, unloads the act's FMOD banks), after
    /// which the campfire going out (the rest site's last action) hangs the game inside FMOD.
    /// </summary>
    private static void PauseRunMusic()
    {
        if (NRunMusicController.Instance is not { } controller || NonInteractiveMode.IsActive) return;
        Traverse.Create(controller).Field<Node>("_proxy").Value?.Call("stop_music");
    }

    /// <summary>
    /// Brings the run's music track back, on the current room's part. Not <see cref="NRunMusicController.StopCustomMusic"/>:
    /// it always resumes on the after-combat part ("Progress" 7), the battle music.
    /// </summary>
    private static void ResumeRunMusic()
    {
        if (NRunMusicController.Instance is not { } controller || NonInteractiveMode.IsActive) return;
        var traverse = Traverse.Create(controller);
        var proxy = traverse.Field<Node>("_proxy").Value;
        if (proxy == null) return;
        proxy.Call("stop_music");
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

    private static void StopPlayer()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player))
        {
            _player.Stop();
            _player.GetParent()?.RemoveChild(_player);
        }
        _player = null;
    }
}
