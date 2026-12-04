using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Kirin's Rites (visual only: the card hands over its damage as <c>strike</c>, called at the right moment; without
/// combat nodes it's just called).
/// <list type="bullet">
/// <item>92nd Rite - Divine Ruin Arc: Kirin appears in front of her ally and cleaves; a shockwave flies through every
/// enemy and bursts into a big cleave on them, like the Mecha Knight's heavy cleave.</item>
/// <item>88th Rite - Pale Mist Refined: she dashes through every enemy, slicing each as she passes, and stops at the
/// right of the screen. After a beat, slashes rain on all enemies (each flinching) until the last one deals the damage
/// and she vanishes.</item>
/// </list>
/// Her frames are cut from her sheet by tools/import_batch5.py (vertical strips, bottom-aligned).
/// </summary>
public static class KirinRiteFx
{
    private const float PixelScale = 3f;

    private sealed record Anim(string Name, int Width, int Height, int Frames, float Fps, bool Loop);

    private static readonly Anim Slash = new("kirin_slash", 87, 59, 5, 14f, false);
    private static readonly Anim Dash = new("kirin_dash", 67, 50, 10, 20f, true);
    private static readonly Anim Finish = new("kirin_finish", 68, 45, 5, 6f, true);

    private static readonly Color ShockwaveColor = new("ffd86b");
    private static readonly Color CleaveTint = new("ffd21f");
    private static readonly Color MistTint = new("e0e6ff");

    private static readonly Random VisualRng = new();

    private static Control? Container => NCombatRoom.Instance?.CombatVfxContainer;

    private static float ScreenWidth => Container?.GetViewportRect().Size.X ?? 1920f;

    // ── Divine Ruin Arc ──────────────────────────────────────────────────────

    public static async Task DivineRuinArc(Creature owner, IReadOnlyList<Creature> enemies, Color tint, Func<Task> strike)
    {
        var targets = Alive(enemies);
        if (MakeKirin(owner, tint, ahead: 90f) is not { } kirin || targets.Count == 0)
        {
            await strike();
            return;
        }
        var (holder, sprite) = kirin;

        // Sword drawn back...
        Play(sprite, Slash);
        sprite.Pause();
        ImagePulseVisuals.Teleport(holder, appearing: true);
        await Cmd.CustomScaledWait(0.3f, 0.55f);

        // ...then the cleave, launching the shockwave on the downswing
        sprite.Play();
        await Cmd.CustomScaledWait(0.06f, 0.1f);
        var center = SideCenter(targets);
        var travel = Shockwave(holder.GlobalPosition + new Vector2(60f, -Slash.Height * PixelScale * 0.45f), targets);
        await Cmd.CustomScaledWait(travel * 0.6f, travel);

        // It bursts into the Mecha Knight's big cleave over them
        if (Container is { } container)
        {
            Add(container, NBigSlashVfx.Create(center, facingRight: true, CleaveTint));
            Add(container, NBigSlashImpactVfx.Create(center, 0f, CleaveTint));
        }
        NCombatRoom.Instance?.RadialBlur(VfxPosition.Right);
        NGame.Instance?.DoHitStop(ShakeStrength.Strong, ShakeDuration.Normal);
        await strike();

        await Cmd.CustomScaledWait(0.2f, 0.4f);
        Leave(holder);
    }

    /// <summary>
    /// A golden crescent flying right from <paramref name="from"/> through the enemies and off screen, each enemy getting
    /// an impact as it goes through. Returns how long it takes to reach the enemies' far side.
    /// </summary>
    private static float Shockwave(Vector2 from, List<Creature> targets)
    {
        if (Container is not { } container) return 0f;
        const float speed = 2600f;
        var wave = new Node2D { ZIndex = 12, GlobalPosition = from };
        wave.AddChild(new Polygon2D { Polygon = Crescent(70f, 210f), Color = ShockwaveColor with { A = 0.85f } });
        wave.AddChild(new Polygon2D { Polygon = Crescent(38f, 170f), Color = new Color(1f, 1f, 1f, 0.95f) });
        container.AddChild(wave);
        wave.GlobalPosition = from;

        var end = ScreenWidth + 300f;
        var tween = wave.CreateTween();
        tween.TweenProperty(wave, "global_position:x", end, (end - from.X) / speed);
        tween.TweenCallback(Callable.From(wave.QueueFree));

        var farthest = 0f;
        foreach (var target in targets)
        {
            if (NCombatRoom.Instance?.GetCreatureNode(target) is not { } node) continue;
            var at = node.VfxSpawnPosition;
            var delay = Math.Max(0f, (at.X - from.X) / speed);
            farthest = Math.Max(farthest, delay);
            var timer = container.GetTree().CreateTimer(delay);
            timer.Timeout += () =>
            {
                if (Container is { } c) Add(c, NBigSlashImpactVfx.Create(at, 0f, CleaveTint));
            };
        }
        return farthest + 0.05f;
    }

    /// <summary>A crescent bulging to the right: <paramref name="thickness"/> at its middle, <paramref name="height"/> tall.</summary>
    private static Vector2[] Crescent(float thickness, float height)
    {
        const int steps = 16;
        var points = new List<Vector2>();
        for (var i = 0; i <= steps; i++)
        {
            var t = i / (float)steps * 2f - 1f; // -1..1, top to bottom
            points.Add(new Vector2(thickness * (1f - t * t), t * height / 2f));
        }
        for (var i = steps - 1; i > 0; i--)
        {
            var t = i / (float)steps * 2f - 1f;
            points.Add(new Vector2(thickness * 0.35f * (1f - t * t), t * height / 2f));
        }
        return points.ToArray();
    }

    // ── Pale Mist Refined ────────────────────────────────────────────────────

    private const int MistSlashes = 8;

    public static async Task PaleMistRefined(Creature owner, IReadOnlyList<Creature> enemies, Color tint, Func<Task> strike)
    {
        var targets = Alive(enemies);
        if (MakeKirin(owner, tint, ahead: 40f) is not { } kirin || targets.Count == 0)
        {
            await strike();
            return;
        }
        var (holder, sprite) = kirin;

        Play(sprite, Dash);
        ImagePulseVisuals.Teleport(holder, appearing: true);
        await Cmd.CustomScaledWait(0.12f, 0.22f);

        // The dash: through every enemy (each sliced as she passes), to the right of the screen
        const float duration = 0.38f;
        var start = holder.GlobalPosition.X;
        var stop = ScreenWidth - Finish.Width * PixelScale * 0.6f;
        var dash = holder.CreateTween();
        dash.TweenProperty(holder, "global_position:x", stop, duration).SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.Out);
        foreach (var target in targets)
        {
            if (NCombatRoom.Instance?.GetCreatureNode(target) is not { } node) continue;
            var at = node.VfxSpawnPosition;
            // Where the eased tween crosses the enemy: solve 1 - (1 - t)^2 = progress
            var progress = Math.Clamp((at.X - start) / Math.Max(1f, stop - start), 0f, 1f);
            var delay = duration * (1f - MathF.Sqrt(1f - progress));
            holder.GetTree().CreateTimer(delay).Timeout += () => SliceOnce(target, at, big: true);
        }
        await Cmd.CustomScaledWait(duration, duration);

        // She stops in her finishing stance, turned towards the enemies
        sprite.FlipH = true;
        Play(sprite, Finish);
        await Cmd.CustomScaledWait(0.35f, 0.7f);

        // The mist: slashes all over them, each enemy flinching, until the last one strikes
        for (var i = 0; i < MistSlashes - 1; i++)
        {
            foreach (var target in Alive(targets))
            {
                if (NCombatRoom.Instance?.GetCreatureNode(target) is not { } node) continue;
                SliceOnce(target, node.VfxSpawnPosition + Jitter(70f), big: false);
            }
            await Cmd.CustomScaledWait(0.05f, 0.09f);
        }
        NGame.Instance?.DoHitStop(ShakeStrength.Strong, ShakeDuration.Normal);
        Leave(holder);
        await strike();
    }

    /// <summary>One slash on <paramref name="target"/> at <paramref name="at"/>, and it flinches.</summary>
    private static void SliceOnce(Creature target, Vector2 at, bool big)
    {
        if (!target.IsAlive || Container is not { } container) return;
        VfxCmd.PlayVfx(at, big ? "vfx/vfx_giant_horizontal_slash" : "vfx/vfx_attack_slash", container);
        if (big) Add(container, NBigSlashImpactVfx.Create(at, 0f, MistTint));
        _ = CreatureCmd.TriggerAnim(target, "Hit", 0f);
    }

    private static Vector2 Jitter(float radius) =>
        new((float)(VisualRng.NextDouble() * 2 - 1) * radius, (float)(VisualRng.NextDouble() * 2 - 1) * radius);

    // ── Kirin ────────────────────────────────────────────────────────────────

    private static List<Creature> Alive(IEnumerable<Creature> creatures) => creatures.Where(c => c.IsAlive).ToList();

    private static Vector2 SideCenter(List<Creature> targets)
    {
        var points = targets.Select(t => NCombatRoom.Instance?.GetCreatureNode(t)?.VfxSpawnPosition)
            .OfType<Vector2>().ToList();
        return points.Count == 0 ? Vector2.Zero : points.Aggregate(Vector2.Zero, (a, b) => a + b) / points.Count;
    }

    /// <summary>
    /// Kirin, standing <paramref name="ahead"/> px in front of <paramref name="owner"/> (feet on their ground line).
    /// Returns her holder (what moves and teleports) and her sprite (named "Sprite", for the teleport).
    /// </summary>
    private static (Node2D Holder, AnimatedSprite2D Sprite)? MakeKirin(Creature owner, Color tint, float ahead)
    {
        try
        {
            if (Container is not { } container || NCombatRoom.Instance?.GetCreatureNode(owner) is not { } node) return null;
            var frames = new SpriteFrames();
            frames.RemoveAnimation("default");
            foreach (var anim in new[] { Slash, Dash, Finish })
            {
                var path = GvcUi.Image("sprites", anim.Name + ".png");
                if (!ResourceLoader.Exists(path)) return null;
                var atlas = ResourceLoader.Load<Texture2D>(path);
                frames.AddAnimation(anim.Name);
                frames.SetAnimationLoop(anim.Name, anim.Loop);
                frames.SetAnimationSpeed(anim.Name, anim.Fps);
                for (var i = 0; i < anim.Frames; i++)
                {
                    frames.AddFrame(anim.Name,
                        new AtlasTexture { Atlas = atlas, Region = new Rect2(0, i * anim.Height, anim.Width, anim.Height) });
                }
            }

            var holder = new Node2D { Name = "GvcKirinRite", ZIndex = 11, Modulate = tint };
            var sprite = new AnimatedSprite2D
            {
                Name = "Sprite",
                SpriteFrames = frames,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Scale = Vector2.One * PixelScale,
                Animation = Slash.Name,
            };
            holder.AddChild(sprite);
            container.AddChild(holder);

            var bounds = node.Visuals.Bounds.GetGlobalRect().Abs();
            holder.GlobalPosition = new Vector2(bounds.End.X + ahead, bounds.End.Y);
            return (holder, sprite);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Kirin's Rite visuals failed: {e}");
            return null;
        }
    }

    /// <summary>Plays one of her animations, her feet (the cells' bottom) on the holder's origin.</summary>
    private static void Play(AnimatedSprite2D sprite, Anim anim)
    {
        sprite.Offset = new Vector2(0f, -anim.Height / 2f);
        sprite.Play(anim.Name);
    }

    private static void Leave(Node2D holder)
    {
        if (GodotObject.IsInstanceValid(holder)) ImagePulseVisuals.Teleport(holder, appearing: false);
    }

    private static void Add(Node container, Node? vfx)
    {
        if (vfx != null && GodotObject.IsInstanceValid(container)) container.AddChild(vfx);
    }
}
