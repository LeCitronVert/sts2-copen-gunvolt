using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Songs (the Song keyword) replace the run music while their power is on the Tagged-In character: Lumen's "Beyond the
/// Blue" (Gunvolt), Lola's "Beyond Probability" (Darkness Trigger, Copen), Lumen's "Memoria of He" (Gunvolt), Lumen and Lola's
/// "Indigo Destiny" (Indigo Duet and Cychronicle, both) and the Djinn's "Boundless Myth" (Djinn's Wish, both). While a singer's
/// character is Tagged out and the Tagged-In one has no song, it keeps playing quieter and muffled (a low-pass bus), back
/// to normal on Tag-In. Anthem's
/// music (<see cref="AnthemMusic"/>) takes precedence. Local audio only; synced from the duo HUD's refresh.
/// </summary>
public static class SongMusic
{
    private static AudioStreamPlayer? _player;
    private static string? _song;

    /// <summary>The song the creature's powers ask for, if any.</summary>
    private static string? Wanted(Creature creature) =>
        creature.HasPower<FatefulReincarnationPower>() ? "fateful_reincarnation"
        : creature.HasPower<DjinnsWishPower>() ? "boundless_myth"
        : creature.HasPower<DarknessTriggerPower>() ? "beyond_probability"
        : creature.HasPower<IndigoDuetPower>() ? "indigo_destiny"
        // Cychronicle: Lumen and Lola's duet too
        : creature.HasPower<CychroniclePower>() ? "indigo_destiny"
        : creature.HasPower<MemoriaOfHePower>() ? "memoria_of_he"
        : creature.HasPower<BeyondTheBluePower>() ? "beyond_the_blue"
        : null;

    /// <summary>Whether a power is one of the songs (to pause it while its singer's character is Tagged out).</summary>
    public static bool IsSong(MegaCrit.Sts2.Core.Models.PowerModel power) =>
        power is BeyondTheBluePower or DarknessTriggerPower or MemoriaOfHePower or FatefulReincarnationPower;

    /// <param name="waitingOnPartner">Whether a song power waits with the Tagged-out partner (then it plays muffled).</param>
    /// <summary>A song playing whatever the powers say (Vanishing World), until <see cref="EndForced"/>.</summary>
    private static bool _forced;

    public static void PlayForced(string song)
    {
        if (_forced && song == _song && Valid(_player)) return; // Already playing: don't restart it
        AnthemMusic.Stop();
        _forced = true;
        Play(song);
    }

    public static void EndForced()
    {
        if (!_forced) return;
        _forced = false;
        Stop();
    }

    /// <summary>A song started ahead of its power (with the card's cut-in), kept until the power asks for it.</summary>
    private static string? _early;

    public static void PlayEarly(string song)
    {
        if (_forced) return;
        _early = song;
        if (song != _song || !Valid(_player)) Play(song);
    }

    public static void Sync(Creature creature, bool waitingOnPartner)
    {
        if (_forced || creature.HasPower<AnthemPower>()) return;
        var wanted = Wanted(creature);
        if (_early != null)
        {
            if (wanted == null && _early == _song && Valid(_player)) return; // its power isn't there yet
            _early = null;
        }
        if (wanted == null)
        {
            // Tagged out: keeps playing, muffled (the power waits on the partner's side); otherwise it's over
            if (waitingOnPartner && Valid(_player)) SetMuffled(true);
            else Stop();
            return;
        }
        if (wanted == _song && Valid(_player))
        {
            SetMuffled(false);
            return;
        }
        Play(wanted);
    }

    // ── Muffled (singer Tagged out) ──────────────────────────────────────────

    private const string MuffledBus = "GvcSongMuffled";
    private const string NormalBus = "Master"; // BaseLib's music bus
    private const float MuffledDb = -4f;
    private const float MuffledCutoffHz = 700f;

    private static bool _muffled;

    /// <summary>A bus sending to Master through a low-pass filter, made once.</summary>
    private static string EnsureMuffledBus()
    {
        if (AudioServer.GetBusIndex(MuffledBus) >= 0) return MuffledBus;
        AudioServer.AddBus();
        var index = AudioServer.BusCount - 1;
        AudioServer.SetBusName(index, MuffledBus);
        AudioServer.SetBusSend(index, NormalBus);
        AudioServer.AddBusEffect(index, new AudioEffectLowPassFilter { CutoffHz = MuffledCutoffHz });
        return MuffledBus;
    }

    private static void SetMuffled(bool muffled)
    {
        if (!Valid(_player)) return;
        var player = _player!;
        player.StreamPaused = false;
        if (_muffled == muffled) return;
        _muffled = muffled;
        player.Bus = muffled ? EnsureMuffledBus() : NormalBus;
        ModMusic.SetOffset(player, SongPath(_song!), muffled ? MuffledDb : 0f);
    }

    private static string SongPath(string song) => Path.Join(MainFile.ResPath, "audio", song + ".mp3");

    private static bool Valid(AudioStreamPlayer? player) => player != null && GodotObject.IsInstanceValid(player);

    private static void Play(string song)
    {
        var path = SongPath(song);
        if (!ResourceLoader.Exists(path)) return;
        StopPlayer();
        RunMusic.Pause();
        _player = ModMusic.Play(path);
        _song = song;
    }

    /// <summary>Stops the song (not a forced one: song powers removed by deaths during Vanishing World).</summary>
    public static void Stop()
    {
        if (_forced || _player == null) return;
        StopPlayer();
        RunMusic.Resume();
    }

    /// <summary>
    /// The fight is over: the song fades out instead of being cut. Not a forced one (Vanishing World's sequence ends it).
    /// </summary>
    public static void FadeOutAfterCombat()
    {
        _early = null;
        if (_forced || _player == null) return;
        var player = _player;
        _player = null;
        _song = null;
        _muffled = false;
        ModMusic.FadeOut(player);
        // BaseLib pools its players: off the muffled bus once the fade is done
        if (Valid(player) && player.Bus != NormalBus && player.IsInsideTree())
        {
            player.GetTree().CreateTimer(ModMusic.FadeOutSeconds + 0.2f).Timeout += () =>
            {
                if (Valid(player)) player.Bus = NormalBus;
            };
        }
        else if (Valid(player)) player.Bus = NormalBus;
        RunMusic.Resume();
    }

    private static void StopPlayer()
    {
        if (Valid(_player))
        {
            _player!.Bus = NormalBus; // BaseLib pools its players
            ModMusic.StopNow(_player);
        }
        _player = null;
        _song = null;
        _muffled = false;
    }
}
