using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// "Final X-Shredder", the duo's part in ShionTheBruiser's Act 4 finale (<see cref="StrifeFinaleInterop"/>):
/// <list type="number">
/// <item>The cut-in of both of them, in blue and red.</item>
/// <item>Lumen, Lola, Copen and Gunvolt appear together; Copen and Gunvolt dash off the screen.</item>
/// <item>Lumen sings, pulling the enemy to the center of the screen.</item>
/// <item>Lola teleports around the screen, firing Neon Rays at him.</item>
/// <item>Gunvolt appears below him and casts: giant Voltaic Chains from off screen tie him in place; a giant ring of
/// Astraspheres orbits in and out of him 3 times, then flies out.</item>
/// <item>Copen and Lola do their Colossal Maelstrom: Lola's Darkness Trigger, then they tear through him from both sides,
/// again and again, faster, with afterimages; the last pass is the true hit (big slash). The team goes back to their places.</item>
/// </list>
/// Visual only: <c>hit</c> (called <see cref="FinaleHits"/> times) shows a damage number. The enemy's visuals are left
/// where the pull put them (the finale puts him back).
/// </summary>
public static partial class SkillFx
{
    public const int FinaleHits = 12;

    private static readonly Color FinaleBlue = new("3fa9ff");
    private static readonly Color FinaleRed = new("ff3b4b");
    private static readonly Color LumenCyan = new("4fd8ff");
    private static readonly string CopenFramesPath = Path.Join(MainFile.ResPath, "scenes", "copen_frames.tres");
    private static readonly string GunvoltFramesPath = Path.Join(MainFile.ResPath, "scenes", "gunvolt_frames.tres");

    /// <summary>One of the two for the finale: the creature's own visuals (the Tagged-In one), or a sprite of the other.</summary>
    private sealed class DuoBody
    {
        public required Node2D Node { get; init; }
        public AnimatedSprite2D? Sprite { get; init; }
        public Creature? Owner { get; init; }
        public required Vector2 Home { get; init; }

        public void Play(string anim)
        {
            if (Owner != null)
            {
                _ = CreatureCmd.TriggerAnim(Owner, anim, 0f);
                return;
            }
            if (Sprite != null && GodotObject.IsInstanceValid(Sprite) && Sprite.SpriteFrames?.HasAnimation(anim.ToLowerInvariant()) == true)
            {
                var sprite = Sprite;
                sprite.Play(anim.ToLowerInvariant());
                // Back to idle afterwards (the creature's own body isn't set up to do it by itself)
                sprite.GetTree().CreateTimer(0.7).Timeout += () =>
                {
                    if (GodotObject.IsInstanceValid(sprite) && sprite.Animation == anim.ToLowerInvariant() && sprite.SpriteFrames.HasAnimation("idle")) sprite.Play("idle");
                };
            }
        }

        public void Face(bool right, bool baseFlip)
        {
            if (Sprite != null && GodotObject.IsInstanceValid(Sprite)) Sprite.FlipH = right ? baseFlip : !baseFlip;
        }

        public void Move(Vector2 to, float seconds, Tween.TransitionType trans = Tween.TransitionType.Quad,
            Tween.EaseType ease = Tween.EaseType.InOut) =>
            TweenOn(Node)?.TweenProperty(Node, "global_position", to, seconds).SetTrans(trans).SetEase(ease);
    }

    /// <summary>
    /// The duo's visuals taken out of place for the finale: a player's (its HUD hidden), or ones spawned by the Shion mod
    /// for a duo who isn't in the party. Same members as <see cref="Mover"/>.
    /// </summary>
    private sealed class FinaleStage
    {
        public required NCreatureVisuals Visuals { get; init; }
        public NCreature? Node { get; init; }
        public required Vector2 Home { get; init; }
        public required Vector2 GlobalHome { get; init; }
        public AnimatedSprite2D? Body { get; init; }
        public required bool Flip { get; init; }

        public static FinaleStage Of(NCreatureVisuals visuals, NCreature? node) => new()
        {
            Visuals = visuals,
            Node = node,
            Home = visuals.Position,
            GlobalHome = visuals.GlobalPosition,
            Body = visuals.GetCurrentBody() as AnimatedSprite2D,
            Flip = (visuals.GetCurrentBody() as AnimatedSprite2D)?.FlipH ?? false,
        };

        public void Face(bool right)
        {
            if (Body != null && GodotObject.IsInstanceValid(Body)) Body.FlipH = right ? Flip : !Flip;
        }

        public void Restore()
        {
            if (GodotObject.IsInstanceValid(Visuals))
            {
                Visuals.Position = Home;
                Visuals.Visible = true;
                Visuals.Modulate = Colors.White;
            }
            Face(true);
            if (Node != null && GodotObject.IsInstanceValid(Node)) SetDuoHudVisible(Node, true);
        }
    }

    /// <summary>The other one (not Tagged-In), standing a step behind, invisible until shown.</summary>
    private static DuoBody? Partner(FinaleStage mover, DuoMember other)
    {
        var path = other == DuoMember.Gunvolt ? GunvoltFramesPath : CopenFramesPath;
        if (mover.Body is not { } body || Container is not { } container || !ResourceLoader.Exists(path)) return null;
        var sprite = new AnimatedSprite2D
        {
            SpriteFrames = (SpriteFrames)ResourceLoader.Load<SpriteFrames>(path).Duplicate(),
            TextureFilter = body.TextureFilter,
            Centered = body.Centered,
            Offset = body.Offset,
            Scale = body.Scale * mover.Visuals.GlobalScale,
            FlipH = body.FlipH,
            Modulate = new Color(1f, 1f, 1f, 0f),
        };
        if (sprite.SpriteFrames.HasAnimation("cast")) sprite.SpriteFrames.SetAnimationLoop("cast", false);
        if (sprite.SpriteFrames.HasAnimation("attack")) sprite.SpriteFrames.SetAnimationLoop("attack", false);
        sprite.AnimationFinished += () =>
        {
            if (GodotObject.IsInstanceValid(sprite) && sprite.Animation != "idle") sprite.Play("idle");
        };
        var holder = new Node2D();
        holder.AddChild(sprite);
        container.AddChild(holder);
        holder.GlobalPosition = mover.GlobalHome + new Vector2(-mover.Visuals.Bounds.GetGlobalRect().Size.X * 0.6f, 0f);
        sprite.Position = body.Position * mover.Visuals.GlobalScale;
        sprite.Play("idle");
        return new DuoBody { Node = holder, Sprite = sprite, Home = holder.GlobalPosition };
    }

    /// <summary>Lumen (her sprite and wings), floating up behind the duo, invisible until shown.</summary>
    private static Node2D? FinaleLumen(FinaleStage mover)
    {
        if (Container is not { } container) return null;
        var lumen = new Node2D { Modulate = new Color(1f, 1f, 1f, 0f) };
        lumen.AddChild(new Sprite2D
        {
            Texture = GvcUi.LoadTexture(GvcUi.Image("sprites", "lumen_wings.png")),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            FlipH = true,
            Scale = new Vector2(2.6f, 2.6f),
            Position = new Vector2(0f, -30f),
            Modulate = new Color(1, 1, 1, 0.7f),
        });
        lumen.AddChild(new Sprite2D
        {
            Texture = GvcUi.LoadTexture(GvcUi.Image("sprites", "lumen.png")),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            FlipH = true,
            Scale = new Vector2(2.6f, 2.6f),
        });
        container.AddChild(lumen);
        var own = mover.Visuals.Bounds.GetGlobalRect().Abs();
        lumen.GlobalPosition = new Vector2(own.GetCenter().X - own.Size.X * 0.2f, own.Position.Y - 80f);
        var bob = lumen.CreateTween().SetLoops();
        bob.TweenProperty(lumen, "position:y", lumen.Position.Y - 12f, 0.8f).SetTrans(Tween.TransitionType.Sine);
        bob.TweenProperty(lumen, "position:y", lumen.Position.Y, 0.8f).SetTrans(Tween.TransitionType.Sine);
        return lumen;
    }

    /// <summary>A ring of light growing from <paramref name="at"/> (Lumen's song).</summary>
    private static void SongWave(Vector2 at, Color color, float radius, float duration)
    {
        if (Container is not { } container) return;
        var ring = new Line2D { Width = 6f, DefaultColor = color, Closed = true };
        for (var i = 0; i < 40; i++) ring.AddPoint(Vector2.FromAngle(Mathf.Tau * i / 40f) * 20f);
        container.AddChild(ring);
        ring.GlobalPosition = at;
        var tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", Vector2.One * (radius / 20f), duration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(ring, "modulate:a", 0f, duration);
        tween.TweenProperty(ring, "width", 1.5f, duration);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }

    /// <summary>A player's duo (Tagged-In from their save; Lola is theirs).</summary>
    public static async Task<bool> FinalXShredder(Creature owner, Creature target, Func<Task> hit)
    {
        if (TestMode.IsOn || owner.Player is not { } player || !DuoSave.IsDuo(player)) return false;
        if (NodeOf(owner) is not { } node || !GodotObject.IsInstanceValid(node.Visuals)) return false;
        // Lola first: once the HUD is hidden, she can't be found
        var lola = LolaFx.Acquire(owner, LolaForm.Normal);
        SetDuoHudVisible(node, false);
        var played = await FinalXShredder(FinaleStage.Of(node.Visuals, node), owner, DuoSave.Active(player), lola, target, hit);
        LolaFx.Release(owner, lola);
        return played;
    }

    /// <summary>
    /// Duo visuals that aren't a player's (the Shion mod spawns them when the duo isn't in the party): the one shown is
    /// the Tagged-In one, and Lola is summoned for the occasion.
    /// </summary>
    public static async Task<bool> FinalXShredder(NCreatureVisuals visuals, Creature target, Func<Task> hit)
    {
        if (TestMode.IsOn || !GodotObject.IsInstanceValid(visuals) || Container is not { } container) return false;
        var body = visuals.GetCurrentBody() as AnimatedSprite2D;
        var framesPath = body?.SpriteFrames?.ResourcePath ?? "";
        // Its file name only: the whole path ("res://StsGunvoltCopen/...") has "gunvolt" in it for both of them
        var active = visuals.HasMeta(DuoVisuals.SpawnedBerserkMeta)
                     || Path.GetFileName(framesPath).Contains("gunvolt", StringComparison.OrdinalIgnoreCase)
            ? DuoMember.Gunvolt
            : DuoMember.Copen;
        LolaActor? lola = null;
        try
        {
            var bounds = visuals.Bounds.GetRect();
            var spot = visuals.ToGlobal(new Vector2(bounds.Position.X - 30f, bounds.Position.Y + 40f));
            lola = new LolaActor(container, LolaForm.Normal, spot, Math.Abs(visuals.GetGlobalTransform().Scale.X));
            lola.Face(true);
            lola.Teleport(appearing: true);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Finale: no Lola for the spawned duo: {e.Message}");
        }
        try
        {
            return await FinalXShredder(FinaleStage.Of(visuals, null), null, active, lola, target, hit);
        }
        finally
        {
            if (lola != null && lola.IsValid)
            {
                var gone = lola;
                gone.Teleport(appearing: false, then: gone.Free);
            }
        }
    }

    private static async Task<bool> FinalXShredder(FinaleStage mover, Creature? owner, DuoMember active, LolaActor? lola,
        Creature target, Func<Task> hit)
    {
        if (NodeOf(target) is not { } targetNode || !GodotObject.IsInstanceValid(targetNode.Visuals))
        {
            mover.Restore();
            return false;
        }
        var hits = 0;
        async Task Hit()
        {
            if (hits >= FinaleHits) return;
            hits++;
            await hit();
        }

        var partner = Partner(mover, active == DuoMember.Gunvolt ? DuoMember.Copen : DuoMember.Gunvolt);
        var self = new DuoBody { Node = mover.Visuals, Owner = owner, Sprite = owner == null ? mover.Body : null, Home = mover.GlobalHome };
        var gunvolt = active == DuoMember.Gunvolt ? self : partner;
        var copen = active == DuoMember.Copen ? self : partner;
        var baseFlip = mover.Body?.FlipH ?? false;
        var lumen = FinaleLumen(mover);
        var enemy = targetNode.Visuals;
        Vector2 EnemyCenter() => enemy.Bounds.GetGlobalRect().Abs().GetCenter();
        Tween? trail = null;
        try
        {
            // 1. The cut-in
            await CutinOverlay.PlayDuoFinale("Final X-Shredder");

            // 2. All four, together; then Copen and Gunvolt dash off the screen
            if (partner != null) TweenOn(partner.Node)?.TweenProperty(partner.Node, "modulate:a", 1f, 0.25f);
            if (lumen != null) TweenOn(lumen)?.TweenProperty(lumen, "modulate:a", 1f, 0.25f);
            await Cmd.Wait(0.7f);
            var own = mover.Visuals.Bounds.GetGlobalRect().Abs();
            var offLeft = -own.Size.X - 80f;
            mover.Face(false);
            partner?.Face(false, baseFlip);
            if (copen != null) CopenDash(copen == self ? mover.Body : copen.Sprite, copen.Owner);
            self.Move(new Vector2(offLeft - 40f, self.Home.Y), 0.3f, Tween.TransitionType.Quad, Tween.EaseType.In);
            partner?.Move(new Vector2(offLeft - 140f, partner.Home.Y), 0.3f, Tween.TransitionType.Quad, Tween.EaseType.In);
            await Cmd.Wait(0.32f);
            mover.Visuals.Visible = false;
            if (partner != null) partner.Node.Visible = false;
            if (copen != null) CopenDashEnd(copen == self ? mover.Body : copen.Sprite);

            // 3. Lumen sings: he's pulled to the center of the screen
            var middle = new Vector2(ScreenWidth * 0.55f, enemy.GlobalPosition.Y - ScreenHeight * 0.08f);
            for (var i = 0; i < 4; i++)
            {
                if (lumen != null) SongWave(lumen.GlobalPosition, LumenCyan, 900f, 1f);
                await Cmd.Wait(0.18f);
            }
            TweenOn(enemy)?.TweenProperty(enemy, "global_position", middle, 0.7f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            if (lumen != null) Glow(lumen.GlobalPosition, LumenCyan, 400f, 0.8f);
            await Cmd.Wait(0.75f);
            await Hit();

            // 4. Lola teleports around the screen, firing Neon Rays
            if (lola != null)
            {
                var spots = new[]
                {
                    new Vector2(0.15f, 0.25f), new Vector2(0.85f, 0.2f), new Vector2(0.3f, 0.65f), new Vector2(0.8f, 0.6f),
                };
                // She may have been hidden with the duo's HUD: shown for her teleports (a flash where she leaves and lands)
                lola.Holder.Visible = true;
                lola.Holder.ZIndex = Math.Max(lola.Holder.ZIndex, 30);
                foreach (var spot in spots)
                {
                    var at = new Vector2(ScreenWidth * spot.X, ScreenHeight * spot.Y);
                    Glow(lola.Position, NeonBlue, 180f, 0.3f);
                    lola.Teleport(appearing: false);
                    await Cmd.Wait(0.22f);
                    lola.StopMoving();
                    lola.Holder.GlobalPosition = at;
                    lola.Holder.Visible = true;
                    lola.Face(EnemyCenter().X > at.X);
                    Glow(at, NeonBlue, 220f, 0.35f);
                    lola.Teleport(appearing: true);
                    await Cmd.Wait(0.2f);
                    var center = EnemyCenter();
                    Beam(lola.Position, center, NeonBlue, 14f, 0.06f, 0.12f);
                    Glow(lola.Position, NeonBlue, 120f, 0.3f);
                    Glow(center, NeonBlue, 220f, 0.35f);
                    lola.Recoil(10f, 0.1f);
                    await Hit();
                    await Cmd.Wait(0.12f);
                }
                lola.Teleport(appearing: false);
                await Cmd.Wait(0.2f);
            }
            else
            {
                for (var i = 0; i < 4; i++) await Hit();
            }

            // 5. Gunvolt appears below him and casts
            var bounds = enemy.Bounds.GetGlobalRect().Abs();
            if (gunvolt != null)
            {
                gunvolt.Node.GlobalPosition = new Vector2(bounds.GetCenter().X - bounds.Size.X * 0.05f, Math.Min(ScreenHeight - 10f, bounds.End.Y + own.Size.Y * 0.55f));
                gunvolt.Node.Visible = true;
                gunvolt.Node.Modulate = Colors.White;
                if (gunvolt == self) mover.Face(true);
                else gunvolt.Face(true, baseFlip);
                Glow(gunvolt.Node.GlobalPosition, FinaleBlue, 300f, 0.4f);
                await Cmd.Wait(0.15f);
                gunvolt.Play("Cast");
            }
            await Cmd.Wait(0.3f);
            // Giant Voltaic Chains from every direction, off screen
            var chains = new List<AnimatedSprite2D>();
            var heart = EnemyCenter();
            var reach = new Vector2(ScreenWidth, ScreenHeight).Length();
            for (var i = 0; i < 8; i++)
            {
                var angle = Mathf.Tau * i / 8f + 0.2f;
                var mid = heart + Vector2.FromAngle(angle) * reach * 0.5f;
                if (Spawn("voltaic_chain", mid, 10f, loop: true, 1f) is not { } chain) continue;
                chain.Rotation = angle;
                var length = reach / Strips["voltaic_chain"].Width;
                chain.Scale = new Vector2(length, 2.2f);
                chain.GlobalPosition = heart + Vector2.FromAngle(angle) * reach * 1.5f;
                chain.CreateTween().TweenProperty(chain, "global_position", mid, 0.22f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
                chains.Add(chain);
                await Cmd.Wait(0.04f);
            }
            await Cmd.Wait(0.25f);
            foreach (var chain in chains.Where(GodotObject.IsInstanceValid))
            {
                if (Spawn("voltaic_chain_lit", chain.GlobalPosition, 12f, loop: true, 1f) is { } lit)
                {
                    lit.Rotation = chain.Rotation;
                    lit.Scale = chain.Scale;
                    FadeOutAndFree(lit, 1.6f, 0.3f);
                }
            }
            Spawn("voltaic_bolt", heart, 14f, loop: false, 1.6f);
            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Normal);
            await Hit();
            // A giant ring of Astraspheres, in and out of him 3 times, then out
            var orbs = new List<AnimatedSprite2D>();
            const int ringCount = 9;
            for (var i = 0; i < ringCount; i++)
            {
                if (Spawn("astrasphere_orb", heart, 12f, loop: true, 0.9f) is { } orb) orbs.Add(orb);
            }
            var radius = Math.Max(bounds.Size.X, bounds.Size.Y) * 1.1f;
            const float ringTime = 2.4f;
            for (var i = 0; i < orbs.Count; i++)
            {
                var orb = orbs[i];
                var start = Mathf.Tau * i / orbs.Count;
                var tween = orb.CreateTween();
                tween.TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(orb)) return;
                    // 3 times in and out (cos: out → in → out)
                    var r = radius * (0.12f + 0.88f * Mathf.Abs(Mathf.Cos(t * Mathf.Pi * 3f)));
                    orb.GlobalPosition = heart + Vector2.FromAngle(start + t * Mathf.Tau * 2f) * r;
                }), 0f, 1f, ringTime);
                var outAt = heart + Vector2.FromAngle(start + Mathf.Tau * 2f) * reach;
                tween.TweenProperty(orb, "global_position", outAt, 0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                tween.TweenCallback(Callable.From(orb.QueueFree));
            }
            for (var i = 0; i < 3; i++)
            {
                // In the middle of each "in"
                await Cmd.Wait(ringTime / 3f * (i == 0 ? 0.5f : 1f));
                Spawn("astrasphere_hit", heart, 20f, loop: false, 3f);
                await Hit();
            }
            await Cmd.Wait(ringTime / 6f + 0.35f);
            foreach (var chain in chains.Where(GodotObject.IsInstanceValid)) FadeOutAndFree(chain, 0f, 0.25f);
            if (gunvolt != null) gunvolt.Node.Visible = false;

            // 6. Copen and Lola: their Colossal Maelstrom. Lola's Darkness Trigger, then they tear through him from both
            // sides, again and again, faster, leaving afterimages; the last pass is the true hit
            bounds = enemy.Bounds.GetGlobalRect().Abs();
            var lineY = bounds.End.Y - 10f;
            var copenFrom = new Vector2(offLeft, lineY);
            var copenTo = new Vector2(ScreenWidth - offLeft, lineY);
            if (lola != null)
            {
                lola.StopMoving();
                lola.SetForm(LolaForm.Normal, flash: false);
                lola.Holder.GlobalPosition = new Vector2(ScreenWidth * 0.5f, ScreenHeight * 0.22f);
                lola.Holder.Visible = true;
                lola.Face(false);
                lola.Teleport(appearing: true);
                await Cmd.Wait(0.2f);
                lola.SetForm(LolaForm.Darkness, flash: true);
                await Cmd.Wait(0.45f);
                lola.Glide(new Vector2(lola.Position.X, -lola.HalfHeight * 2f - 60f), 0.3f, Tween.TransitionType.Quad, Tween.EaseType.In);
                await Cmd.Wait(0.3f);
            }
            var lolaY = bounds.GetCenter().Y;
            var lolaFrom = new Vector2(ScreenWidth + (lola?.HalfWidth ?? 0f) + 60f, lolaY);
            var lolaTo = new Vector2(-(lola?.HalfWidth ?? 0f) - 60f, lolaY);
            var sources = new List<(AnimatedSprite2D, Color)>();
            if ((copen == self ? mover.Body : copen?.Sprite) is { } copenSprite) sources.Add((copenSprite, CopenTrail));
            if (lola != null) sources.Add((lola.Sprite, DarknessTrail));
            trail = TrailAfterimages(sources, 0.025f);
            if (copen != null)
            {
                copen.Node.Visible = true;
                copen.Node.Modulate = Colors.White;
            }
            for (var i = 0; i < MaelstromPasses; i++)
            {
                // Every other pass the other way round
                var forward = i % 2 == 0;
                var pass = Math.Max(0.09f, 0.16f - i * 0.015f);
                if (copen != null)
                {
                    CopenDash(copen == self ? mover.Body : copen.Sprite, copen.Owner);
                    if (copen == self) mover.Face(forward);
                    else copen.Face(forward, baseFlip);
                    copen.Node.GlobalPosition = forward ? copenFrom : copenTo;
                    copen.Move(forward ? copenTo : copenFrom, pass, Tween.TransitionType.Linear);
                }
                if (lola != null)
                {
                    lola.Face(!forward);
                    lola.Holder.GlobalPosition = forward ? lolaFrom : lolaTo;
                    lola.Glide(forward ? lolaTo : lolaFrom, pass, Tween.TransitionType.Linear);
                }
                await Cmd.Wait(pass * 0.5f);
                if (NCombatRoom.Instance?.CombatVfxContainer is { } container)
                {
                    var at = EnemyCenter() + new Vector2(VisualRng.Next(-50, 50), VisualRng.Next(-60, 60));
                    VfxCmd.PlayVfx(at, "vfx/vfx_attack_slash", container);
                }
                if (i is 1 or 3) await Hit();
                else _ = CreatureCmd.TriggerAnim(target, "Hit", 0f);
                await Cmd.Wait(pass * 0.5f + 0.03f);
            }

            // The true hit: both meet on him
            var meet = EnemyCenter();
            if (copen != null)
            {
                if (copen == self) mover.Face(true);
                else copen.Face(true, baseFlip);
                copen.Node.GlobalPosition = copenFrom;
                copen.Move(new Vector2(bounds.Position.X - own.Size.X * 0.5f - 20f, lineY), 0.14f, Tween.TransitionType.Quad, Tween.EaseType.Out);
            }
            if (lola != null)
            {
                lola.Face(false);
                lola.Holder.GlobalPosition = lolaFrom;
                lola.Glide(new Vector2(bounds.End.X + lola.HalfWidth, meet.Y), 0.14f, Tween.TransitionType.Quad, Tween.EaseType.Out);
            }
            await Cmd.Wait(0.14f);
            if (copen != null)
            {
                CopenDashEnd(copen == self ? mover.Body : copen.Sprite);
                copen.Play("Attack");
            }
            trail?.Kill();
            trail = null;
            if (Container is { } fx)
            {
                if (NBigSlashVfx.Create(meet, facingRight: true, MaelstromSlash) is { } slash) fx.AddChild(slash);
                if (NBigSlashImpactVfx.Create(meet, 0f, MaelstromSlash) is { } impact) fx.AddChild(impact);
            }
            NCombatRoom.Instance?.RadialBlur(VfxPosition.Right);
            NGame.Instance?.DoHitStop(ShakeStrength.Strong, ShakeDuration.Normal);
            await Hit();
            await Cmd.Wait(0.35f);
            while (hits < FinaleHits) await Hit();

            // Everyone back to their places
            if (copen != null)
            {
                if (copen == self) mover.Face(false);
                else copen.Face(false, baseFlip);
            }
            if (lola != null)
            {
                lola.SetForm(LolaForm.Normal, flash: true);
            }
            self.Node.Visible = true;
            self.Node.Modulate = Colors.White;
            self.Move(self.Home, 0.35f);
            if (partner != null)
            {
                partner.Node.Visible = true;
                partner.Move(partner.Home, 0.35f);
            }
            await Cmd.Wait(0.4f);
            mover.Face(true);
            partner?.Face(true, baseFlip);
            await Cmd.Wait(0.2f);
        }
        finally
        {
            trail?.Kill();
            mover.Restore();
            if (partner != null) FadeOutAndFree(partner.Node, 0f, 0.25f);
            if (lumen != null) FadeOutAndFree(lumen, 0f, 0.25f);
        }
        return true;
    }

    /// <summary>An impact frame: the screen black, everything else white, for a split second.</summary>
    private static void ImpactFrame(float duration)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        var layer = new CanvasLayer { Layer = 80 };
        var size = tree.Root.GetVisibleRect().Size;
        var black = GvcUi.Rect(Colors.Black, Vector2.Zero, size);
        black.MouseFilter = Control.MouseFilterEnum.Ignore;
        layer.AddChild(black);
        // A white slash across, where they crossed
        var slash = GvcUi.Rect(Colors.White, new Vector2(-200f, size.Y * 0.5f - 18f), new Vector2(size.X + 400f, 36f));
        slash.MouseFilter = Control.MouseFilterEnum.Ignore;
        slash.Rotation = -0.12f;
        layer.AddChild(slash);
        tree.Root.AddChild(layer);
        var tween = black.CreateTween();
        tween.TweenInterval(duration);
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }
}
