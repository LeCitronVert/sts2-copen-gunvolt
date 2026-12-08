using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The superbosses' music (audio/(nova|asimov)_(dialogue|battle).mp3): the cutscene's dialogue theme, then the battle
/// theme from the end of the cutscene to the end of the fight. While one plays, the game's run music stays off
/// (<see cref="SuperbossMusicPatch"/>); Songs and Anthem pause it and bring it back through <see cref="RunMusic"/>.
/// Local audio only.
/// </summary>
public static class SuperbossMusic
{
    private static AudioStreamPlayer? _player;
    private static string? _track;

    public static bool IsActive => _track != null;

    /// <summary>
    /// The tracks end on a fade-out, so they loop by jumping back one loop length before it: (loop start, loop end) in
    /// seconds, measured from the files (their tail matched one loop earlier).
    /// </summary>
    private static readonly Dictionary<string, (double Start, double End)> LoopPoints = new()
    {
        ["nova_battle"] = (86.342, 167.140),
        ["asimov_battle"] = (69.129, 133.129),
        ["nova_dialogue"] = (37.704, 76.104),
        ["asimov_dialogue"] = (43.626, 91.624),
    };

    /// <summary>How often the loop end is checked.</summary>
    private const double LoopCheckSeconds = 0.02;

    public static void Play(string name)
    {
        var path = Path.Join(MainFile.ResPath, "audio", $"{name}.mp3");
        if (_track == path && _player != null && GodotObject.IsInstanceValid(_player)) return;
        ModMusic.StopNow(_player);
        _player = null;
        _track = null;
        RunMusic.Pause();
        _player = ModMusic.Play(path);
        if (_player == null) return;
        _track = path;
        if (LoopPoints.TryGetValue(name, out var loop)) KeepLooping(_player, loop.Start, loop.End);
    }

    /// <summary>Once playback passes <paramref name="end"/>, it jumps back one loop length (keeping the overshoot).</summary>
    private static void KeepLooping(AudioStreamPlayer player, double start, double end)
    {
        var timer = new Godot.Timer { WaitTime = LoopCheckSeconds, Autostart = true };
        timer.Timeout += () =>
        {
            if (!GodotObject.IsInstanceValid(player) || !player.Playing || player.StreamPaused) return;
            var position = player.GetPlaybackPosition();
            if (position >= end) player.Seek((float)(position - (end - start)));
        };
        player.AddChild(timer);
    }

    /// <summary>Fades the track out (the fight is won), or cuts it (run over, new run).</summary>
    public static void Stop(bool fade = true)
    {
        if (fade) ModMusic.FadeOut(_player);
        else ModMusic.StopNow(_player);
        _player = null;
        _track = null;
    }

    /// <summary>Through <see cref="RunMusic.Pause"/>: a Song or Anthem takes over.</summary>
    internal static void Pause()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player)) _player.StreamPaused = true;
    }

    /// <summary>Through <see cref="RunMusic.Resume"/>: back from a Song or Anthem.</summary>
    internal static void Resume()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player)) _player.StreamPaused = false;
    }
}
