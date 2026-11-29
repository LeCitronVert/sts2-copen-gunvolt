using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Audio;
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
        NRunMusicController.Instance?.StopMusic();
        var sound = new ModSound(path, ModAudio.SoundType.Music);
        if (sound.GetOrLoadStream() is AudioStreamMP3 mp3) mp3.Loop = true;
        _player = ModAudio.PlaySoundInRun(sound);
    }

    public static void Stop()
    {
        if (_player == null) return;
        StopPlayer();
        NRunMusicController.Instance?.StopCustomMusic();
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
