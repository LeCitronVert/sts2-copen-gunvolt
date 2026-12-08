using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Monsters;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

public static partial class SkillFx
{
    // ── Superboss cutscenes (Events/SuperbossEvent): Nova's entrance, Asimov's transformation ──

    private const float DescentHeight = 900f;
    private const float DescentTime = 1.6f;

    /// <summary>
    /// A plain timer wait. Cmd.Wait returns at once while the last combat is still flagged as ending, which it is
    /// between the Act 3 boss and the superboss fight.
    /// </summary>
    public static async Task RealWait(float seconds)
    {
        if (seconds <= 0f || Engine.GetMainLoop() is not SceneTree tree) return;
        await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    /// <summary>Hides or shows a creature's whole node (Nova waits off screen until he floats down).</summary>
    public static void SetCreatureVisible(Creature creature, bool visible)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is { } node) node.Visible = visible;
    }

    /// <summary>Nova floats down from above the screen to his spot, in his float animation, then idles.</summary>
    public static async Task NovaDescend(Creature nova)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(nova) is not { } node) return;
        var home = node.Position;
        node.Position = home + new Vector2(0f, -DescentHeight);
        node.Visible = true;
        SuperbossMonster.PlayAnimation(nova, "float");
        var tween = node.CreateTween();
        tween.TweenProperty(node, "position", home, DescentTime).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        await RealWait(DescentTime + 0.2f);
        if (GodotObject.IsInstanceValid(node)) node.Position = home;
        SuperbossMonster.PlayAnimation(nova, "idle");
    }

    /// <summary>
    /// Asimov's transformation (his transform animation, 10 fps): he takes his glasses off (frames 0-11), lightning
    /// gathers and a Crashbolt strikes him (12), a white screen flash as he turns white (17), then he stands as the
    /// Azure Striker (idle).
    /// </summary>
    public static async Task AsimovTransform(Creature asimov)
    {
        SuperbossMonster.PlayAnimation(asimov, "transform");
        await RealWait(1.2f);
        CrashboltStrike(asimov);
        ModSfx.Play(ModSfx.Electricity);
        await RealWait(0.5f);
        ScreenFlash(Colors.White, 0.7f);
        await RealWait(0.5f);
        SuperbossMonster.PlayAnimation(asimov, "idle");
        await RealWait(0.6f);
    }
}
