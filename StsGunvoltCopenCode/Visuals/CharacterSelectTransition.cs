using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Nodes;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Character select → run transition (CopenGunvolt.CustomCharacterSelectTransitionPath → gvc_transition.gdshader).
/// The game always fades out in 0.8s, too short for the duo running in place under "DISPATCH", so our fade is stretched
/// to <see cref="Duration"/>. The word is drawn with the game's slanted bold font into a small viewport the shader
/// reads (it adds the stroke and glow itself). Visual only.
/// </summary>
[HarmonyPatch]
public static class CharacterSelectTransition
{
    public const string MaterialPath = $"{MainFile.ResPath}/materials/transitions/gvc_transition_mat.tres";

    /// <summary>Seconds; must cover the shader's timeline (it ends black on its own).</summary>
    private const float Duration = 2.6f;

    private const string TextViewportName = "GvcTransitionText";
    // Must match the shader's text_pad (TextPad / width) and text_baseline (TextBaseline / height)
    private static readonly Vector2I TextSize = new(2400, 300);
    private const float TextPad = 40f;
    private const float TextBaseline = 225f;
    private const int FontSize = 190;

    [HarmonyPatch(typeof(NTransition), nameof(NTransition.FadeOut))]
    [HarmonyPrefix]
    public static void BeforeFadeOut(NTransition __instance, ref float time, string transitionPath)
    {
        RemoveText(__instance);
        if (transitionPath != MaterialPath) return;
        if (PreloadManager.Cache.GetMaterial(MaterialPath) is not ShaderMaterial material) return;

        time = Duration;
        material.SetShaderParameter("duration", Duration);
        if (MakeText(__instance) is { } text) material.SetShaderParameter("text_tex", text.GetTexture());
    }

    [HarmonyPatch(typeof(NTransition), nameof(NTransition.FadeIn))]
    [HarmonyPrefix]
    public static void BeforeFadeIn(NTransition __instance) => RemoveText(__instance);

    private static SubViewport? MakeText(NTransition transition)
    {
        var parent = transition.GetParent();
        if (parent == null) return null;

        var viewport = new SubViewport
        {
            Name = TextViewportName,
            Size = TextSize,
            TransparentBg = true,
            Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        // Thin, very widely spaced capitals, like the series' "DISPATCH" screen
        Font? font = GvcUi.RegularFont() is { } regular
            ? new FontVariation { BaseFont = regular, SpacingGlyph = 115 }
            : null;
        var label = GvcUi.MakeLabel(FontSize, Colors.White, font, 0);
        label.Text = "DISPATCH";
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Top;
        // Glyphs stand on the TextBaseline row: a top-aligned label's baseline is its ascent below its top
        float ascent = (font ?? label.GetThemeDefaultFont()).GetAscent(FontSize);
        label.Position = new Vector2(TextPad, TextBaseline - ascent);
        label.Size = new Vector2(TextSize.X - TextPad, TextSize.Y);
        viewport.AddChild(label);
        parent.AddChild(viewport);
        return viewport;
    }

    private static void RemoveText(NTransition transition)
    {
        if (transition.GetParent()?.GetNodeOrNull<SubViewport>(TextViewportName) is not { } viewport) return;
        if (PreloadManager.Cache.GetMaterial(MaterialPath) is ShaderMaterial material)
            material.SetShaderParameter("text_tex", new Variant());
        viewport.Name = TextViewportName + "_old";
        viewport.QueueFree();
    }
}
