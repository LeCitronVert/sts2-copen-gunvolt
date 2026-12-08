using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Gunvolt's skill animations, from the sprite sheets in images/fx/ (horizontal strips of same-size cells, made by
/// tools/import_batch2.py). Visual only: the cards await these (scaled waits) and then deal their damage.
/// </summary>
public static partial class SkillFx
{
    private sealed record Strip(int Width, int Height, int Frames);

    private static readonly Dictionary<string, Strip> Strips = new()
    {
        ["astrasphere_orb"] = new(187, 187, 4),
        ["astrasphere_hit"] = new(51, 51, 10),
        ["luxcalibur_burst"] = new(202, 118, 4),
        ["luxcalibur_blade"] = new(144, 88, 8),
        ["voltaic_chain"] = new(385, 29, 3),
        ["voltaic_chain_lit"] = new(383, 45, 2),
        ["voltaic_bolt"] = new(471, 87, 4),
        ["grand_strizer_burst"] = new(185, 152, 3),
        ["grand_strizer_blade"] = new(190, 149, 10),
        ["crashbolt"] = new(89, 256, 8),
        ["dragonsphere"] = new(126, 85, 10),
        ["electric_burst"] = new(440, 440, 5),
        ["explosion_small"] = new(115, 79, 9),
        ["explosion_big"] = new(162, 159, 6),
    };

    private static Node? Container => NCombatRoom.Instance?.CombatVfxContainer;

    private static NCreature? NodeOf(Creature creature) => NCombatRoom.Instance?.GetCreatureNode(creature);

    private static Vector2? CenterOf(Creature creature) => NodeOf(creature)?.VfxSpawnPosition;

    /// <summary>An animated sprite of one of the strips, added to the combat VFX layer at <paramref name="at"/>.</summary>
    private static AnimatedSprite2D? Spawn(string name, Vector2 at, float fps, bool loop, float scale = 1f)
    {
        try
        {
            if (Container is not { } container || !Strips.TryGetValue(name, out var strip)) return null;
            var path = GvcUi.Image("fx", name + ".png");
            if (!ResourceLoader.Exists(path)) return null;
            var atlas = ResourceLoader.Load<Texture2D>(path);
            var frames = new SpriteFrames();
            frames.AddAnimation("play");
            frames.SetAnimationLoop("play", loop);
            frames.SetAnimationSpeed("play", fps);
            for (var i = 0; i < strip.Frames; i++)
            {
                frames.AddFrame("play", new AtlasTexture { Atlas = atlas, Region = new Rect2(i * strip.Width, 0, strip.Width, strip.Height) });
            }
            var sprite = new AnimatedSprite2D { SpriteFrames = frames, Scale = Vector2.One * scale, ZIndex = 10 };
            container.AddChild(sprite);
            sprite.GlobalPosition = at;
            sprite.Play("play");
            if (!loop) sprite.AnimationFinished += sprite.QueueFree;
            return sprite;
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Skill fx {name} failed: {e}");
            return null;
        }
    }

    private static void FadeOutAndFree(Node2D node, float after, float duration = 0.2f)
    {
        if (!GodotObject.IsInstanceValid(node)) return;
        var tween = node.CreateTween();
        tween.TweenInterval(after);
        tween.TweenProperty(node, "modulate:a", 0f, duration);
        tween.TweenCallback(Callable.From(node.QueueFree));
    }

    private static float ScreenWidth => Container is CanvasItem item ? item.GetViewportRect().Size.X : 1920f;
    private static float ScreenHeight => Container is CanvasItem item ? item.GetViewportRect().Size.Y : 1080f;

    // ── Hits ─────────────────────────────────────────────────────────────────

    /// <summary>A one-shot strip on a creature (hit sparks, Photon Detonator's explosion).</summary>
    public static void PlayOn(Creature target, string name, float fps = 24f, float scale = 1.6f)
    {
        if (CenterOf(target) is { } at) Spawn(name, at, fps, loop: false, scale);
    }

    /// <summary>
    /// The directions (+1 right, -1 left) of the <paramref name="targets"/> (default: all of
    /// <paramref name="owner"/>'s enemies): both when they're on each side (Surrounded), else the one they're on (right
    /// by default).
    /// </summary>
    private static IReadOnlyList<float> EnemySides(Creature owner, Vector2 center, IEnumerable<Creature>? targets = null)
    {
        var xs = (targets ?? owner.CombatState?.HittableEnemies ?? []).Select(CenterOf).OfType<Vector2>().Select(v => v.X).ToList() ?? [];
        var left = xs.Any(x => x < center.X);
        var right = xs.Any(x => x >= center.X);
        return left && right ? [1f, -1f] : left ? [-1f] : [1f];
    }

    // ── Astrasphere: orbs orbit Gunvolt, then go through the enemies (on both sides when Surrounded) ──

    /// <param name="targets">Who the orbs fly at (default: the owner's enemies; superbosses pass the players).</param>
    public static async Task Astrasphere(Creature owner, IEnumerable<Creature>? targets = null)
    {
        if (CenterOf(owner) is { } center)
        {
            const int count = 3;
            const float radius = 120f;
            var screen = ScreenWidth;
            foreach (var side in EnemySides(owner, center, targets))
            {
                for (var i = 0; i < count; i++)
                {
                    if (Spawn("astrasphere_orb", center, 12f, loop: true, 0.45f) is not { } orb) continue;
                    // The second side's orbs fill the gaps between the first's
                    var start = Mathf.Tau * (i + (side < 0f ? 0.5f : 0f)) / count;
                    var tween = orb.CreateTween();
                    // Two thirds of a turn around him, then straight through the enemies and off screen
                    tween.TweenMethod(Callable.From<float>(angle =>
                    {
                        if (GodotObject.IsInstanceValid(orb)) orb.GlobalPosition = center + Vector2.FromAngle(angle) * radius;
                    }), start, start + Mathf.Tau * 0.66f, 0.5f);
                    tween.TweenProperty(orb, "global_position:x", side > 0f ? screen + 200f : -200f, 0.35f)
                        .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                    tween.TweenCallback(Callable.From(orb.QueueFree));
                }
            }
        }
        await Cmd.CustomScaledWait(0.35f, 0.75f);
    }

    // ── Luxcalibur / Grand Strizer: a blade appears in front of Gunvolt and slices through the target ──
    // (behind him when Surrounded and the target is there)

    public static Task Luxcalibur(Creature owner, Creature target) =>
        Blade(owner, [target], "luxcalibur_burst", "luxcalibur_blade", 1.4f);

    public static Task GrandStrizer(Creature owner, Creature target) =>
        Blade(owner, [target], "grand_strizer_burst", "grand_strizer_blade", 1.6f);

    private static async Task Blade(Creature owner, IEnumerable<Creature> targets, string burst, string blade, float scale)
    {
        if (CenterOf(owner) is { } center)
        {
            foreach (var side in EnemySides(owner, center, targets))
            {
                var front = center + new Vector2(160f * side, 0f);
                if (Spawn(burst, front, 16f, loop: false, scale) is { } flash) flash.FlipH = side < 0f;
                if (Spawn(blade, front, 14f, loop: true, scale) is not { } sword) continue;
                sword.FlipH = side < 0f;
                sword.Modulate = new Color(1f, 1f, 1f, 0f);
                var tween = sword.CreateTween();
                tween.TweenProperty(sword, "modulate:a", 1f, 0.15f);
                tween.TweenInterval(0.15f);
                tween.TweenProperty(sword, "global_position:x", side > 0f ? ScreenWidth + 300f : -300f, 0.4f)
                    .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
                tween.TweenCallback(Callable.From(sword.QueueFree));
            }
        }
        await Cmd.CustomScaledWait(0.4f, 0.65f);
    }

    // ── Voltaic Chains: chains spawn over the enemies, then light up ─────────

    public static async Task VoltaicChains(IEnumerable<Creature> enemies)
    {
        var chains = new List<AnimatedSprite2D>();
        var rng = new Random(7);
        foreach (var enemy in enemies)
        {
            if (CenterOf(enemy) is not { } center) continue;
            for (var i = 0; i < 4; i++)
            {
                if (Spawn("voltaic_chain", center, 10f, loop: true, 0.7f) is not { } chain) continue;
                chain.Rotation = Mathf.Pi * i / 4f + (float)rng.NextDouble() * 0.3f;
                chain.Scale = new Vector2(0.05f, 0.7f);
                chain.CreateTween().TweenProperty(chain, "scale:x", 0.7f, 0.18f).SetTrans(Tween.TransitionType.Back)
                    .SetEase(Tween.EaseType.Out);
                chains.Add(chain);
            }
        }
        await Cmd.CustomScaledWait(0.2f, 0.4f);

        // Electricity runs through them
        foreach (var chain in chains.Where(GodotObject.IsInstanceValid))
        {
            if (Spawn("voltaic_chain_lit", chain.GlobalPosition, 12f, loop: true, 0.7f) is { } lit)
            {
                lit.Rotation = chain.Rotation;
                FadeOutAndFree(lit, 0.35f);
            }
            FadeOutAndFree(chain, 0.35f);
        }
        foreach (var enemy in enemies)
        {
            if (CenterOf(enemy) is { } center) Spawn("voltaic_bolt", center, 14f, loop: false, 0.6f);
        }
        await Cmd.CustomScaledWait(0.15f, 0.3f);
    }

    // ── Crashbolt: a column of electricity behind Gunvolt, then on each enemy in turn ──

    /// <param name="behind">Which side "behind" is: -1 left (the duo, facing right), +1 right (superbosses).</param>
    public static async Task CrashboltCharge(Creature owner, float behind = -1f)
    {
        if (CenterOf(owner) is { } center)
        {
            var height = ScreenHeight;
            var at = new Vector2(center.X + 60f * behind, height / 2f);
            if (Spawn("crashbolt", at, 20f, loop: true, 1f) is { } column)
            {
                column.Scale = new Vector2(1.2f, height / 256f);
                column.ZIndex = -1;
                FadeOutAndFree(column, 0.3f);
            }
        }
        await Cmd.CustomScaledWait(0.15f, 0.3f);
    }

    public static void CrashboltStrike(Creature enemy)
    {
        if (CenterOf(enemy) is not { } center) return;
        var height = ScreenHeight;
        if (Spawn("crashbolt", new Vector2(center.X, height / 2f), 24f, loop: true, 1f) is { } column)
        {
            column.Scale = new Vector2(1f, height / 256f);
            FadeOutAndFree(column, 0.2f, 0.15f);
        }
    }

    // ── Dragonsphere: appears on the enemy after Gunvolt's cast animation ────

    public static async Task Dragonsphere(Creature owner, Creature target)
    {
        await CreatureCmd.TriggerAnim(owner, "Cast", 0.25f);
        PlayOn(target, "dragonsphere", 20f, 1.8f);
        await Cmd.CustomScaledWait(0.1f, 0.25f);
    }

    // ── Shadowstriker: muted blue doubles at the character's sides, behind him ──

    private static readonly Dictionary<Creature, List<Node2D>> Doubles = new();

    public static void ShowDoubles(Creature owner)
    {
        try
        {
            HideDoubles(owner);
            if (NodeOf(owner) is not { } node || node.Visuals.GetCurrentBody() is not AnimatedSprite2D body) return;
            var list = new List<Node2D>();
            foreach (var side in new[] { -1f, 1f })
            {
                var ghost = new AnimatedSprite2D
                {
                    SpriteFrames = body.SpriteFrames,
                    Animation = body.Animation,
                    FlipH = body.FlipH,
                    Scale = body.Scale,
                    TextureFilter = body.TextureFilter,
                    Position = body.Position + new Vector2(side * 70f, -10f),
                    Modulate = new Color(0.35f, 0.5f, 1f, 0f),
                };
                body.GetParent().AddChild(ghost);
                body.GetParent().MoveChild(ghost, 0);
                ghost.Play(body.Animation);
                ghost.CreateTween().TweenProperty(ghost, "modulate:a", 0.6f, 0.2f);
                list.Add(ghost);
            }
            Doubles[owner] = list;
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Shadowstriker doubles failed: {e}");
        }
    }

    public static void HideDoubles(Creature owner)
    {
        if (!Doubles.Remove(owner, out var list)) return;
        foreach (var ghost in list) FadeOutAndFree(ghost, 0.25f);
    }
}
