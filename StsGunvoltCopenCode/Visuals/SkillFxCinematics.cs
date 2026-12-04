using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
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

    /// <summary>Where each Voltaic Buster target stood, to put it back if it survives.</summary>
    private static readonly Dictionary<Creature, Vector2> BusterHomes = new();

    /// <summary>
    /// Gunvolt dashes to the enemy and grabs it, then flies off the top of the screen carrying it. 1.5 s later he comes
    /// back holding it, flying left to right, right to left or top to bottom; halfway across he drops it: he stops, the
    /// enemy keeps going, hits the edge of the screen and explodes. Gunvolt drops to the ground with a hop and goes back
    /// to his place.
    /// The enemy's whole node is moved (its visuals alone get put back by the game). It's left invisible against the
    /// edge: the card kills it next (<see cref="RestoreVoltaicBusterTarget"/> puts it back if it survived).
    /// </summary>
    public static async Task VoltaicBuster(Creature owner, Creature enemy)
    {
        if (NodeOf(owner) is not { } ownerNode || NodeOf(enemy) is not { } enemyNode)
        {
            await Cmd.Wait(0.3f);
            return;
        }
        var gv = ownerNode.Visuals;
        var gvHome = gv.Position;
        var gvGround = gv.GlobalPosition.Y;
        var enemyHome = enemyNode.GlobalPosition;
        BusterHomes[enemy] = enemyHome;
        // The enemy node's offset from its centre (moves are planned for its centre)
        var enemyCenterOffset = enemyNode.VfxSpawnPosition - enemyHome;
        var body = gv.GetCurrentBody() as AnimatedSprite2D;
        var flip = body?.FlipH ?? false;
        var screen = ScreenSize;
        SetDuoHudVisible(ownerNode, false);

        // Moves the enemy so that its centre ends up at `center`
        void MoveEnemy(Vector2 center, float time, Tween.TransitionType trans, Tween.EaseType ease) =>
            TweenOn(enemyNode)?.TweenProperty(enemyNode, "global_position", center - enemyCenterOffset, time)
                .SetTrans(trans).SetEase(ease);

        try
        {
            // Dash to the enemy and grab it (a hit spark, a little shove)
            await CreatureCmd.TriggerAnim(owner, "Attack", 0f);
            var enemyCenter = enemyNode.VfxSpawnPosition;
            var dashTo = new Vector2(enemyCenter.X - 140f, gv.GlobalPosition.Y);
            TweenOn(gv)?.TweenProperty(gv, "global_position", dashTo, 0.18f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            await Cmd.Wait(0.18f);
            PlayOn(enemy, "astrasphere_hit", 24f, 2.2f);
            enemyCenter += new Vector2(30f, 0f);
            MoveEnemy(enemyCenter, 0.12f, Tween.TransitionType.Back, Tween.EaseType.Out);
            await Cmd.Wait(0.2f);

            // Off the top of the screen, carrying it
            var rise = 0.32f;
            var gvRise = gv.GlobalPosition.Y + 400f + screen.Y * 0.2f;
            TweenOn(gv)?.TweenProperty(gv, "global_position:y", gv.GlobalPosition.Y - gvRise, rise)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            MoveEnemy(enemyCenter - new Vector2(0f, gvRise), rise, Tween.TransitionType.Quad, Tween.EaseType.In);
            await Cmd.Wait(rise);
            gv.Visible = false;
            enemyNode.Visible = false;
            await Cmd.Wait(1.5f);

            // Back, holding it
            var direction = VisualRng.Next(3);
            var center = new Vector2(screen.X / 2f, Math.Min(enemyHome.Y + enemyCenterOffset.Y, screen.Y * 0.55f));
            Vector2 move, start, wall;
            switch (direction)
            {
                case 0: // left to right
                    move = Vector2.Right;
                    start = new Vector2(-300f, center.Y);
                    wall = new Vector2(screen.X - 90f, center.Y);
                    break;
                case 1: // right to left
                    move = Vector2.Left;
                    start = new Vector2(screen.X + 300f, center.Y);
                    wall = new Vector2(90f, center.Y);
                    break;
                default: // top to bottom
                    move = Vector2.Down;
                    center = new Vector2(screen.X / 2f, screen.Y * 0.4f);
                    start = new Vector2(center.X, -350f);
                    wall = new Vector2(center.X, screen.Y - 60f);
                    break;
            }
            var grip = move * 110f; // the enemy is just ahead of him
            gv.GlobalPosition = start;
            enemyNode.GlobalPosition = start + grip - enemyCenterOffset;
            gv.Visible = true;
            enemyNode.Visible = true;
            if (body != null) body.FlipH = direction == 1 ? !flip : flip;

            // Flying in together, at full speed (no easing: he lets go mid-flight)
            var flyIn = 0.3f;
            TweenOn(gv)?.TweenProperty(gv, "global_position", center, flyIn);
            MoveEnemy(center + grip, flyIn, Tween.TransitionType.Linear, Tween.EaseType.In);
            await Cmd.Wait(flyIn);

            // Halfway: he drops it and brakes, it keeps going into the edge of the screen
            TweenOn(gv)?.TweenProperty(gv, "global_position", center + move * 40f, 0.15f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            var throwTime = 0.2f;
            MoveEnemy(wall, throwTime, Tween.TransitionType.Linear, Tween.EaseType.In);
            await Cmd.Wait(throwTime);
            ElectricBurst(wall, 1.3f);
            ModSfx.Play(ModSfx.VoltaicBuster);
            PlayOn(enemy, "astrasphere_hit", 24f, 4f);
            ScreenFlash(new Color(0.75f, 0.9f, 1f, 0.8f), 0.35f);
            TweenOn(enemyNode)?.TweenProperty(enemyNode, "modulate:a", 0f, 0.2f);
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
            if (GodotObject.IsInstanceValid(enemyNode)) enemyNode.Visible = true;
            if (GodotObject.IsInstanceValid(ownerNode)) SetDuoHudVisible(ownerNode, true);
        }
    }

    /// <summary>After Voltaic Buster's kill: a target that survived (death prevented) comes back to its place.</summary>
    public static void RestoreVoltaicBusterTarget(Creature enemy)
    {
        if (!BusterHomes.Remove(enemy, out var home) || enemy.IsDead) return;
        if (NodeOf(enemy) is not { } node || !GodotObject.IsInstanceValid(node)) return;
        node.GlobalPosition = home;
        node.Modulate = Colors.White;
        node.Visible = true;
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

    /// <summary>
    /// The "white world": the combat drawn as a black silhouette on white. A key colour (magenta) is laid behind the
    /// creatures (back VFX layer), and a full-screen pass in front of the room turns that key white and everything else
    /// black: every creature, the dragon and the game's explosions, however they're drawn.
    /// </summary>
    private const string SilhouetteShader = """
        shader_type canvas_item;
        uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
        uniform vec3 key = vec3(1.0, 0.0, 1.0);
        void fragment() {
            vec3 c = texture(screen_tex, SCREEN_UV).rgb;
            COLOR = distance(c, key) < 0.12 ? vec4(1.0) : vec4(0.0, 0.0, 0.0, 1.0);
        }
        """;

    private static readonly Color SilhouetteKey = new(1f, 0f, 1f);

    /// <summary>A full-screen white veil above everything (to hide switches), returned so it can be faded out.</summary>
    private static async Task<ColorRect?> VeilIn(float duration, Color color)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return null;
        var layer = new CanvasLayer { Layer = 85 };
        var veil = GvcUi.Rect(color, Vector2.Zero, tree.Root.GetVisibleRect().Size);
        veil.MouseFilter = Control.MouseFilterEnum.Ignore;
        veil.Modulate = new Color(1, 1, 1, 0);
        layer.AddChild(veil);
        tree.Root.AddChild(layer);
        veil.CreateTween().TweenProperty(veil, "modulate:a", 1f, duration);
        await Cmd.Wait(duration, ignoreCombatEnd: true);
        return veil;
    }

    private static void VeilOut(ColorRect? veil, float duration)
    {
        if (veil == null || !GodotObject.IsInstanceValid(veil)) return;
        var tween = veil.CreateTween();
        tween.TweenProperty(veil, "modulate:a", 0f, duration);
        tween.TweenCallback(Callable.From(() => veil.GetParent()?.QueueFree()));
    }

    // ── Hiding the HUD during Vanishing World ───────────────────────────────

    /// <summary>Whether the HUD is hidden (Vanishing World): turn banners aren't shown either.</summary>
    public static bool HidingUi { get; private set; }

    private static readonly List<(CanvasItem Node, bool Visible)> HiddenUi = new();
    private static readonly List<NCreature> HiddenCreatureUi = new();

    /// <summary>
    /// Hides every part of the HUD: the combat UI (hand, piles, energy, the card being played), the run's top bar and
    /// relics, turn banners, and the creatures' health bars and intents. From before Vanishing World is played (so it
    /// never shows) until <see cref="ShowCombatUi"/>, or for good if the run ends.
    /// </summary>
    public static void HideCombatUi()
    {
        if (HidingUi) return;
        HidingUi = true;
        HiddenUi.Clear();
        HiddenCreatureUi.Clear();
        void Hide(CanvasItem? node)
        {
            if (node == null || !GodotObject.IsInstanceValid(node)) return;
            HiddenUi.Add((node, node.Visible));
            node.Visible = false;
        }
        if (NCombatRoom.Instance is { } room)
        {
            Hide(room.Ui);
            foreach (var child in room.GetChildren())
            {
                if (child is NPlayerTurnBanner or NEnemyTurnBanner) ((Node)child).QueueFree();
            }
        }
        Hide(NRun.Instance?.GlobalUi);
        foreach (var node in NCombatRoom.Instance is { } combatRoom
                     ? combatRoom.FindChildren("*", "", true, false).OfType<NCreature>()
                     : [])
        {
            // Intents (their own container, untouched by the game's UI fade)
            Hide(node.GetNodeOrNull<CanvasItem>("%Intents"));
            // Health bars, block... (by name: not every game version has them)
            if (!node.HasMethod("AnimDisableUi")) continue;
            node.Call("AnimDisableUi");
            HiddenCreatureUi.Add(node);
        }
    }

    /// <summary>Someone survived Vanishing World: the HUD comes back.</summary>
    public static void ShowCombatUi()
    {
        if (!HidingUi) return;
        HidingUi = false;
        foreach (var (node, visible) in HiddenUi)
        {
            if (GodotObject.IsInstanceValid(node)) node.Visible = visible;
        }
        foreach (var node in HiddenCreatureUi)
        {
            if (GodotObject.IsInstanceValid(node) && node.Entity.IsAlive && node.HasMethod("AnimEnableUi"))
            {
                node.Call("AnimEnableUi");
            }
        }
        HiddenUi.Clear();
        HiddenCreatureUi.Clear();
    }

    [HarmonyPatch(typeof(NEnemyTurnBanner), nameof(NEnemyTurnBanner.Create))]
    public static class NoEnemyTurnBannerPatch
    {
        public static bool Prefix(ref NEnemyTurnBanner? __result)
        {
            if (!HidingUi) return true;
            __result = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(NPlayerTurnBanner), nameof(NPlayerTurnBanner.Create))]
    public static class NoPlayerTurnBannerPatch
    {
        public static bool Prefix(ref NPlayerTurnBanner? __result)
        {
            if (!HidingUi) return true;
            __result = null;
            return false;
        }
    }

    /// <summary>What a Vanishing World put on screen or moved, to put back if anyone survives.</summary>
    public sealed class VanishingWorldScene
    {
        internal ColorRect? Backdrop;
        internal ColorRect? Silhouettes;
        internal Sprite2D? Dragon;
        internal (NCreatureVisuals Visuals, Vector2 Position, Color Modulate)? Moved;

        private bool _hurtLoopStopped;

        /// <summary>
        /// Every character plays their hurt animation over and over until they die (or until <see cref="Restore"/>).
        /// Real-time timer, so it can't spin even in Instant mode.
        /// </summary>
        internal void StartHurtLoop(IReadOnlyList<NCreature> nodes)
        {
            _ = TaskHelper.RunSafely(HurtLoop(nodes));
        }

        private async Task HurtLoop(IReadOnlyList<NCreature> nodes)
        {
            if (Engine.GetMainLoop() is not SceneTree tree) return;
            while (!_hurtLoopStopped)
            {
                var anyone = false;
                foreach (var node in nodes)
                {
                    if (!GodotObject.IsInstanceValid(node) || !node.Entity.IsAlive) continue;
                    anyone = true;
                    _ = TaskHelper.RunSafely(CreatureCmd.TriggerAnim(node.Entity, "Hit", 0f));
                }
                if (!anyone) return;
                await tree.ToSignal(tree.CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
            }
        }

        internal void Remove()
        {
            foreach (var node in new CanvasItem?[] { Backdrop, Silhouettes, Dragon })
            {
                if (node != null && GodotObject.IsInstanceValid(node)) node.QueueFree();
            }
            if (Moved is { } moved && GodotObject.IsInstanceValid(moved.Visuals))
            {
                moved.Visuals.Position = moved.Position;
                moved.Visuals.Modulate = moved.Modulate;
            }
        }

        /// <summary>
        /// Someone survived: white, then back to the fight as it was. (If nobody did, the screen stays white and fades
        /// to black on the way to the title: <see cref="FadeToTitle"/>.)
        /// </summary>
        public async Task Restore()
        {
            _hurtLoopStopped = true;
            var veil = await VeilIn(0.5f, Colors.White);
            Remove();
            ShowCombatUi();
            SongMusic.EndForced();
            GameSounds.Muted = false;
            VeilOut(veil, 1.4f);
            await Cmd.Wait(1.4f, ignoreCombatEnd: true);
        }
    }

    /// <summary>One of the base game's fire bursts, mid-sized.</summary>
    private static void Burst(Node container, Vector2 at)
    {
        if (NFireBurstVfx.Create(at, 0.3f + (float)VisualRng.NextDouble() * 0.25f) is { } burst) container.AddChild(burst);
    }

    private static NCreature[] CreatureNodes(Creature performer) =>
        performer.CombatState is not { } combatState
            ? []
            : combatState.Creatures.Where(c => c.IsAlive).Select(NodeOf).OfType<NCreature>().ToArray();

    private static readonly Vector2 PrimalDragonFace = new(0.66f, 0.2f);
    private static readonly Color PrimalDragonColor = new("3fa9ff");

    /// <summary>
    /// Vanishing World, played after Gunvolt's KO (<paramref name="primalDragon"/>):
    /// <list type="number">
    /// <item>berserk Gunvolt teleports to the middle of the screen (the duo itself now shows Copen), a short pause;</item>
    /// <item>the "VANISHING WORLD" cut-in;</item>
    /// <item>the screen turns white, every creature and Gunvolt in solid black (<see cref="SilhouetteShader"/>);</item>
    /// <item>he turns into the Primal Dragon (Lumen's wings spread behind him);</item>
    /// <item>the base game's fire bursts all over every character, players and enemies, and all over the screen, also
    /// in black.</item>
    /// </list>
    /// Another character: they teleport to the middle, the cut-in, the screen turns white while they attack over and over,
    /// the explosions, then they dissolve.
    /// The card then kills everyone, still in the white world: <see cref="VanishingWorldScene.Restore"/> if anyone
    /// survives, else the fade to black and the title. Game sounds are muted from the explosions on (deaths, game over).
    /// </summary>
    public static async Task<VanishingWorldScene> VanishingWorld(Creature performer, bool primalDragon, string title)
    {
        var scene = new VanishingWorldScene();
        HideCombatUi();
        SongMusic.PlayForced("vanishing_world");
        // The combat VFX layer is a Control: any node will do as a parent
        if (Container is not { } container || NodeOf(performer) is not { } performerNode
            || NCombatRoom.Instance?.BackCombatVfxContainer is not { } back)
        {
            // No combat room to draw in: still the cut-in, and the same pause before everyone dies
            await CutinOverlay.PlayArt("primal_dragon_gv", PrimalDragonFace, PrimalDragonColor, title, always: true,
            finalHold: 1f);
            await Cmd.Wait(2f);
            GameSounds.Muted = true;
            return scene;
        }
        var screen = ScreenSize;
        var middle = new Vector2(screen.X / 2f, screen.Y * 0.58f);

        // 1. Teleport to the middle, then a short pause
        Sprite2D? gunvolt = null;
        if (primalDragon)
        {
            gunvolt = new Sprite2D
            {
                Texture = GvcUi.LoadTexture(GvcUi.Image("sprites", "gunvolt_berserk.png")),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true, // His berserk art faces left: he faces the enemies
                Visible = false,
            };
            container.AddChild(gunvolt);
            scene.Dragon = gunvolt;
            await TeleportIn(gunvolt, middle, new Vector2(4f, 4f));
        }
        else
        {
            var visuals = performerNode.Visuals;
            scene.Moved = (visuals, visuals.Position, visuals.Modulate);
            visuals.Visible = false;
            if (Spawn("crashbolt", new Vector2(middle.X, ScreenHeight / 2f), 24f, loop: true, 1f) is { } column)
            {
                column.Scale = new Vector2(1.4f, ScreenHeight / 256f);
                FadeOutAndFree(column, 0.35f, 0.2f);
            }
            visuals.GlobalPosition = new Vector2(middle.X, visuals.GlobalPosition.Y);
            visuals.Visible = true;
        }
        await Cmd.Wait(0.8f);

        // 2. The cut-in, before anything changes
        await CutinOverlay.PlayArt("primal_dragon_gv", PrimalDragonFace, PrimalDragonColor, title, always: true,
            finalHold: 1f);

        // 3. The screen turns white: everything in the room in solid black from then on
        var veil = await VeilIn(0.7f, Colors.White);
        var huge = new Vector2(8000f, 8000f);
        scene.Backdrop = GvcUi.Rect(SilhouetteKey, Vector2.Zero, huge);
        scene.Backdrop.MouseFilter = Control.MouseFilterEnum.Ignore;
        back.AddChild(scene.Backdrop);
        scene.Backdrop.GlobalPosition = new Vector2(-3000f, -3000f);
        scene.Silhouettes = GvcUi.Rect(Colors.White, Vector2.Zero, huge);
        scene.Silhouettes.MouseFilter = Control.MouseFilterEnum.Ignore;
        scene.Silhouettes.Material = new ShaderMaterial { Shader = new Shader { Code = SilhouetteShader } };
        scene.Silhouettes.ZIndex = 50; // In front of the whole room (scene -10, VFX -9)
        scene.Silhouettes.ZAsRelative = false;
        container.AddChild(scene.Silhouettes);
        scene.Silhouettes.GlobalPosition = new Vector2(-3000f, -3000f);
        VeilOut(veil, 0.6f);
        await Cmd.Wait(0.6f);

        if (primalDragon && gunvolt != null)
        {
            await Cmd.Wait(0.5f);
            // 4. He becomes the Primal Dragon
            ScreenFlash(Colors.White, 0.4f);
            gunvolt.Texture = GvcUi.LoadTexture(GvcUi.Image("sprites", "primal_dragon.png"));
            gunvolt.FlipH = false; // Already facing right
            gunvolt.Scale = new Vector2(0.9f, 0.9f);
            gunvolt.GlobalPosition = middle + new Vector2(0f, -110f);
            gunvolt.CreateTween().TweenProperty(gunvolt, "scale", new Vector2(1.3f, 1.3f), 0.7f)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            await Cmd.Wait(1.4f);
        }
        else
        {
            for (var i = 0; i < 4; i++)
            {
                await CreatureCmd.TriggerAnim(performer, "Attack", 0f);
                await Cmd.Wait(0.35f);
            }
        }

        // 5. The base game's explosions on every character and all over the place, a bit past the screen's edges
        // (black, like everything else); everyone flinches in their hurt animation until they die
        GameSounds.Muted = true;
        var targets = CreatureNodes(performer);
        scene.StartHurtLoop(targets);
        const int waves = 8;
        const float waveTime = 0.3f;
        const int columns = 6, rows = 3;
        const float margin = 0.08f; // past each edge, as a fraction of the screen
        var cell = new Vector2(screen.X * (1f + 2f * margin) / columns, screen.Y * (1f + 2f * margin) / rows);
        var origin = new Vector2(-screen.X * margin, -screen.Y * margin);
        for (var wave = 0; wave < waves; wave++)
        {
            foreach (var node in targets)
            {
                if (!GodotObject.IsInstanceValid(node)) continue;
                var size = node.Visuals.Bounds.Size;
                var at = node.GetBottomOfHitbox() + new Vector2(((float)VisualRng.NextDouble() - 0.5f) * size.X,
                    -(float)VisualRng.NextDouble() * size.Y * 0.7f);
                Burst(container, at);
            }
            // Everywhere: a jittered grid over the whole screen, so no area is ever left out
            for (var x = 0; x < columns; x++)
            {
                for (var y = 0; y < rows; y++)
                {
                    Burst(container, origin + new Vector2((x + (float)VisualRng.NextDouble()) * cell.X,
                        (y + (float)VisualRng.NextDouble()) * cell.Y));
                }
            }
            await Cmd.Wait(waveTime);
        }
        await Cmd.Wait(0.3f);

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
            GameSounds.Muted = false;
            HidingUi = false;
            HiddenUi.Clear();
            HiddenCreatureUi.Clear();
            if (GodotObject.IsInstanceValid(veil))
            {
                var reveal = veil.CreateTween();
                reveal.TweenProperty(veil, "modulate:a", 0f, 0.8f);
                reveal.TweenCallback(Callable.From(layer.QueueFree));
            }
        }
    }
}
