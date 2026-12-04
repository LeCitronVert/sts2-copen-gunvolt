using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Lola's card animations (<see cref="LolaFx"/>: the duo's Lola, or a summoned one for other characters). The cards
/// hand over their effect as <c>strike</c>, called at the right moment (without combat nodes it's just called).
/// Visual only.
/// </summary>
public static partial class SkillFx
{
    private static readonly Color LolaElectric = new(0.45f, 0.8f, 1f);
    private static readonly Color PelletColor = new(0.7f, 0.95f, 1f);
    private static readonly Color NeonBlue = new(0.25f, 0.55f, 1f);

    /// <summary>In front of the character, at chest height.</summary>
    private static Vector2 FrontOf(Rect2 bounds, float ahead = 70f) =>
        new(bounds.End.X + ahead, bounds.Position.Y + bounds.Size.Y * 0.35f);

    // ── Stellar Spark ────────────────────────────────────────────────────────

    /// <summary>Lola goes in front of Copen and shoots electricity at every enemy (the damage), then goes back.</summary>
    public static async Task StellarSpark(Creature owner, IReadOnlyList<Creature> enemies, Func<Task> strike)
    {
        var lola = LolaFx.Acquire(owner, LolaForm.Normal);
        if (lola == null || ScreenBounds(owner) is not { } bounds)
        {
            await strike();
            LolaFx.Release(owner, lola);
            return;
        }
        try
        {
            await lola.MoveTo(FrontOf(bounds), 0.28f);
            ModSfx.Play(ModSfx.Electricity);
            foreach (var enemy in enemies.Where(e => e.IsAlive))
            {
                if (CenterOf(enemy) is not { } at) continue;
                Bolt(lola.Position, at);
            }
            Glow(lola.Position, LolaElectric, 160f, 0.35f);
            lola.Recoil(8f, 0.12f);
            await Cmd.Wait(0.08f);
            await strike();
            await Cmd.Wait(0.2f);
        }
        finally
        {
            LolaFx.Release(owner, lola);
        }
    }

    /// <summary>Gunvolt's lightning strip stretched from <paramref name="from"/> to <paramref name="to"/>, flickering out.</summary>
    private static void Bolt(Vector2 from, Vector2 to)
    {
        var middle = (from + to) / 2f;
        if (Spawn("voltaic_bolt", middle, 18f, loop: true, 1f) is not { } bolt) return;
        bolt.Rotation = (to - from).Angle();
        bolt.Scale = new Vector2(from.DistanceTo(to) / 471f, 0.8f);
        FadeOutAndFree(bolt, 0.25f, 0.15f);
    }

    // ── Muse's Kiss ──────────────────────────────────────────────────────────

    /// <summary>Lola flies to the enemy and touches it, and a heart flies out of it (the effect); then she goes back.</summary>
    public static async Task MusesKiss(Creature owner, Creature target, Func<Task> strike)
    {
        var lola = LolaFx.Acquire(owner, LolaForm.Normal);
        if (lola == null || ScreenBounds(target) is not { } enemy)
        {
            await strike();
            LolaFx.Release(owner, lola);
            return;
        }
        try
        {
            var touch = new Vector2(enemy.Position.X + 10f, enemy.Position.Y + enemy.Size.Y * 0.35f);
            await lola.MoveTo(touch - new Vector2(40f, 0f), 0.35f);
            // The touch: a little bump into it
            await lola.MoveTo(touch, 0.08f, Tween.TransitionType.Quad, Tween.EaseType.Out);
            Heart(enemy.GetCenter() - new Vector2(0f, enemy.Size.Y * 0.15f));
            _ = CreatureCmd.TriggerAnim(target, "Hit", 0f);
            await strike();
            await lola.MoveTo(touch - new Vector2(40f, 0f), 0.12f);
        }
        finally
        {
            LolaFx.Release(owner, lola);
        }
    }

    // ── Gatling Blitz ────────────────────────────────────────────────────────

    /// <summary>Lola flies between Copen and the enemy, ready to fire (<see cref="GatlingShot"/> per hit).</summary>
    public static async Task<LolaActor?> GatlingStart(Creature owner, Creature target)
    {
        var lola = LolaFx.Acquire(owner, LolaForm.Normal);
        if (lola == null || ScreenBounds(owner) is not { } own || ScreenBounds(target) is not { } enemy) return lola;
        var between = new Vector2((own.End.X + enemy.Position.X) / 2f, enemy.Position.Y + enemy.Size.Y * 0.4f);
        await lola.MoveTo(between, 0.3f);
        return lola;
    }

    /// <summary>One tiny light pellet at the enemy, with a little recoil; waits until it lands.</summary>
    public static async Task GatlingShot(LolaActor? lola, Creature target)
    {
        if (lola == null || !lola.IsValid || CenterOf(target) is not { } at) return;
        const float flight = 0.07f;
        var jitter = new Vector2(0f, VisualRng.Next(-25, 25));
        Pellet(lola.Position + new Vector2(lola.HalfWidth, 0f), at + jitter, PelletColor, flight);
        lola.Recoil(10f, 0.08f);
        await Cmd.Wait(flight);
    }

    // ── Neon Ray ─────────────────────────────────────────────────────────────

    /// <summary>Lola comes down to the ground in front of Copen and turns around, ready to fire (<see cref="NeonRayShot"/>).</summary>
    public static async Task<LolaActor?> NeonRayStart(Creature owner)
    {
        var lola = LolaFx.Acquire(owner, LolaForm.Normal);
        if (lola == null || ScreenBounds(owner) is not { } own) return lola;
        await lola.MoveTo(new Vector2(own.End.X + 60f, own.End.Y - lola.HalfHeight - 6f), 0.3f);
        lola.Face(false);
        await Cmd.Wait(0.12f);
        return lola;
    }

    /// <summary>A blue laser, fired left off the screen (the hit then comes back from the right: <see cref="NeonRayHit"/>).</summary>
    public static async Task NeonRayShot(LolaActor? lola)
    {
        if (lola == null || !lola.IsValid) return;
        const float grow = 0.1f;
        var from = lola.Position - new Vector2(lola.HalfWidth * 0.6f, 0f);
        Beam(from, new Vector2(-80f, from.Y), NeonBlue, 14f, grow, 0.12f);
        Glow(from, NeonBlue, 120f, 0.3f);
        lola.Recoil(10f, 0.1f);
        await Cmd.Wait(grow + 0.05f);
    }

    /// <summary>The laser wraps around the screen: it comes from the right edge and hits the enemy from behind.</summary>
    public static Node2D? NeonRayHit(Creature target)
    {
        if (CenterOf(target) is not { } at) return null;
        Beam(new Vector2(ScreenWidth + 80f, at.Y), at, NeonBlue, 14f, 0.06f, 0.12f);
        Glow(at, NeonBlue, 220f, 0.35f);
        return null;
    }
}
