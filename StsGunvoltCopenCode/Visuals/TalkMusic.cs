using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Audio;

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
        NRunMusicController.Instance?.StopMusic();
        var sound = new ModSound(Talk, ModAudio.SoundType.Music);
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
