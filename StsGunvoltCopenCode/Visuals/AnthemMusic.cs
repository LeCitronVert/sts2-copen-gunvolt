using BaseLib.Audio;
using Godot;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Anthem's song replaces the run music while it lasts: Lola's "Igniter" for Copen, Lumen's "Reincarnation" for
/// Gunvolt. Local audio only.
/// </summary>
public static class AnthemMusic
{
    private static readonly string Igniter = Path.Join(MainFile.ResPath, "audio", "igniter.mp3");
    private static readonly string Reincarnation = Path.Join(MainFile.ResPath, "audio", "reincarnation.mp3");

    private static AudioStreamPlayer? _player;

    public static void Init()
    {
        DuoTagIn.AnthemStarted += (_, member) => Play(member);
    }

    public static void Play(DuoMember revived)
    {
        var path = revived == DuoMember.Copen ? Igniter : Reincarnation;
        if (!ResourceLoader.Exists(path)) return;

        StopPlayer();
        RunMusic.Pause();
        _player = ModMusic.Play(path);
    }

    public static void Stop()
    {
        if (_player == null) return;
        StopPlayer();
        RunMusic.Resume();
    }

    /// <summary>The fight is over: the song fades out instead of being cut.</summary>
    public static void FadeOutAfterCombat()
    {
        if (_player == null) return;
        ModMusic.FadeOut(_player);
        _player = null;
        RunMusic.Resume();
    }

    private static void StopPlayer()
    {
        ModMusic.StopNow(_player);
        _player = null;
    }
}
