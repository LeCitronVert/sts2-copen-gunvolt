using BaseLib.Audio;
using Godot;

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
        RunMusic.Pause();
        _player = ModMusic.Play(Talk);
    }

    public static void Stop()
    {
        if (_player == null) return;
        StopPlayer();
        RunMusic.Resume();
    }

    private static void StopPlayer()
    {
        ModMusic.StopNow(_player);
        _player = null;
    }
}
