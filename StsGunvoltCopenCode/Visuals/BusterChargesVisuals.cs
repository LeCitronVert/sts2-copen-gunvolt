using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>Attaches <see cref="BusterChargesVisuals"/> to every card node.</summary>
[HarmonyPatch(typeof(NCard), nameof(NCard._Ready))]
public static class BusterChargesVisualsPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        try
        {
            BusterChargesVisuals.Attach(__instance);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Buster charges visuals failed: {e}");
        }
    }
}

/// <summary>
/// A blue number right of the energy cost of a <see cref="VoltaicBuster"/> in combat: its current charges.
/// Card nodes are pooled and reused for other cards, so the label follows whatever card the node shows. Visual only,
/// polled every frame.
/// </summary>
public static class BusterChargesVisuals
{
    private static readonly Color Blue = new("3ec8ff");
    private const string NodeName = "GvcBusterCharges";

    public static void Attach(NCard card)
    {
        if (card.GetNodeOrNull<TextureRect>("%EnergyIcon") is not { } icon || icon.GetNodeOrNull(NodeName) != null) return;
        var energyLabel = card.GetNodeOrNull<Label>("%EnergyLabel");

        var font = energyLabel?.GetThemeFont("font");
        var size = Math.Max(16, (int)((energyLabel?.GetThemeFontSize("font_size") ?? 40) * 0.6f));
        var label = GvcUi.MakeLabel(size, Blue, font, 8, Blue.Darkened(0.75f));
        label.Name = NodeName;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Visible = false;
        icon.AddChild(label);

        var shown = -1;

        void Update()
        {
            if (!GodotObject.IsInstanceValid(label) || !GodotObject.IsInstanceValid(card)) return;
            if (card.Model is not VoltaicBuster { CombatState: not null } buster || card.Visibility != ModelVisibility.Visible
                || !icon.IsVisibleInTree())
            {
                label.Visible = false;
                return;
            }

            var charges = buster.Charges;
            if (charges != shown || !label.Visible)
            {
                shown = charges;
                label.Text = charges.ToString();
                label.Size = label.GetMinimumSize();
                // Just right of the energy orb, level with its number
                label.Position = new Vector2(icon.Size.X * 0.82f, icon.Size.Y * 0.5f - label.Size.Y / 2f);
            }
            label.Visible = true;
        }

        // Pooled card nodes leave and re-enter the tree
        SceneTree? tree = null;
        void Subscribe()
        {
            tree = label.GetTree();
            tree.ProcessFrame += Update;
        }
        label.TreeEntered += Subscribe;
        label.TreeExiting += () => { if (tree != null) tree.ProcessFrame -= Update; tree = null; };
        if (label.IsInsideTree()) Subscribe();
    }
}
