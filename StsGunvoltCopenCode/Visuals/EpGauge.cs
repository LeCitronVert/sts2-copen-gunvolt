using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Gunvolt's EP gauge: a thick cyan arc curving under the feet, drawn in front of the body. It drains from its right
/// end. While Overheated it flashes red and orange. The EP the enemies' attacks would absorb pulses red at the end of
/// the fill. Small notches mark every turn's worth of EP. Mistic Noct's EP (another character's own) use the same gauge in
/// violet, labelled "NOCT EP".
/// </summary>
public sealed class EpGauge
{
    private static readonly Color Fill = new("3ec8ff");
    private static readonly Color FillHighlight = new("b4f2ff");
    private static readonly Color NoctFill = new("a46bff");
    private static readonly Color NoctHighlight = new("dcc4ff");
    private static readonly Color OverheatRed = new("ff2a2a");
    private static readonly Color OverheatOrange = new("ff9a1a");
    private static readonly Color Outline = new("0c1630");
    private static readonly Color Track = new(0.08f, 0.1f, 0.18f, 0.85f);
    private static readonly Color Forecast = new("ff1a1a");
    private static readonly Color Notch = new(0f, 0f, 0f, 0.55f);

    // The arc runs from the left end, down under the feet, to the right end (y points down: 90° is the bottom)
    private const float StartDeg = 160f;
    private const float EndDeg = 20f;
    private const float Thickness = 12f;
    private const float OutlineWidth = 3f;
    private const int Segments = 48;
    private const float FlashInterval = 0.09f;
    private const float ForecastPeriod = 1.8f;

    public Node2D Root { get; }

    private readonly Node2D _canvas;
    private readonly Label _label;
    private readonly Vector2 _radii;
    private readonly float _notches;

    private float _ratio = 1f;
    private float _forecastRatio;
    private bool _overheated;
    private bool _noct;

    /// <param name="center">The ellipse's center (the arc hangs under it).</param>
    /// <param name="radii">The ellipse's radii, through the middle of the band.</param>
    /// <param name="notches">How many segments the notches split the gauge into (a fraction leaves a shorter last one).</param>
    public EpGauge(Vector2 center, Vector2 radii, float notches)
    {
        _radii = radii;
        _notches = notches;
        Root = new Node2D { Name = "GvcEpGauge", Position = center };

        _canvas = new Node2D();
        _canvas.Draw += Draw;
        Root.AddChild(_canvas);

        // The number, small, above the left end
        var leftEnd = Point(StartDeg, 0f);
        _label = GvcUi.MakeLabel(15, Colors.White, GvcUi.BoldFont(), 5);
        _label.Size = new Vector2(120f, 20f);
        _label.Position = leftEnd + new Vector2(-60f, -Thickness - 22f);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.MouseFilter = Control.MouseFilterEnum.Ignore;
        Root.AddChild(_label);

        // Hover area: the band of the arc under the feet (not the whole body)
        var top = Point(StartDeg, 0f).Y - Thickness;
        HoverArea = new Control
        {
            Name = "GvcEpHover",
            Position = new Vector2(-radii.X - Thickness, top),
            Size = new Vector2(2f * (radii.X + Thickness), radii.Y + Thickness - top),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        Root.AddChild(HoverArea);

        Root.TreeEntered += () => Root.GetTree().ProcessFrame += Animate;
        Root.TreeExiting += () => Root.GetTree().ProcessFrame -= Animate;
    }

    /// <summary>Where the mouse shows the gauge's hover tip.</summary>
    public Control HoverArea { get; }

    /// <summary>
    /// Where a label like the EP number goes above the arc's right end, in the parent's coordinates (its top left, for a
    /// 120 x 20 label).
    /// </summary>
    public Vector2 RightLabelPosition => Root.Position + Point(EndDeg, 0f) + new Vector2(-60f, -Thickness - 22f);

    /// <param name="noct">Mistic Noct's EP rather than Gunvolt's: violet, "NOCT EP" (they never Overheat).</param>
    public void Set(int ep, int maxEp, int forecast, bool overheated, bool noct = false)
    {
        _ratio = Math.Clamp(ep / (float)maxEp, 0f, 1f);
        _forecastRatio = Math.Clamp(Math.Min(forecast, ep) / (float)maxEp, 0f, 1f);
        _noct = noct;
        _overheated = overheated && !noct;
        _label.Text = _overheated ? $"OVERHEAT {ep}" : noct ? $"NOCT EP {ep}" : $"EP {ep}";
        _label.AddThemeColorOverride("font_color", _overheated ? OverheatOrange : Colors.White);
        _canvas.QueueRedraw();
    }

    private void Animate()
    {
        // Only the flashing / pulsing parts need redrawing every frame
        if (_overheated || _forecastRatio > 0f) _canvas.QueueRedraw();
    }

    private static float Now => Time.GetTicksMsec() / 1000f;

    private Vector2 Point(float deg, float offset)
    {
        var rad = Mathf.DegToRad(deg);
        return new Vector2((_radii.X + offset) * Mathf.Cos(rad), (_radii.Y + offset) * Mathf.Sin(rad));
    }

    /// <summary>The band between two angles, <paramref name="width"/> thick, as a polygon.</summary>
    private Vector2[] Band(float fromDeg, float toDeg, float width, float shift = 0f)
    {
        var steps = Math.Max(2, (int)MathF.Ceiling(Segments * MathF.Abs(toDeg - fromDeg) / (StartDeg - EndDeg)));
        var points = new Vector2[(steps + 1) * 2];
        for (var i = 0; i <= steps; i++)
        {
            var deg = Mathf.Lerp(fromDeg, toDeg, i / (float)steps);
            points[i] = Point(deg, shift + width / 2f);
            points[points.Length - 1 - i] = Point(deg, shift - width / 2f);
        }
        return points;
    }

    private float AngleAt(float ratio) => StartDeg - (StartDeg - EndDeg) * ratio;

    private void Draw()
    {
        const float pad = 1.2f; // Degrees of outline past each end
        _canvas.DrawColoredPolygon(Band(StartDeg + pad, EndDeg - pad, Thickness + OutlineWidth * 2f), Outline);
        _canvas.DrawColoredPolygon(Band(StartDeg, EndDeg, Thickness), Track);

        if (_ratio > 0f)
        {
            var end = AngleAt(_ratio);
            var color = _overheated
                ? (int)(Now / FlashInterval) % 2 == 0 ? OverheatRed : OverheatOrange
                : _noct ? NoctFill : Fill;
            var highlight = _overheated ? color.Lightened(0.45f) : _noct ? NoctHighlight : FillHighlight;
            _canvas.DrawColoredPolygon(Band(StartDeg, end, Thickness), color);
            // A lighter streak along the outer edge, like the game's
            _canvas.DrawColoredPolygon(Band(StartDeg, end, Thickness * 0.3f, Thickness * 0.18f), highlight);

            if (_forecastRatio > 0f)
            {
                var pulse = 0.5f - 0.5f * Mathf.Cos(Now * Mathf.Tau / ForecastPeriod);
                _canvas.DrawColoredPolygon(Band(AngleAt(_ratio - _forecastRatio), end, Thickness),
                    Forecast with { A = pulse });
            }
        }

        for (var i = 1; i < _notches; i++)
        {
            var deg = AngleAt(i / (float)_notches);
            _canvas.DrawLine(Point(deg, -Thickness / 2f), Point(deg, Thickness / 2f), Notch, 2f, true);
        }
    }
}
