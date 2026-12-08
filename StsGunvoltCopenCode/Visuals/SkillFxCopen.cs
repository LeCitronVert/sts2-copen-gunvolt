using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Copen's card animations: dashes to the enemy (Bullit Dash, Doomsday Charge), and the pincer attacks with Lola (Twin
/// Shredder, Colossal Maelstrom). The cards hand over their damage as <c>strike</c>, called at the moment of impact
/// (without combat nodes it's just called). Visual only: the creature's visuals are put back where they were.
/// </summary>
public static partial class SkillFx
{
    private static readonly Color CopenTrail = new("ff8ad1");
    private static readonly Color DarknessTrail = new("b35cff");
    private static readonly Color MaelstromSlash = new("e07bff");
    private static readonly Color PhantomGreen = new(0.35f, 1f, 0.45f);
    private static readonly Color AvengerRed = new(1f, 0.1f, 0.12f);

    /// <summary>A creature's visuals taken out of place for an animation, and how to put them back.</summary>
    private sealed class Mover(NCreature node)
    {
        public NCreature Node { get; } = node;
        public NCreatureVisuals Visuals { get; } = node.Visuals;
        public Vector2 Home { get; } = node.Visuals.Position;
        public Vector2 GlobalHome { get; } = node.Visuals.GlobalPosition;
        public AnimatedSprite2D? Body { get; } = node.Visuals.GetCurrentBody() as AnimatedSprite2D;
        private readonly bool _flip = (node.Visuals.GetCurrentBody() as AnimatedSprite2D)?.FlipH ?? false;

        /// <summary>Turns the body towards the enemies (right) or away.</summary>
        public void Face(bool right)
        {
            if (Body != null && GodotObject.IsInstanceValid(Body)) Body.FlipH = right ? _flip : !_flip;
        }

        public Tween? Move(Vector2 globalTo, float seconds, Tween.TransitionType trans = Tween.TransitionType.Quad,
            Tween.EaseType ease = Tween.EaseType.InOut)
        {
            var tween = TweenOn(Visuals);
            tween?.TweenProperty(Visuals, "global_position", globalTo, seconds).SetTrans(trans).SetEase(ease);
            return tween;
        }

        public void Restore()
        {
            if (GodotObject.IsInstanceValid(Visuals))
            {
                Visuals.Position = Home;
                Visuals.Visible = true;
            }
            Face(true);
            if (GodotObject.IsInstanceValid(Node)) SetDuoHudVisible(Node, true);
        }
    }

    private static Mover? StartMoving(Creature creature)
    {
        if (TestMode.IsOn || NodeOf(creature) is not { } node || !GodotObject.IsInstanceValid(node.Visuals)) return null;
        SetDuoHudVisible(node, false);
        return new Mover(node);
    }

    /// <summary>Where the visuals' origin goes so that the body's front stops just short of the enemy.</summary>
    private static Vector2 InFrontOf(Mover mover, Creature target)
    {
        var own = mover.Visuals.Bounds.GetGlobalRect().Abs();
        var enemy = ScreenBounds(target) ?? own;
        return mover.GlobalHome + new Vector2(enemy.Position.X + 10f - own.End.X, 0f);
    }

    // ── Bullit Dash ──────────────────────────────────────────────────────────

    /// <summary>Copen dashes into the enemy (the damage lands on impact), then back to his place.</summary>
    public static async Task BullitDash(Creature owner, Creature target, Func<Task> strike)
    {
        if (StartMoving(owner) is not { } mover)
        {
            await strike();
            return;
        }
        try
        {
            _ = CreatureCmd.TriggerAnim(owner, "Attack", 0f);
            mover.Move(InFrontOf(mover, target), 0.14f, Tween.TransitionType.Quad, Tween.EaseType.In);
            await Cmd.Wait(0.14f);
            await strike();
            mover.Move(mover.GlobalHome, 0.25f);
            await Cmd.Wait(0.25f);
        }
        finally
        {
            mover.Restore();
        }
    }

    // ── Doomsday Charge ──────────────────────────────────────────────────────

    /// <summary>Copen charges into the enemy and bounces back home; an explosion goes off on the enemy (the damage).</summary>
    public static async Task DoomsdayCharge(Creature owner, Creature target, Func<Task> strike)
    {
        if (StartMoving(owner) is not { } mover)
        {
            await strike();
            return;
        }
        try
        {
            _ = CreatureCmd.TriggerAnim(owner, "Attack", 0f);
            mover.Move(InFrontOf(mover, target), 0.16f, Tween.TransitionType.Quad, Tween.EaseType.In);
            await Cmd.Wait(0.16f);

            // Bounces back in an arc while the enemy blows up
            var bounce = TweenOn(mover.Visuals);
            if (bounce != null)
            {
                bounce.SetParallel();
                bounce.TweenProperty(mover.Visuals, "global_position:x", mover.GlobalHome.X, 0.45f)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                bounce.TweenProperty(mover.Visuals, "global_position:y", mover.GlobalHome.Y - 90f, 0.2f)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                bounce.Chain().TweenProperty(mover.Visuals, "global_position:y", mover.GlobalHome.Y, 0.25f)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            }
            await Cmd.Wait(0.08f);
            if (CenterOf(target) is { } center)
            {
                Spawn("explosion_big", center, 16f, loop: false, 2.6f);
                Glow(center, new Color(1f, 0.6f, 0.2f), 520f, 0.5f);
            }
            ScreenFlash(new Color(1f, 0.85f, 0.6f, 0.55f), 0.3f);
            NGame.Instance?.DoHitStop(ShakeStrength.Strong, ShakeDuration.Normal);
            await strike();
            await Cmd.Wait(0.3f);
        }
        finally
        {
            mover.Restore();
        }
    }

    // ── Twin Shredder / Colossal Maelstrom ───────────────────────────────────

    /// <summary>
    /// Copen runs off the left of the screen while Lola (robot form) flies off the top; then they dash through the
    /// enemies from both sides at once, the damage landing as they cross them. They come back to their places.
    /// </summary>
    public static async Task TwinShredder(Creature owner, IReadOnlyList<Creature> enemies, Func<Task> strike)
    {
        var targets = enemies.Where(e => e.IsAlive).ToList();
        if (EnemiesBounds(targets) is not { } area || TestMode.IsOn || NodeOf(owner) == null)
        {
            await strike();
            return;
        }
        // Lola first: once Copen's HUD is hidden, his Lola can't be found
        var lola = LolaFx.Acquire(owner, LolaForm.Bot);
        if (StartMoving(owner) is not { } mover)
        {
            LolaFx.Release(owner, lola);
            await strike();
            return;
        }
        try
        {
            await ExitScreen(mover, lola);

            // The pincer: Copen from the left, Lola from the right, crossing at the enemies
            const float pass = 0.32f;
            var (copenFrom, copenTo, lolaFrom, lolaTo) = PincerLine(mover, lola, area, lolaOnGround: true);
            _ = CreatureCmd.TriggerAnim(owner, "Attack", 0f);
            mover.Face(true);
            mover.Visuals.GlobalPosition = copenFrom;
            mover.Visuals.Visible = true;
            mover.Move(copenTo, pass, Tween.TransitionType.Linear);
            if (lola != null)
            {
                lola.Face(false);
                lola.Holder.GlobalPosition = lolaFrom;
                lola.Glide(lolaTo, pass, Tween.TransitionType.Linear);
            }
            await Cmd.Wait(pass * Crossing(copenFrom.X, copenTo.X, area.GetCenter().X));
            foreach (var target in targets)
            {
                if (CenterOf(target) is not { } at || NCombatRoom.Instance?.CombatVfxContainer is not { } container) continue;
                VfxCmd.PlayVfx(at, "vfx/vfx_attack_slash", container);
            }
            NGame.Instance?.DoHitStop(ShakeStrength.Medium, ShakeDuration.Short);
            await strike();
            await Cmd.Wait(0.15f);

            await ComeBack(mover);
        }
        finally
        {
            mover.Restore();
            LolaFx.Release(owner, lola);
        }
    }

    private const int MaelstromPasses = 6;

    /// <summary>
    /// Lola turns into her Darkness Trigger form, then she and Copen leave the screen and tear through the enemies again
    /// and again from both sides, faster, leaving afterimages, the enemies flinching at every pass; the last pass is
    /// the "true" hit that deals the damage.
    /// </summary>
    public static async Task ColossalMaelstrom(Creature owner, IReadOnlyList<Creature> enemies, Func<Task> strike)
    {
        var targets = enemies.Where(e => e.IsAlive).ToList();
        if (EnemiesBounds(targets) is not { } area || TestMode.IsOn || NodeOf(owner) == null)
        {
            await strike();
            return;
        }
        // Lola first: once Copen's HUD is hidden, his Lola can't be found
        var lola = LolaFx.Acquire(owner, LolaForm.Normal);
        if (StartMoving(owner) is not { } mover)
        {
            LolaFx.Release(owner, lola);
            await strike();
            return;
        }
        Tween? trail = null;
        try
        {
            // Darkness Trigger
            if (lola != null)
            {
                await Cmd.Wait(0.15f);
                lola.SetForm(LolaForm.Darkness, flash: true);
                await Cmd.Wait(0.45f);
            }
            CopenDash(mover.Body, owner);
            await ExitScreen(mover, lola);

            var sources = new List<(AnimatedSprite2D, Color)>();
            if (mover.Body != null) sources.Add((mover.Body, CopenTrail));
            if (lola != null) sources.Add((lola.Sprite, DarknessTrail));
            trail = TrailAfterimages(sources, 0.025f);

            var (copenFrom, copenTo, lolaFrom, lolaTo) = PincerLine(mover, lola, area, lolaOnGround: false);
            mover.Visuals.Visible = true;
            for (var i = 0; i < MaelstromPasses; i++)
            {
                // Every other pass the other way round
                var forward = i % 2 == 0;
                var pass = Math.Max(0.09f, 0.16f - i * 0.015f);
                CopenDash(mover.Body, owner);
                mover.Face(forward);
                mover.Visuals.GlobalPosition = forward ? copenFrom : copenTo;
                mover.Move(forward ? copenTo : copenFrom, pass, Tween.TransitionType.Linear);
                if (lola != null)
                {
                    lola.Face(!forward);
                    lola.Holder.GlobalPosition = forward ? lolaFrom : lolaTo;
                    lola.Glide(forward ? lolaTo : lolaFrom, pass, Tween.TransitionType.Linear);
                }
                await Cmd.Wait(pass * 0.5f);
                foreach (var target in targets.Where(t => t.IsAlive))
                {
                    if (CenterOf(target) is not { } at || NCombatRoom.Instance?.CombatVfxContainer is not { } container) continue;
                    VfxCmd.PlayVfx(at + new Vector2(VisualRng.Next(-50, 50), VisualRng.Next(-60, 60)), "vfx/vfx_attack_slash", container);
                    _ = CreatureCmd.TriggerAnim(target, "Hit", 0f);
                }
                await Cmd.Wait(pass * 0.5f + 0.03f);
            }

            // The true hit: both meet on the enemies
            var center = area.GetCenter();
            var copenStop = mover.GlobalHome + new Vector2(area.Position.X - 20f - mover.Visuals.Bounds.GetGlobalRect().Abs().End.X, 0f);
            mover.Face(true);
            mover.Visuals.GlobalPosition = copenFrom;
            mover.Move(copenStop, 0.14f, Tween.TransitionType.Quad, Tween.EaseType.Out);
            if (lola != null)
            {
                lola.Face(false);
                lola.Holder.GlobalPosition = lolaTo;
                lola.Glide(new Vector2(area.End.X + lola.HalfWidth, center.Y), 0.14f, Tween.TransitionType.Quad,
                    Tween.EaseType.Out);
            }
            await Cmd.Wait(0.14f);
            CopenDashEnd(mover.Body);
            _ = CreatureCmd.TriggerAnim(owner, "Attack", 0f);
            trail?.Kill();
            trail = null;
            if (Container is { } fx)
            {
                if (NBigSlashVfx.Create(center, facingRight: true, MaelstromSlash) is { } slash) fx.AddChild(slash);
                if (NBigSlashImpactVfx.Create(center, 0f, MaelstromSlash) is { } impact) fx.AddChild(impact);
            }
            NCombatRoom.Instance?.RadialBlur(VfxPosition.Right);
            NGame.Instance?.DoHitStop(ShakeStrength.Strong, ShakeDuration.Normal);
            await strike();
            await Cmd.Wait(0.25f);

            mover.Move(mover.GlobalHome, 0.35f);
            await Cmd.Wait(0.35f);
        }
        finally
        {
            CopenDashEnd(mover.Body);
            trail?.Kill();
            mover.Restore();
            LolaFx.Release(owner, lola);
        }
    }

    /// <summary>
    /// Copen's dash: his "dash" animation (looping while he moves; copen_frames.tres), otherwise his attack.
    /// </summary>
    internal static void CopenDash(AnimatedSprite2D? body, Creature? owner)
    {
        if (body != null && GodotObject.IsInstanceValid(body) && body.SpriteFrames?.HasAnimation("dash") == true)
        {
            body.Play("dash");
            return;
        }
        if (owner != null) _ = CreatureCmd.TriggerAnim(owner, "Attack", 0f);
        else if (body != null && GodotObject.IsInstanceValid(body) && body.SpriteFrames?.HasAnimation("attack") == true) body.Play("attack");
    }

    /// <summary>Back to idle after <see cref="CopenDash"/>.</summary>
    internal static void CopenDashEnd(AnimatedSprite2D? body)
    {
        if (body != null && GodotObject.IsInstanceValid(body) && body.Animation == "dash" && body.SpriteFrames.HasAnimation("idle")) body.Play("idle");
    }

    /// <summary>Copen runs off the left of the screen, Lola flies off the top.</summary>
    private static async Task ExitScreen(Mover mover, LolaActor? lola)
    {
        mover.Face(false);
        var own = mover.Visuals.Bounds.GetGlobalRect().Abs();
        mover.Move(mover.GlobalHome + new Vector2(-own.End.X - 60f, 0f), 0.25f, Tween.TransitionType.Quad, Tween.EaseType.In);
        lola?.Glide(new Vector2(lola.Position.X, -lola.HalfHeight * 2f - 60f), 0.3f, Tween.TransitionType.Quad,
            Tween.EaseType.In);
        await Cmd.Wait(0.3f);
        mover.Visuals.Visible = false;
    }

    /// <summary>Copen comes back on screen from the left to his place.</summary>
    private static async Task ComeBack(Mover mover)
    {
        var own = mover.Visuals.Bounds.GetGlobalRect().Abs();
        mover.Face(true);
        mover.Visuals.GlobalPosition = mover.GlobalHome + new Vector2(-own.End.X - 60f, 0f);
        mover.Visuals.Visible = true;
        mover.Move(mover.GlobalHome, 0.3f, Tween.TransitionType.Quad, Tween.EaseType.Out);
        await Cmd.Wait(0.3f);
    }

    /// <summary>Start and end of Copen's and Lola's dashes through <paramref name="area"/>: off screen on both sides.</summary>
    private static (Vector2 CopenFrom, Vector2 CopenTo, Vector2 LolaFrom, Vector2 LolaTo) PincerLine(Mover mover,
        LolaActor? lola, Rect2 area, bool lolaOnGround)
    {
        var own = mover.Visuals.Bounds.GetGlobalRect().Abs();
        var copenFrom = mover.GlobalHome + new Vector2(-own.End.X - 60f, 0f);
        var copenTo = mover.GlobalHome + new Vector2(ScreenWidth + 60f - own.Position.X, 0f);
        var lolaY = lola == null ? area.GetCenter().Y : lolaOnGround ? area.End.Y - lola.HalfHeight : area.GetCenter().Y;
        var lolaFrom = new Vector2(ScreenWidth + (lola?.HalfWidth ?? 0f) + 60f, lolaY);
        var lolaTo = new Vector2(-(lola?.HalfWidth ?? 0f) - 60f, lolaY);
        return (copenFrom, copenTo, lolaFrom, lolaTo);
    }

    /// <summary>When (0..1) a linear move from <paramref name="from"/> to <paramref name="to"/> crosses <paramref name="at"/>.</summary>
    private static float Crossing(float from, float to, float at) =>
        Math.Clamp((at - from) / Math.Max(1f, to - from), 0f, 1f);

    // ── Avenger Form ─────────────────────────────────────────────────────────

    /// <summary>Copen's eyes shine with a red light.</summary>
    public static void AvengerEyes(Creature owner)
    {
        try
        {
            if (ScreenBounds(owner) is not { } bounds || Container is not { } container) return;
            // Position guessed from his idle frame (to tune in game): his face, near the top of the body, facing right
            var eye = new Vector2(bounds.Position.X + bounds.Size.X * 0.62f, bounds.Position.Y + bounds.Size.Y * 0.17f);
            foreach (var offset in new[] { -7f, 7f })
            {
                var at = eye + new Vector2(offset, 0f);
                var glint = new Node2D { ZIndex = 14, Material = Additive };
                glint.AddChild(new Sprite2D { Texture = Radial(AvengerRed), Scale = Vector2.One * 46f / RadialSize, UseParentMaterial = true });
                foreach (var angle in new[] { 0f, Mathf.Pi / 2f })
                {
                    glint.AddChild(new Line2D
                    {
                        Points = [new Vector2(-22f, 0f), new Vector2(22f, 0f)],
                        Width = 2.5f,
                        DefaultColor = new Color(1f, 0.35f, 0.3f),
                        Rotation = angle,
                        UseParentMaterial = true,
                    });
                }
                container.AddChild(glint);
                glint.GlobalPosition = at;
                glint.Scale = Vector2.One * 0.1f;
                var tween = glint.CreateTween();
                tween.TweenProperty(glint, "scale", Vector2.One * 1.2f, 0.15f).SetTrans(Tween.TransitionType.Back)
                    .SetEase(Tween.EaseType.Out);
                tween.TweenProperty(glint, "scale", Vector2.One * 0.8f, 0.4f);
                tween.TweenProperty(glint, "modulate:a", 0f, 0.35f);
                tween.TweenCallback(Callable.From(glint.QueueFree));
            }
            TintFlash(owner, new Color(1.35f, 0.8f, 0.8f), 0.1f, 0.6f);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Avenger Form visuals failed: {e}");
        }
    }

    // ── Hits ─────────────────────────────────────────────────────────────────

    /// <summary>Phantom Scythe's hit: the giant slash, in green.</summary>
    public static Node2D? PhantomScytheHit(Creature target)
    {
        if (CenterOf(target) is not { } at) return null;
        if (Container is { } container && NBigSlashImpactVfx.Create(at, 0f, PhantomGreen) is { } impact) container.AddChild(impact);
        return NBigSlashVfx.Create(at, facingRight: true, PhantomGreen);
    }

    /// <summary>Photon Detonator's explosion on a hit enemy.</summary>
    public static void PhotonExplosion(Creature target)
    {
        if (CenterOf(target) is not { } at) return;
        Spawn("explosion_small", at + new Vector2(VisualRng.Next(-30, 30), VisualRng.Next(-40, 20)), 22f, loop: false, 1.8f);
    }
}
