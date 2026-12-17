using Godot;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>Small helpers shared by the duo's overlays and HUD (fonts, shapes, images). Visual only.</summary>
public static class GvcUi
{
    private const string BoldFontPath = "res://fonts/kreon_bold.ttf";
    private const string RegularFontPath = "res://fonts/kreon_regular.ttf";

    public static string Image(params string[] parts) => Path.Join([MainFile.ResPath, "images", .. parts]);

    public static Texture2D? LoadTexture(string path) =>
        ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;

    /// <summary>The pixel head shown for a duo member (HP displays, character icon).</summary>
    public static Texture2D? Head(DuoMember member) =>
        LoadTexture(Image("ui", member == DuoMember.Gunvolt ? "head_gunvolt.png" : "head_copen.png"));

    /// <summary>The white silhouette behind <see cref="Head"/>, a bit larger than it (<see cref="HeadOutlineMargin"/>).</summary>
    public static Texture2D? HeadOutline(DuoMember member) =>
        LoadTexture(Image("ui", member == DuoMember.Gunvolt ? "head_gunvolt_outline.png" : "head_copen_outline.png"));

    /// <summary>How far the outline goes past the head on each side, relative to the head's size (tools/build_icon_outlines.py).</summary>
    public const float HeadOutlineMargin = 3f / 66f;

    public static Font? BoldFont() => LoadFont(BoldFontPath);
    public static Font? RegularFont() => LoadFont(RegularFontPath);

    /// <summary>The game's bold font, slanted forward (for the skill names).</summary>
    public static Font? SlantedBoldFont()
    {
        if (BoldFont() is not { } bold) return null;
        return new FontVariation
        {
            BaseFont = bold,
            VariationTransform = new Transform2D(new Vector2(1f, 0f), new Vector2(-0.22f, 1f), Vector2.Zero),
            SpacingGlyph = 6,
        };
    }

    private static Font? LoadFont(string path) => ResourceLoader.Exists(path) ? ResourceLoader.Load<Font>(path) : null;

    public static Label MakeLabel(int size, Color color, Font? font = null, int outline = 6, Color? outlineColor = null)
    {
        var label = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        if (font != null) label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", outlineColor ?? Colors.Black);
        label.AddThemeConstantOverride("outline_size", outline);
        return label;
    }

    public static ColorRect Rect(Color color, Vector2 position, Vector2 size) => new()
    {
        Color = color, Position = position, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>
    /// An ellipse whose edge is broken into small zigzag teeth (the dialogue portraits' frame).
    /// <paramref name="seed"/> keeps the shape stable between calls (visual only, no game RNG).
    /// </summary>
    public static Vector2[] JaggedEllipse(Vector2 center, Vector2 radius, int teeth, float toothDepth, int seed)
    {
        var rng = new Random(seed);
        var points = new Vector2[teeth * 2];
        for (var i = 0; i < points.Length; i++)
        {
            var angle = Mathf.Tau * i / points.Length;
            var scale = i % 2 == 0 ? 1f : 1f - toothDepth * (0.5f + (float)rng.NextDouble());
            points[i] = center + new Vector2(Mathf.Cos(angle) * radius.X, Mathf.Sin(angle) * radius.Y) * scale;
        }
        return points;
    }

    /// <summary>
    /// A wide band with torn, brush-like top and bottom edges (the dialogue screen's ink panels).
    /// The band runs from <paramref name="left"/> to <paramref name="right"/> (its middle line) with the given half height.
    /// </summary>
    public static Vector2[] TornBand(Vector2 left, Vector2 right, float halfHeight, float roughness, int seed)
    {
        var rng = new Random(seed);
        const int steps = 26;
        var direction = (right - left).Normalized();
        var normal = new Vector2(-direction.Y, direction.X);
        var top = new List<Vector2>();
        var bottom = new List<Vector2>();
        for (var i = 0; i <= steps; i++)
        {
            var t = i / (float)steps;
            var basePoint = left.Lerp(right, t);
            // Tapers at both ends like a brush stroke
            var taper = Mathf.Clamp(Mathf.Min(t, 1f - t) * 6f, 0.25f, 1f);
            var h = halfHeight * taper;
            top.Add(basePoint - normal * (h + ((float)rng.NextDouble() - 0.5f) * roughness));
            bottom.Add(basePoint + normal * (h + ((float)rng.NextDouble() - 0.5f) * roughness));
        }
        bottom.Reverse();
        return [.. top, .. bottom];
    }

    /// <summary>A canvas shader that draws a faint grid and scanlines (the cut-in banner), or only the grid lines when
    /// <paramref name="baseColor"/> is fully transparent (the cut-in backdrop, over the battle scene).</summary>
    public static ShaderMaterial GridMaterial(Color baseColor, Color lineColor, float cell, Vector2 rectSize)
    {
        var shader = new Shader
        {
            Code = """
                   shader_type canvas_item;
                   uniform vec4 base_color : source_color;
                   uniform vec4 line_color : source_color;
                   uniform float cell = 48.0;
                   uniform vec2 rect_size = vec2(1920.0, 1080.0);
                   void fragment() {
                       vec2 p = UV * rect_size;
                       vec2 g = abs(fract(p / cell) - 0.5);
                       float grid = step(0.47, max(g.x, g.y));
                       // A transparent base (alpha 0) draws only the grid lines: no scanlines, the scene shows through
                       float opaque = step(0.001, base_color.a);
                       float scan = step(0.5, fract(p.y / 6.0)) * 0.35 * opaque;
                       float shade = 1.0 - UV.y * 0.35;
                       vec4 c = base_color * shade;
                       float w = max(grid, scan) * line_color.a;
                       c = mix(c, line_color, mix(1.0, w, opaque));
                       COLOR = vec4(c.rgb, max(base_color.a, w));
                   }
                   """,
        };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("base_color", baseColor);
        material.SetShaderParameter("line_color", lineColor);
        material.SetShaderParameter("cell", cell);
        material.SetShaderParameter("rect_size", rectSize);
        return material;
    }
}
