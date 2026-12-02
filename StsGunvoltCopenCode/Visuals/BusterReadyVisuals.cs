using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>Attaches <see cref="BusterReadyVisuals"/> to every enemy creature node.</summary>
[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
public static class BusterReadyVisualsPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCreature __instance)
    {
        if (NCombatRoom.Instance == null || __instance.Entity is not { IsEnemy: true }) return;
        try
        {
            BusterReadyVisuals.Attach(__instance);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Buster ready visuals failed: {e}");
        }
    }
}

/// <summary>
/// "&gt;BUSTER READY&lt;" above an enemy's intents while a copy of <see cref="VoltaicBuster"/> among the local
/// player's cards in the fight (any pile) could kill it. Blue, in the Kudos log's font. Follows the intents' position,
/// visibility and fade. Visual only, polled every frame.
/// </summary>
public static class BusterReadyVisuals
{
    private static readonly Color Blue = new("3ec8ff");
    private const int FontSize = 18;
    private const float GapAboveIntents = 4f;

    public static void Attach(NCreature node)
    {
        if (node.GetNodeOrNull("GvcBusterReady") != null) return;
        var creature = node.Entity;

        var label = GvcUi.MakeLabel(FontSize, Blue, GvcUi.SlantedBoldFont(), 5, Blue.Darkened(0.7f));
        label.Name = "GvcBusterReady";
        label.Text = ">BUSTER READY<";
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Bottom;
        label.Visible = false;
        label.ZIndex = 2;
        node.AddChild(label);

        var time = 0f;

        void Update()
        {
            if (!GodotObject.IsInstanceValid(label) || !GodotObject.IsInstanceValid(node)) return;
            var intents = node.IntentContainer;
            if (intents == null || !GodotObject.IsInstanceValid(intents) || !intents.IsVisibleInTree()
                || !creature.IsAlive || !BusterCanKill(creature) || IntentsRect(intents) is not { } rect)
            {
                label.Visible = false;
                return;
            }

            label.Visible = true;
            label.Size = label.GetMinimumSize();
            label.GlobalPosition = new Vector2(rect.GetCenter().X - label.Size.X / 2f,
                rect.Position.Y - label.Size.Y - GapAboveIntents);
            // Fades with the intents, with a light pulse
            time += (float)node.GetProcessDeltaTime();
            var pulse = 0.8f + 0.2f * (0.5f + 0.5f * Mathf.Sin(time * 4f));
            label.Modulate = new Color(1f, 1f, 1f, intents.Modulate.A * pulse);
        }

        var tree = node.GetTree();
        tree.ProcessFrame += Update;
        label.TreeExiting += () => tree.ProcessFrame -= Update;
    }

    /// <summary>A Voltaic Buster in the local player's combat piles could kill this enemy.</summary>
    private static bool BusterCanKill(Creature enemy)
    {
        if (enemy.CombatState is not { } combat) return false;
        foreach (var player in combat.Players)
        {
            if (!LocalContext.IsMe(player)) continue;
            foreach (var card in player.PlayerCombatState?.AllCards ?? [])
            {
                if (card is VoltaicBuster buster && buster.CanKill(enemy)) return true;
            }
        }
        return false;
    }

    /// <summary>The shown intents' area on screen (the container's own size doesn't follow them), null if none.</summary>
    private static Rect2? IntentsRect(Control intents)
    {
        Rect2? rect = null;
        foreach (var child in intents.GetChildren())
        {
            if (child is not Control intent || !intent.Visible || intent.IsQueuedForDeletion()) continue;
            var r = intent.GetGlobalRect();
            rect = rect is { } so ? so.Merge(r) : r;
        }
        return rect;
    }
}
