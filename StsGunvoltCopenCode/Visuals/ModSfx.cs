using BaseLib.Audio;
using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The mod's sound effects (audio/sfx). The paths also work as an attack's hit SFX (<c>WithHitFx(vfx, ModSfx.X)</c>):
/// BaseLib plays res:// paths through its own players. Local audio only; a missing file plays nothing.
/// </summary>
public static class ModSfx
{
    private static string Sfx(string name) => Path.Join(MainFile.ResPath, "audio", "sfx", name + ".wav");

    public static readonly string KudosGain = Sfx("kudos_gain");
    /// <summary>Long (11 s): played for a set time with <see cref="PlayFor"/>.</summary>
    public static readonly string KudosTickDown = Sfx("kudos_tick_down");
    public static readonly string VoltaicBuster = Sfx("voltaic_buster");
    public static readonly string CopenSlice = Sfx("copen_slice");
    public static readonly string GvShoot = Sfx("gv_shoot");
    public static readonly string Electricity = Sfx("electricity");
    public static readonly string GalvanicPatch = Sfx("galvanic_patch");
    public static readonly string SwordSheath = Sfx("sword_sheath");

    public static AudioStreamPlayer? Play(string path)
    {
        if (GameSounds.Muted || !ResourceLoader.Exists(path)) return null;
        return ModAudio.PlaySoundInRun(path);
    }

    /// <summary>Plays <paramref name="path"/> and cuts it off after <paramref name="seconds"/>.</summary>
    public static void PlayFor(string path, float seconds)
    {
        if (Play(path) is not { } player) return;
        player.GetTree()?.CreateTimer(seconds).Connect(SceneTreeTimer.SignalName.Timeout, Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(player) || !player.Playing) return;
            player.Stop();
            player.GetParent()?.RemoveChild(player);
        }));
    }
}
