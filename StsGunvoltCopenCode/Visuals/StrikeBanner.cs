using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The superbosses' battle start (sheet: "mimicking Gunvolt 2's", references/boss_start_1/2.png), in place of the base
/// game's "Battle Start" banner (<see cref="StrikeBannerPatch"/>): the screen tints blue as a pair of arcs closes in,
/// a bright band slides in behind a white disc with a dashed ring, then "STRIKE". Then the usual turn 1 banner.
/// </summary>
public static class StrikeBanner
{
    private static readonly Color Tint = new(0.25f, 0.5f, 0.95f, 0.45f);
    private static readonly Color Band = new(0.5f, 0.75f, 1f, 0.85f);
    private static readonly Color BandEdge = new(0.12f, 0.22f, 0.55f, 0.95f);
    private static readonly Color Disc = new(0.92f, 0.94f, 1f, 0.85f);
    private static readonly Color Outline = new(0.42f, 0.32f, 0.78f);

    public static async Task Play(NCombatStartBanner banner)
    {
        foreach (var child in banner.GetChildren())
        {
            if (child is CanvasItem item) item.Visible = false;
        }
        if (Engine.GetMainLoop() is not SceneTree tree)
        {
            Finish(banner);
            return;
        }

        var screen = tree.Root.GetVisibleRect().Size;
        var center = screen / 2f;
        var h = screen.Y;
        var layer = new CanvasLayer { Layer = 70 };
        tree.Root.AddChild(layer);
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = screen };
        layer.AddChild(root);
        ModSfx.Play(ModSfx.Electricity);

        // 1. Blue tint, sliding in, and two arcs closing around the middle
        var tint = GvcUi.Rect(Tint, new Vector2(-60f, 0f), screen + new Vector2(120f, 0f));
        tint.Modulate = Colors.Transparent;
        root.AddChild(tint);
        var arcs = new Node2D { Position = center, Scale = Vector2.One * 1.6f, Modulate = Colors.Transparent };
        for (var i = 0; i < 2; i++)
        {
            arcs.AddChild(new Line2D
            {
                Points = Arc(h * 0.17f, i * Mathf.Pi + 0.5f, i * Mathf.Pi + Mathf.Pi - 0.5f, 24),
                Width = 4f,
                DefaultColor = Colors.White,
            });
        }
        root.AddChild(arcs);
        var tween = root.CreateTween().SetParallel();
        tween.TweenProperty(tint, "modulate:a", 1f, 0.3f);
        tween.TweenProperty(tint, "position:x", -30f, 0.6f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(arcs, "modulate:a", 1f, 0.3f);
        tween.TweenProperty(arcs, "scale", Vector2.One, 0.6f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(arcs, "rotation", Mathf.Pi * 0.5f, 0.6f);
        await root.ToSignal(tween, Tween.SignalName.Finished);

        // 2. The band, the disc and its dashed ring
        var bandHeight = h * 0.3f;
        var band = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(-80f, center.Y - bandHeight / 2f), Modulate = Colors.Transparent };
        band.AddChild(GvcUi.Rect(BandEdge, new Vector2(0f, -6f), new Vector2(screen.X + 160f, bandHeight + 12f)));
        band.AddChild(GvcUi.Rect(Band, Vector2.Zero, new Vector2(screen.X + 160f, bandHeight)));
        band.AddChild(GvcUi.Rect(new Color(1f, 1f, 1f, 0.5f), new Vector2(0f, bandHeight * 0.18f), new Vector2(screen.X + 160f, 3f)));
        band.AddChild(GvcUi.Rect(new Color(1f, 1f, 1f, 0.5f), new Vector2(0f, bandHeight * 0.82f), new Vector2(screen.X + 160f, 3f)));
        root.AddChild(band);
        root.MoveChild(band, 1);

        var disc = new Node2D { Position = center, Scale = Vector2.One * 0.5f, Modulate = Colors.Transparent };
        disc.AddChild(new Polygon2D { Polygon = Arc(h * 0.3f, 0f, Mathf.Tau, 64), Color = Disc });
        const int dashes = 16;
        for (var i = 0; i < dashes; i++)
        {
            var a = i * Mathf.Tau / dashes;
            disc.AddChild(new Line2D
            {
                Points = Arc(h * 0.34f, a, a + Mathf.Tau / dashes * 0.6f, 6),
                Width = 9f,
                DefaultColor = Colors.White,
            });
        }
        root.AddChild(disc);

        var label = GvcUi.MakeLabel((int)(h * 0.17f), Colors.White, GvcUi.BoldFont(), outline: 14, outlineColor: Outline);
        label.Text = "STRIKE";
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Size = new Vector2(screen.X, h * 0.3f);
        label.Position = new Vector2(0f, center.Y - h * 0.15f);
        label.PivotOffset = label.Size / 2f;
        label.Scale = Vector2.One * 1.8f;
        label.Modulate = Colors.Transparent;
        root.AddChild(label);

        tween = root.CreateTween().SetParallel();
        tween.TweenProperty(arcs, "modulate:a", 0f, 0.2f);
        tween.TweenProperty(band, "modulate:a", 1f, 0.25f);
        tween.TweenProperty(band, "position:x", -20f, 1.4f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(disc, "modulate:a", 1f, 0.25f);
        tween.TweenProperty(disc, "scale", Vector2.One, 0.35f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(disc, "rotation", 0.6f, 1.4f);
        tween.TweenProperty(label, "modulate:a", 1f, 0.2f).SetDelay(0.15f);
        tween.TweenProperty(label, "scale", Vector2.One, 0.3f).SetDelay(0.15f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        await root.ToSignal(tween, Tween.SignalName.Finished);

        // 3. Out
        tween = root.CreateTween();
        tween.TweenInterval(0.7f);
        tween.TweenProperty(root, "modulate:a", 0f, 0.4f);
        await root.ToSignal(tween, Tween.SignalName.Finished);
        layer.QueueFree();
        Finish(banner);
    }

    /// <summary>Like the base banner's end: the turn 1 banner, then it goes.</summary>
    private static void Finish(NCombatStartBanner banner)
    {
        if (!GodotObject.IsInstanceValid(banner)) return;
        if (NPlayerTurnBanner.Create(1) is { } turn) banner.GetParent()?.AddChild(turn);
        banner.QueueFree();
    }

    private static Vector2[] Arc(float radius, float from, float to, int points)
    {
        var result = new Vector2[points + 1];
        for (var i = 0; i <= points; i++) result[i] = Vector2.FromAngle(Mathf.Lerp(from, to, (float)i / points)) * radius;
        return result;
    }
}
