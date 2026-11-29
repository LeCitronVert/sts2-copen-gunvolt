using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Image Pulse visuals (visual only, driven by <see cref="ImagePulsePower"/>'s events):
/// <list type="bullet">
/// <item>The IP's character idles behind its owner (one slot per IP, further back each time). It appears and leaves with
/// the Valkyrs' "instant transmission" from the Shion mod: a beam, and the sprite snapping in or out of a thin line.</item>
/// <item>A restricted IP fades while its character is Tagged out.</item>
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

    public static void Init()
    {
        ImagePulsePower.Summoned += OnSummoned;
        ImagePulsePower.Changed += OnChanged;
        ImagePulsePower.Dismissed += OnDismissed;
        DuoTagIn.Swapped += OnSwapped;
    }

    private static void OnSummoned(ImagePulsePower power)
    {
        try
        {
            foreach (var stale in Shown.Where(e => !GodotObject.IsInstanceValid(e.Value)).Select(e => e.Key).ToList())
            {
                Shown.Remove(stale);
            }
            if (NCombatRoom.Instance?.GetCreatureNode(power.Owner) is not { } node) return;
            var holder = MakeSprite(power);
            if (holder == null) return;
            node.AddChild(holder);

            // Behind the owner, one slot further back per IP already there
            var bounds = node.Visuals.Bounds.GetRect();
            var slot = Shown.Keys.Count(p => p.Owner == power.Owner);
            holder.Position = node.Visuals.Position + new Vector2(
                bounds.Position.X - 50f - slot * 70f,
                bounds.End.Y - power.SpriteStrip.Height * PixelScale * 0.5f);
            holder.ZIndex = -1;
            Shown[power] = holder;
            Teleport(holder, appearing: true);
            Refresh(power);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Image Pulse visuals failed: {e}");
        }
    }

    private static void OnChanged(ImagePulsePower power) => Refresh(power);

    private static void OnDismissed(ImagePulsePower power, Creature _)
    {
        if (!Shown.Remove(power, out var holder) || !GodotObject.IsInstanceValid(holder)) return;
        Teleport(holder, appearing: false);
    }

    private static void OnSwapped(Player player)
    {
        foreach (var power in Shown.Keys.Where(p => p.Owner == player.Creature).ToList()) Refresh(power);
    }

    private static void Refresh(ImagePulsePower power)
    {
        if (!Shown.TryGetValue(power, out var holder) || !GodotObject.IsInstanceValid(holder)) return;
        if (holder.GetNodeOrNull<Node2D>("Sprite") is { } sprite)
        {
            sprite.CreateTween().TweenProperty(sprite, "modulate:a", power.IsActive ? 1f : 0.35f, 0.2f);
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

        var holder = new Node2D { Name = "GvcImagePulse" };
        var sprite = new AnimatedSprite2D
        {
            Name = "Sprite",
            SpriteFrames = frames,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Scale = Vector2.One * PixelScale,
        };
        holder.AddChild(sprite);
        sprite.Play("idle");
        return holder;
    }

    /// <summary>The Valkyrs' instant transmission: a beam, the sprite snapping in (or out) from a thin vertical line.</summary>
    private static void Teleport(Node2D holder, bool appearing)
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
            var color = left switch { >= 3 => Full, 2 => Mid, _ => Low };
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
