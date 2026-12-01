using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>Attaches <see cref="EnemyMarkVisuals"/> to every enemy creature node.</summary>
[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
public static class EnemyMarkVisualsPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCreature __instance)
    {
        if (NCombatRoom.Instance == null || __instance.Entity is not { IsEnemy: true }) return;
        try
        {
            EnemyMarkVisuals.Attach(__instance);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Enemy mark visuals failed: {e}");
        }
    }
}

/// <summary>
/// Marks on the enemies, while a duo is in the combat (visual only, polled every frame from the powers):
/// <list type="bullet">
/// <item>Razor Sliced: three squares right under the enemy's powers list (like the duo's EP bar, they move down as
/// rows of powers are added), one filled in red per stack (empty at 0).</item>
/// <item>Tag: Gunvolt's spinning lock-on reticle over the enemy: blue for 1 Tag, yellow for 2, red for 3. It pops in
/// when a Tag is added and fades out when the last one goes.</item>
/// </list>
/// </summary>
public static class EnemyMarkVisuals
{
    private static readonly Color TagOne = new("3aa0ff");
    private static readonly Color TagTwo = new("ffd84a");
    private static readonly Color TagThree = new("ff4a4a");
    private static readonly Color RazorFill = new("ff2a3a");
    private static readonly Color RazorEmpty = new(0.1f, 0.1f, 0.15f, 0.85f);
    private static readonly Color Outline = new(0f, 0f, 0f, 0.9f);

    // Razor squares (px) and their gap under the powers list
    private const float SquareWidth = 16f;
    private const float SquareHeight = 12f;
    private const float SquareGap = 5f;
    private const float SquaresUnderPowers = 8f;

    // Reticle size from the hitbox, and spin speeds (radians / s)
    private const float ReticleMinRadius = 60f;
    private const float ReticleMaxRadius = 150f;
    private const float OuterSpin = 1.4f;
    private const float InnerSpin = -2.2f;

    public static void Attach(NCreature node)
    {
        if (node.GetNodeOrNull("GvcEnemyMarks") != null) return;
        var creature = node.Entity;

        var root = new Node2D { Name = "GvcEnemyMarks", ZIndex = 1 };
        node.AddChild(root);

        // ── Tag reticle ──
        var reticle = new Node2D { Name = "TagReticle", Visible = false };
        var outer = new Node2D { Name = "Outer" };
        var inner = new Node2D { Name = "Inner" };
        var glow = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        outer.Material = glow;
        inner.Material = glow;
        reticle.AddChild(outer);
        reticle.AddChild(inner);
        root.AddChild(reticle);

        var tagColor = TagOne;
        var radius = ReticleMinRadius;
        outer.Draw += () => DrawOuter(outer, radius, tagColor);
        inner.Draw += () => DrawInner(inner, radius, tagColor);

        // ── Razor squares ──
        var stateDisplay = node.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar");
        var powerContainer = stateDisplay?.GetNodeOrNull<Control>("%PowerContainer");
        var squares = new Node2D { Name = "RazorSquares", Visible = false };
        root.AddChild(squares);
        var razor = 0;
        squares.Draw += () => DrawSquares(squares, razor);

        var lastTags = 0;
        var lastRadius = 0f;
        Tween? tagTween = null;

        void Update()
        {
            if (!GodotObject.IsInstanceValid(root) || !GodotObject.IsInstanceValid(node)) return;
            var show = creature.IsAlive && DuoInCombat(creature);
            if (!show)
            {
                squares.Visible = false;
                if (reticle.Visible && lastTags > 0) FadeOut();
                lastTags = 0;
                return;
            }

            // Where the hitbox is now, in our local space (it moves with the bounds: flying, growing...)
            var hitbox = node.Hitbox;
            var toLocal = root.GetGlobalTransform().AffineInverse();
            var topLeft = toLocal * hitbox.GlobalPosition;
            var size = hitbox.Size * hitbox.GetGlobalTransform().Scale / root.GetGlobalTransform().Scale;
            var center = topLeft + size * 0.5f;

            // Razor Sliced
            var newRazor = Math.Clamp(creature.GetPower<RazorSlicedPower>()?.Amount ?? 0, 0, RazorSlicedPower.StacksPerVulnerable);
            PlaceSquares(squares, stateDisplay, powerContainer, topLeft, size);
            if (newRazor != razor)
            {
                razor = newRazor;
                squares.QueueRedraw();
            }

            // Tag
            var tags = Math.Clamp(creature.GetPower<TagPower>()?.Amount ?? 0, 0, TagPower.MaxTags);
            reticle.Position = center;
            var newRadius = Math.Clamp(Math.Min(size.X, size.Y) * 0.5f, ReticleMinRadius, ReticleMaxRadius);
            if (!Mathf.IsEqualApprox(newRadius, lastRadius))
            {
                lastRadius = radius = newRadius;
                outer.QueueRedraw();
                inner.QueueRedraw();
            }
            if (tags != lastTags)
            {
                if (tags > 0)
                {
                    tagColor = tags switch { 1 => TagOne, 2 => TagTwo, _ => TagThree };
                    outer.QueueRedraw();
                    inner.QueueRedraw();
                    if (tags > lastTags) PopIn();
                }
                else FadeOut();
                lastTags = tags;
            }

            var delta = (float)node.GetProcessDeltaTime();
            outer.Rotation = Mathf.Wrap(outer.Rotation + OuterSpin * delta, 0f, Mathf.Tau);
            inner.Rotation = Mathf.Wrap(inner.Rotation + InnerSpin * delta, 0f, Mathf.Tau);
        }

        // A new Tag: the reticle snaps in from bigger and brighter
        void PopIn()
        {
            tagTween?.Kill();
            reticle.Visible = true;
            reticle.Scale = Vector2.One * 1.35f;
            reticle.Modulate = new Color(2.2f, 2.2f, 2.2f, 0.3f);
            tagTween = reticle.CreateTween().SetParallel();
            tagTween.TweenProperty(reticle, "scale", Vector2.One, 0.22)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tagTween.TweenProperty(reticle, "modulate", Colors.White, 0.3);
        }

        // Last Tag gone: it shrinks and fades
        void FadeOut()
        {
            tagTween?.Kill();
            tagTween = reticle.CreateTween().SetParallel();
            tagTween.TweenProperty(reticle, "scale", Vector2.One * 0.6f, 0.25)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tagTween.TweenProperty(reticle, "modulate:a", 0f, 0.25);
            tagTween.Chain().TweenCallback(Callable.From(() => reticle.Visible = false));
        }

        var tree = node.GetTree();
        tree.ProcessFrame += Update;
        root.TreeExiting += () => tree.ProcessFrame -= Update;
    }

    /// <summary>
    /// Right under the last row of powers (they're laid out in rows under the health bar), shown with the health bar.
    /// Falls back to under the feet if the state display isn't found.
    /// </summary>
    private static void PlaceSquares(Node2D squares, NCreatureStateDisplay? stateDisplay, Control? powerContainer,
        Vector2 hitboxTopLeft, Vector2 hitboxSize)
    {
        if (stateDisplay == null || powerContainer == null
            || !GodotObject.IsInstanceValid(stateDisplay) || !GodotObject.IsInstanceValid(powerContainer))
        {
            squares.Visible = true;
            squares.Position = new Vector2(hitboxTopLeft.X + hitboxSize.X * 0.5f - SquaresWidth / 2f,
                hitboxTopLeft.Y + hitboxSize.Y + 60f);
            return;
        }

        squares.Visible = stateDisplay.IsVisibleInTree();
        var rowsBottom = 0f;
        foreach (var child in powerContainer.GetChildren())
        {
            if (child is not Control power || power.IsQueuedForDeletion() || !power.Visible) continue;
            rowsBottom = Math.Max(rowsBottom, power.Position.Y + power.Size.Y);
        }
        squares.GlobalPosition = powerContainer.GlobalPosition + new Vector2(0f, rowsBottom + SquaresUnderPowers);
        squares.Modulate = stateDisplay.Modulate;
    }

    private const float SquaresWidth =
        RazorSlicedPower.StacksPerVulnerable * SquareWidth + (RazorSlicedPower.StacksPerVulnerable - 1) * SquareGap;

    private static bool DuoInCombat(Creature creature) =>
        creature.CombatState?.Players.Any(DuoSave.IsDuo) ?? false;

    /// <summary>The outer ring: three thick arcs with gaps, a thin full circle just inside, and tick marks.</summary>
    private static void DrawOuter(Node2D canvas, float radius, Color color)
    {
        var soft = color with { A = 0.18f };
        var line = color with { A = 0.85f };
        canvas.DrawCircle(Vector2.Zero, radius * 0.96f, soft with { A = 0.08f });

        for (var i = 0; i < 3; i++)
        {
            var start = i * Mathf.Tau / 3f;
            canvas.DrawArc(Vector2.Zero, radius, start, start + Mathf.DegToRad(95f), 32, line, 7f, true);
            // Glow under the thick arcs
            canvas.DrawArc(Vector2.Zero, radius, start, start + Mathf.DegToRad(95f), 32, soft, 16f, true);
        }
        canvas.DrawArc(Vector2.Zero, radius * 0.88f, 0f, Mathf.Tau, 64, color with { A = 0.6f }, 2f, true);

        // Ticks just outside, in the gaps
        for (var i = 0; i < 3; i++)
        {
            var angle = i * Mathf.Tau / 3f + Mathf.DegToRad(107.5f);
            var dir = Vector2.FromAngle(angle);
            canvas.DrawLine(dir * radius * 0.94f, dir * radius * 1.12f, line, 3f, true);
        }
    }

    /// <summary>The inner ring, spinning the other way: four short thick arcs.</summary>
    private static void DrawInner(Node2D canvas, float radius, Color color)
    {
        var line = color with { A = 0.75f };
        var r = radius * 0.72f;
        for (var i = 0; i < 4; i++)
        {
            var start = i * Mathf.Tau / 4f;
            canvas.DrawArc(Vector2.Zero, r, start, start + Mathf.DegToRad(40f), 16, line, 5f, true);
        }
    }

    /// <summary>Three squares from the canvas origin (top left), the first <paramref name="filled"/> red.</summary>
    private static void DrawSquares(Node2D canvas, int filled)
    {
        for (var i = 0; i < RazorSlicedPower.StacksPerVulnerable; i++)
        {
            var rect = new Rect2(2f + i * (SquareWidth + SquareGap), 2f, SquareWidth, SquareHeight);
            canvas.DrawRect(rect.Grow(2f), Outline);
            canvas.DrawRect(rect, i < filled ? RazorFill : RazorEmpty);
            if (i < filled) canvas.DrawRect(new Rect2(rect.Position, new Vector2(rect.Size.X, 3f)), RazorFill.Lightened(0.45f));
        }
    }
}
