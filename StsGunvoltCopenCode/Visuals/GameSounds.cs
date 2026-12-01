using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Mutes the game's own sounds (one-shots, loops and its music, e.g. death cries and the game-over sting) while
/// Vanishing World kills everyone. The mod's songs play through their own players and aren't affected.
/// Turns itself back on after <see cref="MaxMute"/> in case nothing unmutes it.
/// </summary>
public static class GameSounds
{
    private static readonly TimeSpan MaxMute = TimeSpan.FromSeconds(20);
    private static DateTime _mutedUntil = DateTime.MinValue;

    public static bool Muted
    {
        get => DateTime.UtcNow < _mutedUntil;
        set => _mutedUntil = value ? DateTime.UtcNow + MaxMute : DateTime.MinValue;
    }

    [HarmonyPatch]
    public static class MutePatch
    {
        public static IEnumerable<MethodBase> TargetMethods() =>
            typeof(NAudioManager).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.Name is "PlayOneShot" or "PlayLoop" or "PlayMusic");

        public static bool Prefix() => !Muted;
    }
}
