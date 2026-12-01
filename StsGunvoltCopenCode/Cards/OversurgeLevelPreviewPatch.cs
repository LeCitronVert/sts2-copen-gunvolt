using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Oversurge cards offered outside combat (card rewards, the shop...) while their owner already has one in the deck:
/// taking it upgrades the owned copy instead (<see cref="GvcCard.AfterAddToDeckPrevented"/>), so the description ends
/// with what that does: "Lv.X => Y" and the owned card's effect at the new level.
/// Patches the private overload: the public one is a one-line wrapper the JIT inlines into its callers (NCard), so a
/// patch on it never runs.
/// </summary>
[HarmonyPatch]
public static class OversurgeLevelPreviewPatch
{
    public static MethodBase TargetMethod() =>
        AccessTools.GetDeclaredMethods(typeof(CardModel)).Single(m =>
            m.Name == nameof(CardModel.GetDescriptionForPile) && m.GetParameters().Length == 3);

    /// <summary>Set while describing the upgraded copy, which would otherwise preview itself.</summary>
    [ThreadStatic] private static bool _describing;

    public static void Postfix(CardModel __instance, object[] __args, ref string __result)
    {
        // Not on upgrade previews (DescriptionPreviewType.Upgrade)
        if (Convert.ToInt32(__args[1]) != 0) return;
        if (_describing || __instance is not GvcCard { IsOversurge: true } offered || !offered.IsMutable) return;
        if (CombatManager.Instance.IsInProgress || offered.Pile != null || offered.Owner is not { } owner) return;
        if (owner.Deck.Cards.FirstOrDefault(c => c.Id == offered.Id && c != offered) is not GvcCard owned) return;

        // A pre-upgraded copy gives its levels too
        var levels = Math.Min(1 + offered.CurrentUpgradeLevel, owned.MaxUpgradeLevel - owned.CurrentUpgradeLevel);
        if (levels <= 0) return;

        _describing = true;
        try
        {
            var upgraded = (CardModel)owned.MutableClone();
            for (var i = 0; i < levels; i++) upgraded.UpgradeInternal();

            // Only the effect: the keyword lines ("Oversurge.", "Tags-In...") are already on the card
            foreach (var keyword in upgraded.Keywords.ToList()) upgraded.RemoveKeyword(keyword);
            var effect = upgraded.GetDescriptionForPile(PileType.None);

            var level = owned.CurrentUpgradeLevel + 1;
            __result += $"\n[gold]Lv.{level} => {level + levels}[/gold]\n{effect}";
        }
        finally
        {
            _describing = false;
        }
    }
}
