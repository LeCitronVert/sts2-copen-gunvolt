using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The long skill animations: Voltaic Buster's grab-and-fly, Fateful Reincarnation's Vanishing World. Visual only: they
/// move creature visuals around and put them back; the cards apply the game effects after awaiting them.
/// </summary>
public static partial class SkillFx
{
    private static readonly Random VisualRng = new();

    private static Vector2 ScreenSize => new(ScreenWidth, ScreenHeight);

    private static Tween? TweenOn(Node node) => GodotObject.IsInstanceValid(node) ? node.CreateTween() : null;

    /// <summary>A full screen flash of <paramref name="color"/>, above everything, fading out.</summary>
    private static void ScreenFlash(Color color, float duration)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        var layer = new CanvasLayer { Layer = 80 };
        var rect = GvcUi.Rect(color, Vector2.Zero, tree.Root.GetVisibleRect().Size);
        rect.MouseFilter = Control.MouseFilterEnum.Ignore;
        layer.AddChild(rect);
        tree.Root.AddChild(layer);
        var tween = rect.CreateTween();
        tween.TweenProperty(rect, "modulate:a", 0f, duration);
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }

    /// <summary>The big blue electric explosion (berserk Gunvolt's sheet).</summary>
    public static void ElectricBurst(Vector2 at, float scale = 1f) => Spawn("electric_burst", at, 16f, loop: false, scale);

    private static void SetDuoHudVisible(NCreature node, bool visible)
    {
        if (node.Visuals.GetNodeOrNull<CanvasItem>("GvcDuoHud") is { } hud) hud.Visible = visible;
        // Lumen stays home (she's only shown while she sings)
        if (node.Visuals.GetNodeOrNull<CanvasItem>("GvcLumen") is { } lumen) lumen.SelfModulate = new Color(1, 1, 1, visible ? 1 : 0);
    }

    // ── Voltaic Buster ───────────────────────────────────────────────────────

    /// <summary>
    /// Gunvolt dashes to the enemy and pushes it, flies off the top of the screen; 1.5 s later he comes back grabbing it,
    /// flying left to right, right to left or top to bottom. He stops halfway, the enemy keeps going, hits the edge of
    /// the screen and explodes. Gunvolt drops to the ground with a hop and goes back to his place.
    /// The enemy's visuals are left invisible off screen: the card kills it next (<see cref="RestoreVoltaicBusterTarget"/>
    /// puts it back if it survived).
    /// </summary>
    public static async Task VoltaicBuster(Creature owner, Creature enemy)
    {
        if (NodeOf(owner) is not { } ownerNode || NodeOf(enemy) is not { } enemyNode)
        {
            await Cmd.Wait(0.3f);
            return;
        }
        var gv = ownerNode.Visuals;
        var target = enemyNode.Visuals;
        var gvHome = gv.Position;
        var gvGround = gv.GlobalPosition.Y;
        var targetStart = target.GlobalPosition;
        var body = gv.GetCurrentBody() as AnimatedSprite2D;
        var flip = body?.FlipH ?? false;
        var screen = ScreenSize;
        SetDuoHudVisible(ownerNode, false);

        try
        {
            // Dash to the enemy, push it a little
            await CreatureCmd.TriggerAnim(owner, "Attack", 0f);
            var dashTo = new Vector2(targetStart.X - 140f, gv.GlobalPosition.Y);
            TweenOn(gv)?.TweenProperty(gv, "global_position", dashTo, 0.18f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            await Cmd.Wait(0.18f);
            PlayOn(enemy, "astrasphere_hit", 24f, 2.2f);
            TweenOn(target)?.TweenProperty(target, "global_position", targetStart + new Vector2(45f, 0f), 0.12f)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            await Cmd.Wait(0.15f);

            // Off the top of the screen
            TweenOn(gv)?.TweenProperty(gv, "global_position:y", -400f, 0.28f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            await Cmd.Wait(0.28f);
            gv.Visible = false;
            await Cmd.Wait(1.5f);

            // Back, grabbing the enemy
            var direction = VisualRng.Next(3);
            var center = new Vector2(screen.X / 2f, Math.Min(targetStart.Y, screen.Y * 0.55f));
            Vector2 move, start, wall;
            switch (direction)
            {
                case 0: // left to right
                    move = Vector2.Right;
                    start = new Vector2(-250f, center.Y);
                    wall = new Vector2(screen.X - 90f, center.Y);
                    break;
                case 1: // right to left
                    move = Vector2.Left;
                    start = new Vector2(screen.X + 250f, center.Y);
                    wall = new Vector2(90f, center.Y);
                    break;
                default: // top to bottom
                    move = Vector2.Down;
                    center = new Vector2(targetStart.X, screen.Y * 0.4f);
                    start = new Vector2(center.X, -300f);
                    wall = new Vector2(center.X, screen.Y - 60f);
                    break;
            }
            var grip = move * 110f; // the enemy is just ahead of him
            gv.GlobalPosition = start;
            target.GlobalPosition = start + grip;
            gv.Visible = true;
            if (body != null) body.FlipH = direction == 1 ? !flip : flip;

            var flyIn = 0.35f;
            TweenOn(gv)?.TweenProperty(gv, "global_position", center, flyIn)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            TweenOn(target)?.TweenProperty(target, "global_position", center + grip, flyIn)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            await Cmd.Wait(flyIn);

            // He lets go: the enemy keeps going into the edge of the screen
            var throwTime = 0.22f;
            TweenOn(target)?.TweenProperty(target, "global_position", wall, throwTime)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            await Cmd.Wait(throwTime);
            var impact = enemyNode.VfxSpawnPosition;
            ElectricBurst(impact, 1.3f);
            PlayOn(enemy, "astrasphere_hit", 24f, 4f);
            ScreenFlash(new Color(0.75f, 0.9f, 1f, 0.8f), 0.35f);
            TweenOn(target)?.TweenProperty(target, "modulate:a", 0f, 0.2f);
            await Cmd.Wait(0.35f);

            // Down to the ground with a hop, then home
            var hop = TweenOn(gv);
            if (hop != null)
            {
                hop.TweenProperty(gv, "global_position:y", gvGround, 0.22f)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                hop.TweenProperty(gv, "global_position:y", gvGround - 60f, 0.14f)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                hop.TweenProperty(gv, "global_position:y", gvGround, 0.14f)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            }
            await Cmd.Wait(0.52f);
            if (body != null) body.FlipH = flip;
            TweenOn(gv)?.TweenProperty(gv, "position", gvHome, 0.3f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
            await Cmd.Wait(0.3f);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(gv))
            {
                gv.Visible = true;
                gv.Position = gvHome;
                if (body != null && GodotObject.IsInstanceValid(body)) body.FlipH = flip;
            }
            if (GodotObject.IsInstanceValid(ownerNode)) SetDuoHudVisible(ownerNode, true);
        }
    }

    /// <summary>The Voltaic Buster target survived (death prevented): its visuals come back.</summary>
    public static void RestoreVoltaicBusterTarget(Creature enemy)
    {
        if (NodeOf(enemy) is not { } node || !GodotObject.IsInstanceValid(node.Visuals)) return;
        node.Visuals.Position = Vector2.Zero;
        node.Visuals.Modulate = Colors.White;
    }

    // ── Vanishing World ──────────────────────────────────────────────────────

    /// <summary>Teleport-in: a column of light, the sprite unfolding out of it.</summary>
    private static async Task TeleportIn(Node2D node, Vector2 at, Vector2 scale)
    {
        if (Spawn("crashbolt", new Vector2(at.X, ScreenHeight / 2f), 24f, loop: true, 1f) is { } column)
        {
            column.Scale = new Vector2(1.4f, ScreenHeight / 256f);
            column.ZIndex = 72;
            FadeOutAndFree(column, 0.35f, 0.2f);
        }
        node.GlobalPosition = at;
        node.Scale = new Vector2(0.05f, scale.Y * 2.5f);
        node.Visible = true;
        var tween = TweenOn(node);
        tween?.TweenProperty(node, "scale", scale, 0.25f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        await Cmd.Wait(0.3f);
    }

    /// <summary>The state of a Vanishing World being played, to put everything back if anyone survives.</summary>
    public sealed class VanishingWorldScene
    {
        internal ColorRect? White;
        internal Sprite2D? Dragon;
        internal readonly List<(NCreature Node, int ZIndex, Color Modulate)> Creatures = new();
        internal (NCreatureVisuals Visuals, Vector2 Position)? Moved;

        /// <summary>The screen slowly comes back to normal (someone survived).</summary>
        public async Task Restore()
        {
            SongMusic.EndForced();
            if (Dragon != null && GodotObject.IsInstanceValid(Dragon))
            {
                var dragonOut = Dragon.CreateTween();
                dragonOut.TweenProperty(Dragon, "modulate:a", 0f, 1.2f);
                dragonOut.TweenCallback(Callable.From(Dragon.QueueFree));
            }
            foreach (var (node, z, modulate) in Creatures)
            {
                if (!GodotObject.IsInstanceValid(node)) continue;
                node.CreateTween().TweenProperty(node.Visuals, "modulate", modulate, 2f);
                var reset = node.CreateTween();
                reset.TweenInterval(2f);
                reset.TweenCallback(Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(node)) node.ZIndex = z;
                }));
            }
            if (Moved is { } moved && GodotObject.IsInstanceValid(moved.Visuals))
            {
                moved.Visuals.CreateTween().TweenProperty(moved.Visuals, "position", moved.Position, 1f);
            }
            if (White != null && GodotObject.IsInstanceValid(White))
            {
                var whiteOut = White.CreateTween();
                whiteOut.TweenProperty(White, "modulate:a", 0f, 2f);
                whiteOut.TweenCallback(Callable.From(White.QueueFree));
            }
            await Cmd.Wait(2f, ignoreCombatEnd: true);
        }
    }

    private static NCreature[] CreatureNodes(Creature performer) =>
        performer.CombatState is not { } combatState
            ? []
            : combatState.Creatures.Where(c => c.IsAlive).Select(NodeOf).OfType<NCreature>().ToArray();

    /// <summary>
    /// Vanishing World, played after Gunvolt's KO (<paramref name="primalDragon"/>): Gunvolt teleports to the middle of
    /// the screen, turns white and becomes the Primal Dragon, the cut-in plays, the screen turns white with every creature
    /// (and the dragon) in solid black, and explosions go off on every living creature.
    /// Another character: they teleport to the middle and attack over and over while the screen turns white; then the
    /// explosions, and they dissolve.
    /// Returns what <see cref="VanishingWorldScene.Restore"/> needs if the game goes on.
    /// </summary>
    public static async Task<VanishingWorldScene> VanishingWorld(Creature performer, bool primalDragon, string title)
    {
        var scene = new VanishingWorldScene();
        SongMusic.PlayForced("vanishing_world");
        if (Container is not Node2D container || NodeOf(performer) is not { } performerNode) return scene;
        var screen = ScreenSize;
        var middle = new Vector2(screen.X / 2f, screen.Y * 0.58f);

        Sprite2D? gunvolt = null;
        if (primalDragon)
        {
            // Gunvolt, berserk, teleports to the middle (the duo itself now shows Copen)
            gunvolt = new Sprite2D
            {
                Texture = GvcUi.LoadTexture(GvcUi.Image("sprites", "gunvolt_berserk.png")),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true, // His berserk art faces left: he faces the enemies
                ZIndex = 70,
                Visible = false,
            };
            container.AddChild(gunvolt);
            await TeleportIn(gunvolt, middle, new Vector2(4f, 4f));
            await Cmd.Wait(0.4f);

            // He turns white, and becomes the Primal Dragon
            gunvolt.CreateTween().TweenProperty(gunvolt, "modulate", new Color(8f, 8f, 8f), 0.4f);
            await Cmd.Wait(0.5f);
            ScreenFlash(Colors.White, 0.5f);
            // Assembled facing right (tools/import_batch3.py), wings spread
            gunvolt.Texture = GvcUi.LoadTexture(GvcUi.Image("sprites", "primal_dragon.png"));
            gunvolt.FlipH = false;
            gunvolt.Scale = new Vector2(1.2f, 1.2f);
            gunvolt.GlobalPosition = middle + new Vector2(0f, -140f);
            var grow = gunvolt.CreateTween();
            grow.TweenProperty(gunvolt, "scale", new Vector2(1.6f, 1.6f), 0.6f).SetTrans(Tween.TransitionType.Back)
                .SetEase(Tween.EaseType.Out);
            scene.Dragon = gunvolt;
            await Cmd.Wait(0.6f);
        }
        else
        {
            // Another character: they teleport to the middle
            var visuals = performerNode.Visuals;
            scene.Moved = (visuals, visuals.Position);
            visuals.Visible = false;
            if (Spawn("crashbolt", new Vector2(middle.X, ScreenHeight / 2f), 24f, loop: true, 1f) is { } column)
            {
                column.Scale = new Vector2(1.4f, ScreenHeight / 256f);
                FadeOutAndFree(column, 0.35f, 0.2f);
            }
            visuals.GlobalPosition = new Vector2(middle.X, visuals.GlobalPosition.Y);
            visuals.Visible = true;
            await Cmd.Wait(0.4f);
        }

        // The cut-in: the Primal Dragon, VANISHING WORLD
        await CutinOverlay.PlayArt("primal_dragon_gv", new Vector2(0.66f, 0.2f), new Color("3fa9ff"), title, always: true);

        // The screen turns white; every creature, and the dragon, in solid black
        var white = GvcUi.Rect(Colors.White, new Vector2(-400f, -400f), screen + new Vector2(800f, 800f));
        white.MouseFilter = Control.MouseFilterEnum.Ignore;
        white.ZIndex = 60;
        white.ZAsRelative = false;
        white.Modulate = new Color(1, 1, 1, 0);
        container.AddChild(white);
        scene.White = white;
        foreach (var node in CreatureNodes(performer))
        {
            scene.Creatures.Add((node, node.ZIndex, node.Visuals.Modulate));
            node.ZIndex = 65;
            node.CreateTween().TweenProperty(node.Visuals, "modulate", Colors.Black, 1.2f);
        }
        if (gunvolt != null) gunvolt.CreateTween().TweenProperty(gunvolt, "modulate", Colors.Black, 1.2f);
        white.CreateTween().TweenProperty(white, "modulate:a", 1f, 1.2f);

        if (!primalDragon)
        {
            // Attacking over and over while the world goes white
            for (var i = 0; i < 4; i++)
            {
                await CreatureCmd.TriggerAnim(performer, "Attack", 0f);
                await Cmd.Wait(0.35f);
            }
        }
        else
        {
            await Cmd.Wait(1.3f);
        }

        // Explosions on every living creature
        foreach (var node in CreatureNodes(performer))
        {
            if (!GodotObject.IsInstanceValid(node)) continue;
            ElectricBurst(node.VfxSpawnPosition, 1.1f + (float)VisualRng.NextDouble() * 0.5f);
            await Cmd.Wait(0.12f);
        }
        await Cmd.Wait(0.6f);

        if (!primalDragon) await Dissolve(performerNode);
        return scene;
    }

    /// <summary>
    /// Thanos snap: the creature fades away while specks of it drift off to the right and up. Its visuals stay hidden
    /// (alpha 0) until <see cref="VanishingWorldScene.Restore"/>.
    /// </summary>
    public static async Task Dissolve(NCreature node)
    {
        if (Container is not { } container || !GodotObject.IsInstanceValid(node)) return;
        var visuals = node.Visuals;
        var size = visuals.Bounds.Size;
        var origin = visuals.Bounds.GlobalPosition;
        for (var i = 0; i < 70; i++)
        {
            var speck = GvcUi.Rect(Colors.Black, Vector2.Zero, Vector2.One * (4f + (float)VisualRng.NextDouble() * 6f));
            speck.MouseFilter = Control.MouseFilterEnum.Ignore;
            speck.ZIndex = 66;
            speck.ZAsRelative = false;
            container.AddChild(speck);
            var x = (float)VisualRng.NextDouble();
            var y = (float)VisualRng.NextDouble();
            speck.GlobalPosition = origin + new Vector2(x * size.X, y * size.Y);
            speck.Modulate = new Color(1, 1, 1, 0);
            var delay = x * 0.9f + (float)VisualRng.NextDouble() * 0.3f; // left to right, like the snap
            var drift = new Vector2(120f + (float)VisualRng.NextDouble() * 200f, -60f - (float)VisualRng.NextDouble() * 140f);
            var tween = speck.CreateTween();
            tween.TweenInterval(delay);
            tween.TweenProperty(speck, "modulate:a", 1f, 0.05f);
            tween.Parallel().TweenProperty(speck, "global_position", speck.GlobalPosition + drift, 1.2f)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(speck, "modulate:a", 0f, 1.2f).SetDelay(0.2f);
            tween.TweenCallback(Callable.From(speck.QueueFree));
        }
        visuals.CreateTween().TweenProperty(visuals, "modulate:a", 0f, 1.2f).SetDelay(0.3f);
        await Cmd.Wait(1.6f);
    }

    /// <summary>
    /// A game over caused by Vanishing World skips the run's end screen: straight back to the title.
    /// Set by <see cref="Cards.VanishingWorld"/> around its kill.
    /// </summary>
    public static bool SkipGameOverScreen { get; set; }

    /// <summary>
    /// Instead of the run's end screen: the screen (already white from the cutscene) fades to full white, then to black,
    /// over everything; under that the game goes back to the title, and the black fades out on the title screen.
    /// </summary>
    [HarmonyPatch(typeof(NRun), nameof(NRun.ShowGameOverScreen))]
    public static class SkipGameOverPatch
    {
        public static bool Prefix()
        {
            if (!SkipGameOverScreen) return true;
            SkipGameOverScreen = false;
            TaskHelper.RunSafely(FadeToTitle());
            return false;
        }
    }

    private static async Task FadeToTitle()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        var layer = new CanvasLayer { Layer = 128 };
        var veil = GvcUi.Rect(Colors.White, Vector2.Zero, tree.Root.GetVisibleRect().Size);
        veil.MouseFilter = Control.MouseFilterEnum.Stop; // Nothing clickable meanwhile
        veil.Modulate = new Color(1, 1, 1, 0);
        layer.AddChild(veil);
        tree.Root.AddChild(layer);

        // White, then black
        var fade = veil.CreateTween();
        fade.TweenProperty(veil, "modulate:a", 1f, 1.2f);
        fade.TweenProperty(veil, "color", Colors.Black, 1.4f);
        await tree.ToSignal(fade, Tween.SignalName.Finished);
        SongMusic.EndForced();

        try
        {
            if (NGame.Instance is { } game) await game.ReturnToMainMenuAfterRun();
        }
        finally
        {
            if (GodotObject.IsInstanceValid(veil))
            {
                var reveal = veil.CreateTween();
                reveal.TweenProperty(veil, "modulate:a", 0f, 0.8f);
                reveal.TweenCallback(Callable.From(layer.QueueFree));
            }
        }
    }
}
