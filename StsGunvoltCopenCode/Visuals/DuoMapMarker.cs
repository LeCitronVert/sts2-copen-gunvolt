using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Reaction;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The duo's map marker (and the reaction wheel's) is the Tagged-In character's pixel head, refreshed every time it
/// is shown, so it follows Tag-Ins. Visual only.
/// </summary>
public static class DuoMapMarker
{
    /// <summary>Whose marker each map marker node is (the game doesn't keep it).</summary>
    private static readonly ConditionalWeakTable<NMapMarker, Player> Owners = new();

    /// <summary>Shows the Tagged-In one's head on <paramref name="rect"/>, fitted to its size, pixels kept sharp.</summary>
    private static void ApplyHead(TextureRect rect, Player player)
    {
        if (!DuoSave.IsDuo(player) || GvcUi.Head(DuoSave.Active(player)) is not { } head) return;
        rect.Texture = head;
        rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        rect.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
    }

    [HarmonyPatch(typeof(NMapMarker), nameof(NMapMarker.Initialize))]
    public static class InitializePatch
    {
        [HarmonyPostfix]
        public static void Postfix(NMapMarker __instance, Player player)
        {
            Owners.AddOrUpdate(__instance, player);
            ApplyHead(__instance, player);
        }
    }

    [HarmonyPatch(typeof(NMapMarker), nameof(NMapMarker.SetMapPoint))]
    public static class SetMapPointPatch
    {
        [HarmonyPrefix]
        public static void Prefix(NMapMarker __instance)
        {
            if (Owners.TryGetValue(__instance, out var player)) ApplyHead(__instance, player);
        }
    }

    [HarmonyPatch(typeof(NReactionWheel), nameof(NReactionWheel._Input))]
    public static class ReactionWheelPatch
    {
        private static readonly AccessTools.FieldRef<NReactionWheel, TextureRect> Marker =
            AccessTools.FieldRefAccess<NReactionWheel, TextureRect>("_marker");

        private static readonly AccessTools.FieldRef<NReactionWheel, Player?> LocalPlayer =
            AccessTools.FieldRefAccess<NReactionWheel, Player?>("_localPlayer");

        [HarmonyPostfix]
        public static void Postfix(NReactionWheel __instance)
        {
            if (!__instance.Visible || LocalPlayer(__instance) is not { } player) return;
            if (Marker(__instance) is { } marker && GodotObject.IsInstanceValid(marker)) ApplyHead(marker, player);
        }
    }
}
