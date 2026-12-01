using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// The cards of the active Image Pulses (<see cref="ImagePulseCard"/>), out of the way but still in combat: they stay
/// registered with the combat, so moving them back to the Discard Pile is a normal move, and each combat starts with
/// a new, empty pile. Shown with the button by the duo (<see cref="ImagePulsePileButton"/>).
/// </summary>
public class ImagePulsePile() : CustomPile(ImagePulse)
{
    [CustomEnum]
    public static PileType ImagePulse;

    /// <summary>The player's pile in the current combat (null out of combat).</summary>
    public static CardPile? For(Player player) => CustomPiles.GetCustomPile(player.PlayerCombatState, ImagePulse);

    public override bool CardShouldBeVisible(CardModel card) => false;

    /// <summary>Cards fly into the button (or the duo, if it isn't there).</summary>
    public override Vector2 GetTargetPosition(CardModel model, Vector2 size)
    {
        if (ImagePulsePileButton.ScreenCenter(model.Owner) is { } button) return button;
        if (NCombatRoom.Instance?.GetCreatureNode(model.Owner.Creature) is { } node)
            return node.GetGlobalTransformWithCanvas().Origin;
        return Vector2.Zero;
    }
}
