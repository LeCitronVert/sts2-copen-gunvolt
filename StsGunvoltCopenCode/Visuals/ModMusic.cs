using BaseLib.Audio;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Saves;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Shared playback of the mod's music (songs, Anthem, Talk, title): every track is brought down to the game's BGM
/// loudness, and can fade out instead of stopping dead.
/// </summary>
public static class ModMusic
{
    /// <summary>Loudness the tracks are brought to (integrated LUFS), about the game's own BGM.</summary>
    private const float TargetLufs = -18f;

    /// <summary>
    /// Measured integrated loudness of each track (ffmpeg ebur128). Re-measure when a file is replaced; a missing
    /// track gets <see cref="DefaultLufs"/>.
    /// </summary>
    private static readonly Dictionary<string, float> MeasuredLufs = new()
    {
        ["beyond_probability"] = -9.3f,
        ["beyond_the_blue"] = -8.7f,
        ["boundless_myth"] = -14.1f,
        ["fateful_reincarnation"] = -13.9f,
        ["igniter"] = -9.3f,
        ["indigo_destiny"] = -7.6f,
        ["memoria_of_he"] = -18.4f,
        ["reincarnation"] = -8.2f,
        ["talk"] = -10.5f,
        ["title"] = -12.4f,
        ["vanishing_world"] = -10.5f,
    };

    private const float DefaultLufs = -10f;

    /// <summary>Seconds a fade-out lasts.</summary>
    public const float FadeOutSeconds = 2.5f;

    /// <summary>The dB a track is played at under the BGM volume (never boosted, so nothing clips).</summary>
    public static float GainDb(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        return Math.Min(0f, TargetLufs - MeasuredLufs.GetValueOrDefault(name, DefaultLufs));
    }

    /// <summary>A looped music track, at the game's BGM loudness.</summary>
    public static AudioStreamPlayer? Play(string path, bool global = false)
    {
        if (!ResourceLoader.Exists(path)) return null;
        var sound = new ModSound(path, ModAudio.SoundType.Music);
        if (sound.GetOrLoadStream() is AudioStreamMP3 mp3) mp3.Loop = true;
        var gain = GainDb(path);
        return global ? ModAudio.PlaySoundGlobal(sound, gain) : ModAudio.PlaySoundInRun(sound, gain);
    }

    /// <summary>
    /// The track's volume: the BGM setting + its loudness gain + <paramref name="extraDb"/>, kept through BaseLib's
    /// volume hook so a settings change keeps it.
    /// </summary>
    public static void SetOffset(AudioStreamPlayer player, string path, float extraDb)
    {
        var offset = GainDb(path) + extraDb;
        ModAudio.VolumeModDb[player] = val => Mathf.LinearToDb(val) + offset;
        player.VolumeDb = Mathf.LinearToDb(SaveManager.Instance.SettingsSave.VolumeBgm) + offset;
    }

    /// <summary>Stops a track right away and takes it out of the tree.</summary>
    public static void StopNow(AudioStreamPlayer? player)
    {
        if (player == null || !GodotObject.IsInstanceValid(player)) return;
        player.Stop();
        player.GetParent()?.RemoveChild(player);
    }

    /// <summary>Fades a track out over <see cref="FadeOutSeconds"/>, then stops it (BaseLib's fade).</summary>
    public static void FadeOut(AudioStreamPlayer? player)
    {
        if (player == null || !GodotObject.IsInstanceValid(player)) return;
        if (!player.Playing || !player.IsInsideTree())
        {
            StopNow(player);
            return;
        }
        player.FadeOut(FadeOutSeconds);
    }
}
