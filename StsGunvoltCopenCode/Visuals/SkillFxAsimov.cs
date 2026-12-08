using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

public static partial class SkillFx
{
    // ── Asimov's Lightning Rush: Flashfield on, he rams into the player ──

    private const float RamTime = 0.16f;
    private const float RamBackTime = 0.28f;

    /// <summary>
    /// Asimov's Flashfield bubble comes on (Gunvolt's Flashfield effect) and he rams into <paramref name="target"/>
    /// inside it, in his dash animation; the damage (<paramref name="strike"/>) lands on impact, then he goes back.
    /// </summary>
    public static async Task AsimovFlashRam(Creature asimov, Creature target, Func<Task> strike)
    {
        if (StartMoving(asimov) is not { } mover)
        {
            await strike();
            return;
        }
        try
        {
            _ = CreatureCmd.TriggerAnim(asimov, "AttackHeavy", 0f);
            Flashfield(asimov);
            var bubble = Container?.GetChildren().OfType<Node2D>()
                .LastOrDefault(n => n.Name.ToString().StartsWith("GvcFlashfield"));
            ModSfx.Play(ModSfx.Electricity);
            await Cmd.Wait(0.12f);

            // Facing left: his front (left edge) stops just past the player's right edge
            var own = mover.Visuals.Bounds.GetGlobalRect().Abs();
            var enemy = ScreenBounds(target) ?? own;
            var to = mover.GlobalHome + new Vector2(enemy.End.X - 10f - own.Position.X, 0f);
            var shift = to - mover.GlobalHome;
            mover.Move(to, RamTime, Tween.TransitionType.Quad, Tween.EaseType.In);
            if (bubble != null && GodotObject.IsInstanceValid(bubble))
            {
                bubble.CreateTween().TweenProperty(bubble, "global_position", bubble.GlobalPosition + shift, RamTime)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            }
            await Cmd.Wait(RamTime);
            await strike();

            mover.Move(mover.GlobalHome, RamBackTime);
            if (bubble != null && GodotObject.IsInstanceValid(bubble))
            {
                bubble.CreateTween().TweenProperty(bubble, "global_position", bubble.GlobalPosition - shift, RamBackTime);
            }
            await Cmd.Wait(RamBackTime);
        }
        finally
        {
            mover.Restore();
        }
    }
}
