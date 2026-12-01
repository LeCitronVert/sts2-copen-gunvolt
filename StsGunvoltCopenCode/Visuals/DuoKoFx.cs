using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The duo's KO: the Tagged-In character plays their lethal hurt animation ("die": the first hurt frames), holds its
/// last frame, turns white, then bursts into white bubbles and disappears.
/// Plays on a KO where the partner Tags-In, before Anthem revives them, and on a real death (in combat, or out of
/// combat on the game-over screen).
/// <see cref="Restore"/> (or a Tag-In, through <c>DuoVisuals</c>) brings the body back.
/// Visual only: the waits are local, like the cut-ins.
/// </summary>
public static class DuoKoFx
{
    private const float HoldTime = 0.35f;   // On the last hurt frame
    private const float WhiteTime = 0.3f;
    private const float WhiteHold = 0.12f;
    private const float BubblesTime = 1.1f; // Until the bubbles are mostly gone

    private static readonly string BubblesScene = Path.Join(MainFile.ResPath, "scenes", "ko_bubbles.tscn");
    /// <summary>Each body's own material while a KO has replaced it (by instance id).</summary>
    private static readonly Dictionary<ulong, Material?> SavedMaterials = [];

    private static Shader? _whiteShader;

    private static Shader WhiteShader => _whiteShader ??= new Shader
    {
        Code = """
            shader_type canvas_item;
            uniform float white = 0.0;
            void fragment() {
                COLOR.rgb = mix(COLOR.rgb, vec3(1.0), white);
            }
            """,
    };

    /// <summary>Creatures whose KO is playing (Anthem's aura stays off meanwhile).</summary>
    private static readonly HashSet<Creature> Playing = [];

    public static bool IsPlaying(Creature creature) => Playing.Contains(creature);

    private static AnimatedSprite2D? Body(Creature creature, out NCreature? node)
    {
        node = NCombatRoom.Instance?.GetCreatureNode(creature);
        if (node == null || !GodotObject.IsInstanceValid(node) || node.Visuals == null) return null;
        return node.Visuals.GetCurrentBody() as AnimatedSprite2D;
    }

    public static async Task PlayKo(Creature creature)
    {
        if (Body(creature, out var node) is not { } body || node == null) return;
        if (!Playing.Add(creature)) return;
        try
        {
            await Explode(body, node, t => Cmd.Wait(t, ignoreCombatEnd: true), hideChildren: true);
        }
        finally
        {
            Playing.Remove(creature);
        }
    }

    /// <summary>
    /// Hurt held on its last frame, white, then bubbles (added to <paramref name="fxParent"/>) and the body disappears.
    /// With <paramref name="hideChildren"/> false only the body's own pixels go (the merchant scene's Gunvolt is a child of Copen).
    /// </summary>
    private static async Task Explode(AnimatedSprite2D body, Node fxParent, Func<float, Task> wait, bool hideChildren)
    {
        SavedMaterials.TryAdd(body.GetInstanceId(), body.Material);
        body.Material = null;
        body.Visible = true;
        body.Modulate = Colors.White;

        // Hurt, held on its last frame
        body.Play("die");
        await wait(AnimationLength(body, "die") + HoldTime);
        if (!GodotObject.IsInstanceValid(body)) return;

        // White
        var white = new ShaderMaterial { Shader = WhiteShader };
        body.Material = white;
        body.CreateTween().TweenMethod(Callable.From<float>(v => white.SetShaderParameter("white", v)), 0f, 1f, WhiteTime);
        await wait(WhiteTime + WhiteHold);
        if (!GodotObject.IsInstanceValid(body) || !GodotObject.IsInstanceValid(fxParent)) return;

        // Bubbles
        SfxCmd.Play("event:/sfx/enemy/enemy_fade");
        var center = body.GlobalPosition;
        if (hideChildren) body.Visible = false;
        else body.SelfModulate = Colors.Transparent;
        if (ResourceLoader.Exists(BubblesScene))
        {
            var bubbles = GD.Load<PackedScene>(BubblesScene).Instantiate<Node2D>();
            fxParent.AddChild(bubbles);
            bubbles.GlobalPosition = center;
        }
        await wait(BubblesTime);
    }

    /// <summary>The body back after a KO (Anthem): idle, with a flash.</summary>
    public static void Restore(Creature creature)
    {
        if (Body(creature, out _) is not { } body) return;
        Reset(body);
        body.Play("idle");
        body.Modulate = new Color(3f, 3f, 3f);
        body.CreateTween().TweenProperty(body, "modulate", Colors.White, 0.35f);
    }

    /// <summary>Undoes what a KO did to the body (also on Tag-In: the partner shows up normally).</summary>
    public static void Reset(AnimatedSprite2D body)
    {
        if (SavedMaterials.Remove(body.GetInstanceId(), out var material)) body.Material = material;
        body.Visible = true;
    }

    private static float AnimationLength(AnimatedSprite2D body, string animation)
    {
        var frames = body.SpriteFrames;
        if (frames == null || !frames.HasAnimation(animation)) return 0f;
        var speed = (float)frames.GetAnimationSpeed(animation);
        if (speed <= 0f) return 0f;
        var total = 0f;
        for (var i = 0; i < frames.GetFrameCount(animation); i++) total += (float)frames.GetFrameDuration(animation, i);
        return total / speed;
    }

    /// <summary>A real death (no partner left, no Anthem): same KO, and the body stays gone.</summary>
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    public static class StartDeathAnimPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCreature __instance)
        {
            if (__instance.Entity is not { } creature || creature.Player is not { } player
                || creature != player.Creature || !DuoSave.IsDuo(player)) return;
            TaskHelper.RunSafely(PlayKo(creature));
        }
    }

    /// <summary>
    /// A real death out of combat (event, merchant, rest site): the game-over screen shows the bodies with their "die"
    /// animation, which our sprites don't have as a Spine anim. Play the same KO explosion on them instead.
    /// </summary>
    [HarmonyPatch(typeof(NGameOverScreen), "MoveCreaturesToDifferentLayerAndDisableUi")]
    public static class GameOverPatch
    {
        private static readonly AccessTools.FieldRef<NGameOverScreen, Control> CreatureContainer =
            AccessTools.FieldRefAccess<NGameOverScreen, Control>("_creatureContainer");

        [HarmonyPostfix]
        public static void Postfix(NGameOverScreen __instance)
        {
            if (NCombatRoom.Instance != null) return; // In combat, StartDeathAnim already plays it
            var container = CreatureContainer(__instance);
            if (container == null) return;
            foreach (var child in container.GetChildren())
            {
                switch (child)
                {
                    case NCreatureVisuals visuals when visuals.GetCurrentBody() is AnimatedSprite2D body && IsOurs(body):
                        TaskHelper.RunSafely(Explode(body, visuals, t => Wait(body, t), hideChildren: true));
                        break;
                    case NMerchantCharacter merchant:
                        // Copen is the scene's root sprite, Gunvolt its child: both go
                        if (merchant.GetChildCount() == 0 || merchant.GetChild(0) is not AnimatedSprite2D root || !IsOurs(root)) break;
                        foreach (var sprite in root.GetChildren().OfType<AnimatedSprite2D>().Where(IsOurs))
                            TaskHelper.RunSafely(Explode(sprite, merchant, t => Wait(sprite, t), hideChildren: true));
                        TaskHelper.RunSafely(Explode(root, merchant, t => Wait(root, t), hideChildren: false));
                        break;
                }
            }
        }

        private static bool IsOurs(AnimatedSprite2D sprite) =>
            sprite.SpriteFrames?.ResourcePath.StartsWith(MainFile.ResPath) == true;

        private static async Task Wait(Node node, float seconds)
        {
            if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree() || seconds <= 0f) return;
            await node.ToSignal(node.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        }
    }
}
