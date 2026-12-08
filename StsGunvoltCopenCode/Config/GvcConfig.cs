using BaseLib.Config;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Config;

/// <summary>When skill cut-ins play.</summary>
public enum CutinMode
{
    /// <summary>Every time (each card's cut-in, per card name, still once per combat unless it's a lethal Attack).</summary>
    Always,
    /// <summary>
    /// Only in Elite and Boss fights, only your own cards' cut-ins, and each card's cut-in (per card name) once per
    /// combat; a lethal Attack's always plays, other players' included.
    /// </summary>
    Cinematic,
    /// <summary>The first time each cut-in plays in a run.</summary>
    OncePerRun,
    Never,
}

/// <summary>
/// Mod settings (Mod Configuration menu, and the CONFIG popup on the character select screen). Local to each player:
/// they only change visuals. Each one's description is its ".hover.desc" text in settings_ui.json.
/// </summary>
[ConfigHoverTipsByDefault]
public class GvcConfig : SimpleModConfig
{
    [ConfigSection("CutinSection")]
    public static CutinMode CutinMode { get; set; } = CutinMode.Cinematic;

    [ConfigSection("DialogueSection")]
    public static bool FastModeDialogues { get; set; } = false;
}
