using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// A little notice above Copen or Gunvolt ("LV+!!!" for the Lv. cards, "OVRSG UP!" for Mighty GV), in the Kudos
/// credits' slanted font and the character's colour, for <see cref="Duration"/> s. Only if that character is on screen:
/// the Tagged-In one in combat, either of them at the merchant or the rest site. Visual only.
/// </summary>
public static class LevelUpNotice
{
    private const float Duration = 0.5f;

    private static readonly string CopenFrames = Path.Join(MainFile.ResPath, "scenes", "copen_frames.tres");
    private static readonly string GunvoltFrames = Path.Join(MainFile.ResPath, "scenes", "gunvolt_frames.tres");

    public static void LevelUp(Player player, DuoMember member) => Show(player, member, "LV+!!!");

    public static void OversurgeUp(Player player) => Show(player, DuoMember.Gunvolt, "OVRSG UP!");

    private static void Show(Player player, DuoMember member, string text)
    {
        try
        {
            if (!DuoSave.IsDuo(player) || FindSprite(player, member) is not { } sprite) return;
            var color = member == DuoMember.Copen ? KudosDisplay.CopenAccent : KudosDisplay.GunvoltAccent;

            // Its own layer above the sprite's parent (whatever scale that has), on the sprite's canvas
            var root = new Node2D { TopLevel = true, ZIndex = 20, Name = "GvcLevelUpNotice" };
            var label = GvcUi.MakeLabel(26, Colors.White, GvcUi.SlantedBoldFont(), 8, color.Darkened(0.55f));
            label.AddThemeConstantOverride("shadow_outline_size", 14);
            label.AddThemeColorOverride("font_shadow_color", new Color(color, 0.6f));
            label.AddThemeConstantOverride("shadow_offset_x", 0);
            label.AddThemeConstantOverride("shadow_offset_y", 0);
            label.AddThemeColorOverride("font_color", color.Lightened(0.35f));
            label.Text = text;
            label.Size = new Vector2(220f, 36f);
            label.Position = new Vector2(-110f, -18f);
            label.PivotOffset = label.Size / 2f;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            root.AddChild(label);
            (sprite.GetParent() ?? sprite).AddChild(root);
            root.GlobalPosition = HeadTop(sprite) - new Vector2(0f, 24f);

            label.Scale = Vector2.One * 0.4f;
            label.Modulate = new Color(1.8f, 1.8f, 1.8f, 0f);
            var tween = root.CreateTween().SetParallel();
            tween.TweenProperty(label, "scale", Vector2.One, 0.12f).SetTrans(Tween.TransitionType.Back)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(label, "modulate", Colors.White, 0.12f);
            tween.TweenProperty(root, "global_position:y", root.GlobalPosition.Y - 28f, Duration)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(label, "modulate:a", 0f, 0.15f).SetDelay(Duration - 0.15f);
            tween.Chain().TweenCallback(Callable.From(root.QueueFree));
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Level up notice failed: {e}");
        }
    }

    /// <summary>The top centre of the sprite's current frame, on its canvas.</summary>
    private static Vector2 HeadTop(AnimatedSprite2D sprite)
    {
        var texture = sprite.SpriteFrames?.GetFrameTexture(sprite.Animation, sprite.Frame);
        var size = texture?.GetSize() ?? new Vector2(54f, 90f);
        var local = sprite.Centered ? new Vector2(0f, -size.Y / 2f) : new Vector2(size.X / 2f, 0f);
        return sprite.GetGlobalTransform() * (local + sprite.Offset);
    }

    /// <summary>
    /// The character's sprite on screen: in combat the duo's body if <paramref name="member"/> is Tagged-In; out of
    /// combat (merchant, rest site), the local player's scene showing them.
    /// </summary>
    private static AnimatedSprite2D? FindSprite(Player player, DuoMember member)
    {
        var path = member == DuoMember.Copen ? CopenFrames : GunvoltFrames;
        if (NCombatRoom.Instance is { } room)
        {
            if (DuoSave.Active(player) != member || room.GetCreatureNode(player.Creature) is not { } node) return null;
            return node.Visuals.GetCurrentBody() is AnimatedSprite2D body && body.IsVisibleInTree()
                                                                          && body.SpriteFrames?.ResourcePath == path
                ? body
                : null;
        }
        if (!LocalContext.IsMe(player) || Engine.GetMainLoop() is not SceneTree tree) return null;
        return Find(tree.Root, path);
    }

    private static AnimatedSprite2D? Find(Node node, string path)
    {
        if (node is AnimatedSprite2D sprite && sprite.SpriteFrames?.ResourcePath == path && sprite.IsVisibleInTree())
            return sprite;
        foreach (var child in node.GetChildren())
        {
            if (Find(child, path) is { } found) return found;
        }
        return null;
    }
}
