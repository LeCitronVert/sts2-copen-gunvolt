using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>Small drawn effects shared by the card animations: glows, afterimages, beams. Visual only.</summary>
public static partial class SkillFx
{
    private const int RadialSize = 256;

    private static readonly Dictionary<Color, GradientTexture2D> RadialCache = new();

    /// <summary>A soft round glow of <paramref name="color"/> (alpha falling off to the edge), cached per colour.</summary>
    public static GradientTexture2D Radial(Color color)
    {
        if (RadialCache.TryGetValue(color, out var cached)) return cached;
        var texture = new GradientTexture2D
        {
            Width = RadialSize,
            Height = RadialSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0f),
            Gradient = new Gradient
            {
                Offsets = [0f, 0.35f, 0.7f, 1f],
                Colors = [new Color(color, 0.85f), new Color(color, 0.5f), new Color(color, 0.15f), new Color(color, 0f)],
            },
        };
        RadialCache[color] = texture;
        return texture;
    }

    private static CanvasItemMaterial Additive => new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    /// <summary>A glow that swells to <paramref name="diameter"/> and fades out, at a global position.</summary>
    public static void Glow(Vector2 at, Color color, float diameter, float duration)
    {
        if (Container is not { } container) return;
        var glow = new Sprite2D
        {
            Texture = Radial(color),
            Material = Additive,
            ZIndex = 9,
            Scale = Vector2.One * diameter * 0.5f / RadialSize,
        };
        container.AddChild(glow);
        glow.GlobalPosition = at;
        var tween = glow.CreateTween().SetParallel();
        tween.TweenProperty(glow, "scale", Vector2.One * diameter / RadialSize, duration * 0.4f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(glow, "modulate:a", 0f, duration * 0.6f).SetDelay(duration * 0.4f);
        tween.Chain().TweenCallback(Callable.From(glow.QueueFree));
    }

    /// <summary>
    /// A see-through copy of <paramref name="source"/>'s current frame, left where it is, tinted
    /// <paramref name="tint"/>, fading out.
    /// </summary>
    public static void Afterimage(AnimatedSprite2D source, Color tint, float fade = 0.3f)
    {
        if (Container is not { } container || !GodotObject.IsInstanceValid(source) || source.SpriteFrames == null
            || !source.SpriteFrames.HasAnimation(source.Animation)) return;
        var texture = source.SpriteFrames.GetFrameTexture(source.Animation, source.Frame);
        if (texture == null) return;
        var ghost = new Sprite2D
        {
            Texture = texture,
            Centered = source.Centered,
            Offset = source.Offset,
            FlipH = source.FlipH,
            FlipV = source.FlipV,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Modulate = tint with { A = 0.6f },
            ZIndex = 8,
        };
        container.AddChild(ghost);
        ghost.GlobalTransform = source.GetGlobalTransform();
        var tween = ghost.CreateTween();
        tween.TweenProperty(ghost, "modulate:a", 0f, fade);
        tween.TweenCallback(Callable.From(ghost.QueueFree));
    }

    /// <summary>Drops afterimages of <paramref name="sources"/> every <paramref name="every"/> s; kill the tween to stop.</summary>
    private static Tween? TrailAfterimages(IReadOnlyList<(AnimatedSprite2D Sprite, Color Tint)> sources, float every)
    {
        if (Container is not { } container) return null;
        var tween = container.CreateTween().SetLoops();
        tween.TweenCallback(Callable.From(() =>
        {
            foreach (var (sprite, tint) in sources) Afterimage(sprite, tint);
        }));
        tween.TweenInterval(every);
        return tween;
    }

    /// <summary>
    /// A beam of light between two global points (glow, colour, white core), drawn out from <paramref name="from"/> in
    /// <paramref name="grow"/> s, held, then thinning out. Returns its node.
    /// </summary>
    public static Node2D? Beam(Vector2 from, Vector2 to, Color color, float width, float grow, float hold, float fade = 0.2f)
    {
        if (Container is not { } container) return null;
        var root = new Node2D { ZIndex = 12, Material = Additive };
        container.AddChild(root);
        root.GlobalPosition = from;
        var length = from.DistanceTo(to);
        root.Rotation = (to - from).Angle();
        foreach (var (w, c) in new[] { (width * 2.4f, new Color(color, 0.35f)), (width, color), (width * 0.35f, Colors.White) })
        {
            var line = new Line2D
            {
                Points = [Vector2.Zero, new Vector2(length, 0f)],
                Width = w,
                DefaultColor = c,
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                UseParentMaterial = true,
            };
            root.AddChild(line);
        }
        root.Scale = new Vector2(0f, 1f);
        var tween = root.CreateTween();
        tween.TweenProperty(root, "scale:x", 1f, grow);
        tween.TweenInterval(hold);
        tween.TweenProperty(root, "scale:y", 0f, fade).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(root.QueueFree));
        return root;
    }

    /// <summary>A small bright pellet flying from <paramref name="from"/> to <paramref name="to"/> in <paramref name="time"/> s.</summary>
    private static void Pellet(Vector2 from, Vector2 to, Color color, float time)
    {
        if (Container is not { } container) return;
        var pellet = new Node2D { ZIndex = 12, Material = Additive };
        pellet.AddChild(new Sprite2D { Texture = Radial(color), Scale = Vector2.One * 34f / RadialSize, UseParentMaterial = true });
        pellet.AddChild(new Sprite2D { Texture = Radial(Colors.White), Scale = Vector2.One * 12f / RadialSize, UseParentMaterial = true });
        container.AddChild(pellet);
        pellet.GlobalPosition = from;
        var tween = pellet.CreateTween();
        tween.TweenProperty(pellet, "global_position", to, time);
        tween.TweenCallback(Callable.From(pellet.QueueFree));
    }

    /// <summary>A pink heart popping out of <paramref name="at"/>, floating up and fading.</summary>
    private static void Heart(Vector2 at)
    {
        if (Container is not { } container) return;
        var heart = new Node2D { ZIndex = 13 };
        heart.AddChild(new Sprite2D { Texture = Radial(new Color("ff6fae")), Scale = Vector2.One * 120f / RadialSize, Material = Additive });
        heart.AddChild(new Polygon2D { Polygon = HeartShape(30f), Color = new Color("ff3d8b") });
        heart.AddChild(new Polygon2D { Polygon = HeartShape(20f), Color = new Color("ffb3d4"), Position = new Vector2(-4f, -5f) });
        container.AddChild(heart);
        heart.GlobalPosition = at;
        heart.Scale = Vector2.One * 0.2f;
        var tween = heart.CreateTween();
        tween.TweenProperty(heart, "scale", Vector2.One * 1.15f, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(heart, "scale", Vector2.One, 0.1f);
        tween.Parallel().TweenProperty(heart, "global_position:y", at.Y - 140f, 0.9f).SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(heart, "modulate:a", 0f, 0.4f).SetDelay(0.5f);
        tween.TweenCallback(Callable.From(heart.QueueFree));
    }

    /// <summary>A heart outline, <paramref name="size"/> px wide, centred on the origin.</summary>
    private static Vector2[] HeartShape(float size)
    {
        const int steps = 40;
        var points = new Vector2[steps];
        for (var i = 0; i < steps; i++)
        {
            var t = Mathf.Tau * i / steps;
            // The classic heart curve, 32 units wide
            var x = 16f * MathF.Pow(MathF.Sin(t), 3);
            var y = -(13f * MathF.Cos(t) - 5f * MathF.Cos(2 * t) - 2f * MathF.Cos(3 * t) - MathF.Cos(4 * t));
            points[i] = new Vector2(x, y) * size / 32f;
        }
        return points;
    }

    // ── Creatures ────────────────────────────────────────────────────────────

    /// <summary>The creature's visuals' bounds on screen.</summary>
    private static Rect2? ScreenBounds(Creature creature) =>
        NodeOf(creature) is { } node ? node.Visuals.Bounds.GetGlobalRect().Abs() : null;

    /// <summary>The bounds of every enemy in <paramref name="enemies"/> still alive, merged.</summary>
    private static Rect2? EnemiesBounds(IEnumerable<Creature> enemies)
    {
        var rects = enemies.Where(e => e.IsAlive).Select(ScreenBounds).OfType<Rect2>().ToList();
        return rects.Count == 0 ? null : rects.Aggregate((a, b) => a.Merge(b));
    }

    /// <summary>The creature's visuals tinted <paramref name="tint"/>, back to normal over <paramref name="duration"/>.</summary>
    private static void TintFlash(Creature creature, Color tint, float rise, float duration)
    {
        if (NodeOf(creature)?.Visuals is not { } visuals || !GodotObject.IsInstanceValid(visuals)) return;
        var tween = visuals.CreateTween();
        tween.TweenProperty(visuals, "modulate", tint, rise);
        tween.TweenProperty(visuals, "modulate", Colors.White, duration).SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.In);
    }
}
