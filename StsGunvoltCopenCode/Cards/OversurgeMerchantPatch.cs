using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Runs;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Buying an Oversurge card already in the deck: the copy is merged into the owned one (<see cref="GvcCard.ShouldAddToDeck"/>
/// prevents the add, <see cref="GvcCard.AfterAddToDeckPrevented"/> upgrades the owned copy), which the merchant reads as
/// "no space" — refusing the sale while the upgrade was already given for free. Count the merge as a purchase.
/// </summary>
[HarmonyPatch(typeof(MerchantCardEntry), "OnTryPurchase")]
public static class OversurgeMerchantPatch
{
    private static readonly AccessTools.FieldRef<MerchantEntry, Player> PlayerRef =
        AccessTools.FieldRefAccess<MerchantEntry, Player>("_player");

    public static bool Prefix(MerchantCardEntry __instance, bool ignoreCost, ref Task<(bool, int)> __result)
    {
        if (__instance.CreationResult?.Card is not GvcCard { IsSingleCopy: true } card) return true;
        var player = PlayerRef(__instance);
        if (!player.Deck.Cards.Any(c => c.Id == card.Id)) return true;

        __result = PurchaseMerged(__instance, player, card, ignoreCost);
        return false;
    }

    private static async Task<(bool, int)> PurchaseMerged(MerchantCardEntry entry, Player player, GvcCard card,
        bool ignoreCost)
    {
        // Same as the base purchase, minus the "no space" bail-out: the add is prevented and upgrades the owned copy
        await CardPileCmd.Add(card, PileType.Deck);
        var cost = entry.Cost;
        if (!ignoreCost)
        {
            await PlayerCmd.LoseGold(cost, player, GoldLossType.Spent);
        }
        RunManager.Instance.RewardSynchronizer.SyncLocalGoldLost(cost);
        RunManager.Instance.RewardSynchronizer.SyncLocalObtainedCard(card);
        if (card.Pool is ColorlessCardPool)
        {
            player.RunState.CurrentMapPointHistoryEntry?.GetEntry(player.NetId).BoughtColorless.Add(card.Id);
        }
        return (true, ignoreCost ? 0 : cost);
    }
}
