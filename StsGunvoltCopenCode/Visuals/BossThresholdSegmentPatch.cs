using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Boss's gray segment (sheet): on a creature with <see cref="BossPower"/>, the part of its health bar below the
/// threshold is grayed out, showing where his damage starts being reduced. Gone with the power.
/// </summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
public static class BossThresholdSegmentPatch
{
    private const string NodeName = "GvcBossThreshold";
    private static readonly Color Gray = new(0.45f, 0.45f, 0.5f, 0.75f);

    private static readonly AccessTools.FieldRef<NHealthBar, Creature?> CreatureRef =
        AccessTools.FieldRefAccess<NHealthBar, Creature?>("_creature");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> ContainerRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_hpForegroundContainer");

    [HarmonyPostfix]
    public static void Postfix(NHealthBar __instance)
    {
        var creature = CreatureRef(__instance);
        var container = ContainerRef(__instance);
        if (container == null || !GodotObject.IsInstanceValid(container)) return;
        var segment = container.GetNodeOrNull<ColorRect>(NodeName);
        var active = creature != null && creature.MaxHp > 0 && creature.Powers.Any(p => p is BossPower);
        if (!active)
        {
            if (segment != null) segment.Visible = false;
            return;
        }
        if (segment == null)
        {
            segment = new ColorRect { Name = NodeName, Color = Gray, MouseFilter = Control.MouseFilterEnum.Ignore };
            container.AddChild(segment);
        }
        segment.Visible = true;
        segment.AnchorLeft = 0f;
        segment.AnchorTop = 0f;
        segment.AnchorBottom = 1f;
        segment.AnchorRight = (float)BossPower.Threshold(creature!) / creature!.MaxHp;
        segment.OffsetLeft = segment.OffsetTop = segment.OffsetRight = segment.OffsetBottom = 0f;
    }
}
