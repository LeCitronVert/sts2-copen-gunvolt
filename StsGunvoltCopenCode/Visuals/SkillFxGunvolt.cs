using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>Gunvolt's short card effects (fire and forget: the cards don't wait for them). Visual only.</summary>
public static partial class SkillFx
{
    private static readonly Color FlashfieldTint = new(0.55f, 0.85f, 1.7f);
    private static readonly Color GalvanicGreen = new(0.35f, 1f, 0.45f);
    private static readonly Color GalvanicTint = new(0.75f, 1.5f, 0.8f);

    /// <summary>
    /// Flashfield: an electric bubble around him (Gunvolt's sheet's first three sprites, layered: field, rim, outline),
    /// and he's tinted blue with light. All gone after <see cref="FlashfieldTime"/> s.
    /// </summary>
    public static void Flashfield(Creature owner)
    {
        try
        {
            if (Container is not { } container || NodeOf(owner) is not { } node) return;
            var bounds = node.Visuals.Bounds.GetGlobalRect().Abs();
            var diameter = Math.Max(bounds.Size.X, bounds.Size.Y) * 1.25f;

            var bubble = new Node2D { Name = "GvcFlashfield", ZIndex = 9 };
            // Field (soft, see-through), rim, then the thin outline slowly turning
            foreach (var (index, alpha) in new[] { (2, 0.45f), (1, 0.9f), (3, 1f) })
            {
                if (GvcUi.LoadTexture(GvcUi.Image("fx", $"flashfield_{index}.png")) is not { } texture) continue;
                var layer = new Sprite2D
                {
                    Name = $"Layer{index}",
                    Texture = texture,
                    Material = Additive,
                    Modulate = new Color(1f, 1f, 1f, alpha),
                    Scale = Vector2.One * diameter / texture.GetWidth(),
                };
                bubble.AddChild(layer);
                if (index == 3) layer.CreateTween().TweenProperty(layer, "rotation", Mathf.Pi * 0.5f, FlashfieldTime);
            }
            container.AddChild(bubble);
            bubble.GlobalPosition = bounds.GetCenter();

            bubble.Scale = Vector2.One * 0.6f;
            var tween = bubble.CreateTween();
            tween.TweenProperty(bubble, "scale", Vector2.One, 0.15f).SetTrans(Tween.TransitionType.Back)
                .SetEase(Tween.EaseType.Out);
            tween.TweenInterval(FlashfieldTime - 0.15f - 0.25f);
            tween.TweenProperty(bubble, "modulate:a", 0f, 0.25f);
            tween.TweenCallback(Callable.From(bubble.QueueFree));

            TintFlash(owner, FlashfieldTint, 0.08f, FlashfieldTime - 0.08f);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Flashfield visuals failed: {e}");
        }
    }

    private const float FlashfieldTime = 0.7f;

    /// <summary>Galvanic Patch: a green aura swells out of him twice, and he glows green for a moment.</summary>
    public static void GalvanicPatch(Creature owner)
    {
        try
        {
            if (ScreenBounds(owner) is not { } bounds) return;
            var size = Math.Max(bounds.Size.X, bounds.Size.Y) * 1.8f;
            Glow(bounds.GetCenter(), GalvanicGreen, size, 0.7f);
            Container?.GetTree().CreateTimer(0.25).Connect(SceneTreeTimer.SignalName.Timeout,
                Callable.From(() => Glow(bounds.GetCenter(), GalvanicGreen, size * 1.3f, 0.7f)));
            TintFlash(owner, GalvanicTint, 0.12f, 0.8f);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Galvanic Patch visuals failed: {e}");
        }
    }
}
