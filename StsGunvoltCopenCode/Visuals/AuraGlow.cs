using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// A soft additive halo behind the body plus a coloured light on the character (ported from Shion's Super Form glow).
/// Child of the creature's visuals, so it follows them. Visual only.
/// </summary>
public sealed class AuraGlow
{
    private const float FadeTime = 0.3f;
    private const int TextureSize = 256;
    private const float LightEnergy = 0.55f;

    private static readonly Color HaloColor = new(1f, 0.82f, 0.2f);
    private static readonly Color LightColor = new(1f, 0.85f, 0.35f);

    private readonly Node2D _root;
    private readonly PointLight2D _light;
    private Tween? _tween;

    private AuraGlow(Node2D root, PointLight2D light)
    {
        _root = root;
        _light = light;
    }

    public static AuraGlow Create(Node visuals, Rect2 bounds, int canvasLayer, Color? haloColor = null, Color? lightColor = null)
    {
        var center = bounds.GetCenter() + new Vector2(0f, bounds.Size.Y * 0.05f);
        var root = new Node2D { Name = "AuraGlow", Visible = false, Modulate = new Color(1f, 1f, 1f, 0f) };

        var halo = new Sprite2D
        {
            Texture = Radial(haloColor ?? HaloColor, [0.55f, 0.3f, 0.1f, 0f]),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Position = center,
            Scale = new Vector2(bounds.Size.X * 1.7f, bounds.Size.Y * 1.35f) / TextureSize,
        };
        root.AddChild(halo);

        var light = new PointLight2D
        {
            Texture = Radial(Colors.White, [1f, 0.6f, 0.2f, 0f]),
            Color = lightColor ?? LightColor,
            Energy = 0f,
            BlendMode = Light2D.BlendModeEnum.Add,
            Position = center,
            TextureScale = Math.Max(bounds.Size.X, bounds.Size.Y) * 2f / TextureSize,
            RangeLayerMin = canvasLayer,
            RangeLayerMax = canvasLayer,
        };
        root.AddChild(light);

        visuals.AddChild(root);
        // Behind the body
        visuals.MoveChild(root, 0);
        return new AuraGlow(root, light);
    }

    /// <summary>Radial falloff: alphas at 0, 35%, 70% and 100% of the radius.</summary>
    private static GradientTexture2D Radial(Color color, float[] alphas) => new()
    {
        Width = TextureSize,
        Height = TextureSize,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(0.5f, 0f),
        Gradient = new Gradient
        {
            Offsets = [0f, 0.35f, 0.7f, 1f],
            Colors = alphas.Select(a => new Color(color, a)).ToArray(),
        },
    };

    public void SetActive(bool on)
    {
        if (!GodotObject.IsInstanceValid(_root)) return;
        _tween?.Kill();
        if (on) _root.Visible = true;
        _tween = _root.CreateTween().SetParallel();
        _tween.TweenProperty(_root, "modulate:a", on ? 1f : 0f, FadeTime);
        _tween.TweenProperty(_light, "energy", on ? LightEnergy : 0f, FadeTime);
        if (!on) _tween.Chain().TweenCallback(Callable.From(() => _root.Visible = false));
    }
}
