using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Image Pulse visuals (visual only, driven by <see cref="ImagePulsePower"/>'s events):
/// <list type="bullet">
/// <item>The IP's character only shows up behind its owner while its effect triggers, or briefly when it takes a hit
/// (shaking, tinted in its HP colour). When destroyed it appears, shatters, then leaves. It appears and leaves with the
/// Valkyrs' "instant transmission" from the Shion mod: a beam, and the sprite snapping in or out of a thin line.</item>
/// <item>Three squares under its buff icon for the hits it can still take: blue, then yellow (2 left), then red (1 left).</item>
/// </list>
/// </summary>
public static class ImagePulseVisuals
{
    private const float PixelScale = 3f;

    private static readonly Color Full = new("3aa0ff");
    private static readonly Color Mid = new("ffd84a");
    private static readonly Color Low = new("ff4a4a");
    private static readonly Color Empty = new(0.1f, 0.1f, 0.15f, 0.85f);
    private static readonly Color Beam = new(0.45f, 0.75f, 1f, 0.9f);

    /// <summary>The IP sprites on screen, per power instance.</summary>
    private static readonly Dictionary<ImagePulsePower, Node2D> Shown = new();

    /// <summary>Bumped whenever an IP is shown for something new, so an older pending "hide after the hit" gives up.</summary>
    private static readonly Dictionary<ImagePulsePower, int> ShowToken = new();

    /// <summary>How long an IP stays after taking a hit.</summary>
    private const double HitLinger = 0.7;

    public static void Init()
    {
        ImagePulsePower.Triggering += OnTriggering;
        ImagePulsePower.Triggered += Hide;
        ImagePulsePower.Hit += OnHit;
        ImagePulsePower.Summoned += OnSummoned;
        ImagePulsePower.Shattering += OnShattering;
        ImagePulsePower.Dismissed += (power, _) =>
        {
            ShowToken.Remove(power);
            Hide(power);
        };
    }

    /// <summary>The colour of its squares: blue, yellow at 2 hits left, red at 1 (and when destroyed).</summary>
    private static Color HealthColor(ImagePulsePower power) =>
        power.HealthLeft switch { >= 3 => Full, 2 => Mid, _ => Low };

    private static void OnTriggering(ImagePulsePower power)
    {
        try
        {
            Show(power, out _);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Image Pulse visuals failed: {e}");
        }
    }

    /// <summary>Just summoned: it appears for a moment (IPs without a turn effect would otherwise never show).</summary>
    private static void OnSummoned(ImagePulsePower power)
    {
        try
        {
            if (Show(power, out var token) is not { } holder) return;
            var linger = holder.CreateTween();
            linger.TweenInterval(SummonLinger);
            linger.TweenCallback(Callable.From(() =>
            {
                if (ShowToken.GetValueOrDefault(power) == token) Hide(power);
            }));
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Image Pulse visuals failed: {e}");
        }
    }

    /// <summary>How long an IP stays after being summoned.</summary>
    private const double SummonLinger = 1.1;

    /// <summary>Unblocked hit: it appears (if it wasn't there), shakes in its HP colour, then leaves.</summary>
    private static void OnHit(ImagePulsePower power)
    {
        try
        {
            if (Show(power, out var token) is not { } holder) return;
            if (holder.GetNodeOrNull<Node2D>("Sprite") is { } sprite) Shake(sprite, HealthColor(power), 1f);

            var linger = holder.CreateTween();
            linger.TweenInterval(HitLinger);
            linger.TweenCallback(Callable.From(() =>
            {
                if (ShowToken.GetValueOrDefault(power) == token) Hide(power);
            }));
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Image Pulse hit visuals failed: {e}");
        }
    }

    /// <summary>Destroyed: it appears, shakes, shatters into shards, then teleports out.</summary>
    private static void OnShattering(ImagePulsePower power)
    {
        try
        {
            var wasShown = Shown.ContainsKey(power);
            if (Show(power, out _) is not { } holder) return;
            // It's on its own from here: Dismissed / Triggered won't teleport it out early
            Shown.Remove(power);
            if (holder.GetNodeOrNull<AnimatedSprite2D>("Sprite") is not { } sprite) return;

            var sequence = holder.CreateTween();
            if (!wasShown) sequence.TweenInterval(0.15);
            sequence.TweenCallback(Callable.From(() => Shake(sprite, Low, 1.6f)));
            sequence.TweenInterval(0.22);
            sequence.TweenCallback(Callable.From(() => Shatter(sprite)));
            sequence.TweenInterval(0.4);
            sequence.TweenCallback(Callable.From(() => Teleport(holder, appearing: false)));
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Image Pulse shatter visuals failed: {e}");
        }
    }

    /// <summary>Puts the IP's character on screen (teleporting in) unless it already is. Returns its holder.</summary>
    private static Node2D? Show(ImagePulsePower power, out int token)
    {
        token = ShowToken[power] = ShowToken.GetValueOrDefault(power) + 1;
        foreach (var stale in Shown.Where(e => !GodotObject.IsInstanceValid(e.Value)).Select(e => e.Key).ToList())
        {
            Shown.Remove(stale);
        }
        if (Shown.TryGetValue(power, out var existing)) return existing;
        if (NCombatRoom.Instance?.GetCreatureNode(power.Owner) is not { } node) return null;
        var holder = MakeSprite(power);
        if (holder == null) return null;

        // In the creature's visuals as their first child: drawn behind the duo, but above the room (a negative
        // ZIndex would put it under the combat background)
        var visuals = node.Visuals;
        visuals.AddChild(holder);
        visuals.MoveChild(holder, 0);

        // Behind the owner, one slot further back per IP still on screen
        var bounds = visuals.Bounds.GetRect();
        var slot = Shown.Keys.Count(p => p.Owner == power.Owner);
        holder.Position = new Vector2(
            bounds.Position.X - 50f - slot * 70f,
            bounds.End.Y - power.SpriteStrip.Height * PixelScale * power.SpriteScale * 0.5f);
        Shown[power] = holder;
        Teleport(holder, appearing: true);
        return holder;
    }

    private static void Hide(ImagePulsePower power)
    {
        if (!Shown.Remove(power, out var holder) || !GodotObject.IsInstanceValid(holder)) return;
        Teleport(holder, appearing: false);
    }

    /// <summary>A short side-to-side shake, tinted in <paramref name="color"/> and fading back to normal.</summary>
    private static void Shake(Node2D sprite, Color color, float strength)
    {
        if (!GodotObject.IsInstanceValid(sprite)) return;
        if (sprite.HasMeta("gvc_shake") && sprite.GetMeta("gvc_shake").AsGodotObject() is Tween old && old.IsValid())
            old.Kill();

        sprite.SelfModulate = color.Lightened(0.25f);
        sprite.Position = Vector2.Zero;
        var tween = sprite.CreateTween();
        sprite.SetMeta("gvc_shake", tween);
        foreach (var x in new[] { 5f, -5f, 4f, -4f, 2f, 0f })
        {
            tween.TweenProperty(sprite, "position:x", x * strength, 0.035);
        }
        tween.Parallel().TweenProperty(sprite, "self_modulate", Colors.White, 0.45).SetDelay(0.05);
    }

    /// <summary>The current frame breaks into shards that burst apart (they're the sprite's children, so the
    /// teleport-out squeezes them too).</summary>
    private static void Shatter(AnimatedSprite2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite)) return;
        if (sprite.SpriteFrames.GetFrameTexture("idle", sprite.Frame) is not AtlasTexture frame) return;
        sprite.Stop();
        sprite.SelfModulate = new Color(1f, 1f, 1f, 0f);

        const int cols = 3, rows = 4;
        var region = frame.Region;
        var piece = new Vector2(region.Size.X / cols, region.Size.Y / rows);
        var tint = Low.Lightened(0.3f);
        var random = new RandomNumberGenerator();
        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < cols; col++)
            {
                var center = new Vector2((col + 0.5f) * piece.X - region.Size.X / 2f,
                    (row + 0.5f) * piece.Y - region.Size.Y / 2f);
                if (sprite.FlipH) center.X = -center.X; // Mirrored like the sprite
                var shard = new Sprite2D
                {
                    Texture = new AtlasTexture
                    {
                        Atlas = frame.Atlas,
                        Region = new Rect2(region.Position + new Vector2(col * piece.X, row * piece.Y), piece),
                    },
                    Position = center,
                    FlipH = sprite.FlipH,
                    Modulate = tint,
                };
                sprite.AddChild(shard);

                // Out from the middle, a little down, spinning (local pixels: the sprite is scaled up)
                var away = center.Normalized() * random.RandfRange(5f, 9f) + new Vector2(0f, random.RandfRange(1f, 3f));
                var tween = shard.CreateTween().SetParallel();
                tween.TweenProperty(shard, "position", center + away, 0.35)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                tween.TweenProperty(shard, "rotation", random.RandfRange(-0.8f, 0.8f), 0.35);
                tween.TweenProperty(shard, "modulate", new Color(1f, 0.85f, 0.85f, 0.85f), 0.35);
            }
        }
    }

    private static Node2D? MakeSprite(ImagePulsePower power)
    {
        var path = GvcUi.Image("sprites", power.SpriteName + "_idle.png");
        if (!ResourceLoader.Exists(path)) return null;
        var atlas = ResourceLoader.Load<Texture2D>(path);
        var (width, height, count) = power.SpriteStrip;

        var frames = new SpriteFrames();
        frames.AddAnimation("idle");
        frames.SetAnimationLoop("idle", true);
        frames.SetAnimationSpeed("idle", 6f);
        for (var i = 0; i < count; i++)
        {
            frames.AddFrame("idle", new AtlasTexture { Atlas = atlas, Region = new Rect2(0, i * height, width, height) });
        }

        var holder = new Node2D
        {
            Name = "GvcImagePulse", Modulate = power.SpriteTint, Scale = Vector2.One * power.SpriteScale,
        };
        var sprite = new AnimatedSprite2D
        {
            Name = "Sprite",
            SpriteFrames = frames,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            FlipH = power.SpriteFacesLeft, // Every assist faces the enemies
            Scale = Vector2.One * PixelScale,
        };
        holder.AddChild(sprite);
        sprite.Play("idle");
        return holder;
    }

    /// <summary>The Valkyrs' instant transmission: a beam, the sprite snapping in (or out) from a thin vertical line.</summary>
    internal static void Teleport(Node2D holder, bool appearing)
    {
        if (holder.GetNodeOrNull<Node2D>("Sprite") is not { } sprite) return;
        var full = Vector2.One * PixelScale;
        var line = new Vector2(PixelScale * 0.06f, PixelScale * 2.4f);
        var bright = new Color(4f, 4f, 4f);

        var beamHeight = 600f;
        var beam = new ColorRect
        {
            Color = Beam,
            Size = new Vector2(10f, beamHeight),
            Position = new Vector2(-5f, -beamHeight * 0.5f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        holder.AddChild(beam);
        var beamTween = beam.CreateTween().SetParallel();
        beamTween.TweenProperty(beam, "size:x", 0f, 0.22);
        beamTween.TweenProperty(beam, "position:x", 0f, 0.22);
        beamTween.TweenProperty(beam, "modulate:a", 0f, 0.22);
        beamTween.Chain().TweenCallback(Callable.From(beam.QueueFree));

        var tween = sprite.CreateTween().SetParallel();
        if (appearing)
        {
            sprite.Scale = line;
            sprite.Modulate = bright;
            tween.TweenProperty(sprite, "scale", full, 0.14).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(sprite, "modulate", Colors.White, 0.25);
        }
        else
        {
            tween.TweenProperty(sprite, "scale", line, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(sprite, "modulate", new Color(4f, 4f, 4f, 0f), 0.12);
            tween.Chain().TweenInterval(0.15);
            tween.Chain().TweenCallback(Callable.From(holder.QueueFree));
        }
    }

    // ── Health squares under the buff icon ─────────────────────────────────────

    [HarmonyPatch(typeof(NPower), nameof(NPower._Ready))]
    public static class PowerIconPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NPower __instance)
        {
            // The model may be set right after the node is ready
            Callable.From(() => AttachSquares(__instance)).CallDeferred();
        }
    }

    private static void AttachSquares(NPower node)
    {
        if (!GodotObject.IsInstanceValid(node) || node.GetNodeOrNull("GvcPulseSquares") != null) return;
        if (node.Model is not ImagePulsePower power) return;

        var squares = new Control { Name = "GvcPulseSquares", MouseFilter = Control.MouseFilterEnum.Ignore };
        var rects = new ColorRect[ImagePulsePower.Health];
        for (var i = 0; i < rects.Length; i++)
        {
            rects[i] = GvcUi.Rect(Empty, new Vector2(i * 9f, 0f), new Vector2(7f, 5f));
            rects[i].MouseFilter = Control.MouseFilterEnum.Ignore;
            squares.AddChild(rects[i]);
        }
        node.AddChild(squares);

        void Update()
        {
            if (!GodotObject.IsInstanceValid(squares)) return;
            var left = power.HealthLeft;
            var color = HealthColor(power);
            for (var i = 0; i < rects.Length; i++) rects[i].Color = i < left ? color : Empty;
            var width = rects.Length * 9f - 2f;
            squares.Position = new Vector2((node.Size.X - width) / 2f, node.Size.Y - 4f);
        }

        void OnPowerChanged(ImagePulsePower changed)
        {
            if (changed == power) Update();
        }

        ImagePulsePower.Changed += OnPowerChanged;
        squares.TreeExiting += () => ImagePulsePower.Changed -= OnPowerChanged;
        node.ItemRectChanged += Update;
        Update();
    }
}
