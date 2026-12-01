using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Audio;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Songs (the Song keyword) replace the run music while their power is on the Tagged-In character: Lumen's "Beyond the
/// Blue" (Gunvolt), Lola's "Beyond Probability" (Darkness Trigger, Copen). A singer's song is paused while their character is Tagged out, and resumes where it was on Tag-In. Anthem's
/// music (<see cref="AnthemMusic"/>) takes precedence. Local audio only; synced from the duo HUD's refresh.
/// </summary>
public static class SongMusic
{
    private static AudioStreamPlayer? _player;
    private static string? _song;

    /// <summary>The song the creature's powers ask for, if any.</summary>
    private static string? Wanted(Creature creature) =>
        creature.HasPower<DarknessTriggerPower>() ? "beyond_probability"
        : creature.HasPower<BeyondTheBluePower>() ? "beyond_the_blue"
        : null;

    /// <summary>Whether a power is one of the songs (to pause it while its singer's character is Tagged out).</summary>
    public static bool IsSong(MegaCrit.Sts2.Core.Models.PowerModel power) =>
        power is BeyondTheBluePower or DarknessTriggerPower;

    /// <param name="waitingOnPartner">Whether a song power waits with the Tagged-out partner (then it's paused).</param>
    public static void Sync(Creature creature, bool waitingOnPartner)
    {
        if (creature.HasPower<AnthemPower>()) return;
        var wanted = Wanted(creature);
        if (wanted == null)
        {
            // Tagged out: paused (the power waits on the partner's side); otherwise it's over
            if (waitingOnPartner && Valid(_player)) _player!.StreamPaused = true;
            else Stop();
            return;
        }
        if (wanted == _song && Valid(_player))
        {
            _player!.StreamPaused = false;
            return;
        }
        Play(wanted);
    }

    private static bool Valid(AudioStreamPlayer? player) => player != null && GodotObject.IsInstanceValid(player);

    private static void Play(string song)
    {
        var path = Path.Join(MainFile.ResPath, "audio", song + ".mp3");
        if (!ResourceLoader.Exists(path)) return;
        StopPlayer();
        NRunMusicController.Instance?.StopMusic();
        var sound = new ModSound(path, ModAudio.SoundType.Music);
        if (sound.GetOrLoadStream() is AudioStreamMP3 mp3) mp3.Loop = true;
        _player = ModAudio.PlaySoundInRun(sound);
        _song = song;
    }

    public static void Stop()
    {
        if (_player == null) return;
        StopPlayer();
        NRunMusicController.Instance?.StopCustomMusic();
    }

    private static void StopPlayer()
    {
        if (Valid(_player))
        {
            _player!.Stop();
            _player.GetParent()?.RemoveChild(_player);
        }
        _player = null;
        _song = null;
    }
}
