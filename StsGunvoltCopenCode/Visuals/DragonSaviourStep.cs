using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// IP: Dragon Saviours: while Gunvolt shields the other players (<see cref="IpDragonSavioursPower.Shielding"/>), his
/// creature steps in front of the team, without walking into the enemies (like Shion's Frontliner), and goes back
/// after. Visual only.
/// </summary>
public static class DragonSaviourStep
{
    private const float MoveTime = 0.35f;
    private const float FrontGap = 50f;
    private const float MinFrontStep = 150f;
    private const float Margin = 40f;

    public static void Attach(NCreature node)
    {
        var creature = node.Entity;
        if (creature.Player is not { } player || creature != player.Creature) return;

        Vector2? home = null;
        Tween? tween = null;

        void Move(Vector2 target, bool global)
        {
            if (tween != null && tween.IsValid()) tween.Kill();
            tween = node.CreateTween().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(node, global ? "global_position" : "position", target, MoveTime);
        }

        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(node) || node.Visuals == null) return;
            var shielding = creature.IsAlive && creature.Powers.OfType<IpDragonSavioursPower>().Any(p => p.Shielding);
            if (shielding)
            {
                if (home != null) return;
                home = node.Position;
                Move(FrontPosition(node), global: true);
            }
            else if (home is { } back)
            {
                home = null;
                Move(back, global: false);
            }
        }

        void OnCombatStateChanged(CombatState _) => Refresh();
        void OnPowerChanged(ImagePulsePower _) => Refresh();
        void OnDismissed(ImagePulsePower _, MegaCrit.Sts2.Core.Entities.Creatures.Creature __) => Refresh();

        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        ImagePulsePower.Changed += OnPowerChanged;
        ImagePulsePower.Dismissed += OnDismissed;
        node.TreeExiting += () =>
        {
            CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
            ImagePulsePower.Changed -= OnPowerChanged;
            ImagePulsePower.Dismissed -= OnDismissed;
        };
    }

    /// <summary>Global position putting him ahead of the front ally, short of the enemies.</summary>
    private static Vector2 FrontPosition(NCreature node)
    {
        var own = node.Visuals.Bounds.GetGlobalRect().Abs();
        var feet = new Vector2(own.GetCenter().X, own.End.Y);
        var nodes = NCombatRoom.Instance?.CreatureNodes
            .Where(n => GodotObject.IsInstanceValid(n) && n != node && n.Entity.IsAlive).ToList() ?? [];
        var allies = nodes.Where(n => n.Entity.Side == node.Entity.Side).ToList();
        var enemies = nodes.Where(n => n.Entity.Side != node.Entity.Side).ToList();

        var width = own.Size.X;
        var front = allies.Count > 0 ? allies.Max(n => n.Visuals.Bounds.GetGlobalRect().Abs().End.X) : feet.X;
        var x = Mathf.Max(front + FrontGap + width * 0.5f, feet.X + MinFrontStep);
        if (enemies.Count > 0)
        {
            var enemyFront = enemies.Min(n => n.Visuals.Bounds.GetGlobalRect().Abs().Position.X);
            x = Mathf.Min(x, enemyFront - Margin - width * 0.5f);
        }
        return node.GlobalPosition + new Vector2(x - feet.X, 0f);
    }
}
