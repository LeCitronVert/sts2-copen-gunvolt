using BaseLib.Config;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Config;

/// <summary>When skill cut-ins play.</summary>
public enum CutinMode
{
    /// <summary>Every time.</summary>
    Always,
    /// <summary>
    /// Only in Elite and Boss fights, and each card's cut-in (per card ID) once per combat, unless it's a lethal Attack.
    /// </summary>
    Cinematic,
    /// <summary>The first time each cut-in plays in a run.</summary>
    OncePerRun,
    Never,
}

/// <summary>Mod settings (Mod Configuration menu). Local to each player: they only change visuals.</summary>
public class GvcConfig : SimpleModConfig
{
    [ConfigSection("CutinSection")]
    public static CutinMode CutinMode { get; set; } = CutinMode.Cinematic;

    [ConfigSection("DialogueSection")]
    public static bool FastModeDialogues { get; set; } = false;
}
