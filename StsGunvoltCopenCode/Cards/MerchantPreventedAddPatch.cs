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
/// Cards whose deck add is prevented on purpose: an Oversurge card already in the deck (merged into the owned copy, see
/// <see cref="GvcCard.ShouldAddToDeck"/>) and Level cards (turned into a damage bonus, see
/// <see cref="Singletons.DuoRunSingleton.ShouldAddToDeck"/>). The merchant reads the prevented add as "no space",
/// refusing the sale while the effect was already given for free. Count it as a purchase.
/// </summary>
#if STS2_BETA
[HarmonyPatch(typeof(MerchantCardEntry), "OnTryPurchaseInternal")] // renamed on beta; purchases synced by MerchantSynchronizer
#else
[HarmonyPatch(typeof(MerchantCardEntry), "OnTryPurchase")]
#endif
public static class MerchantPreventedAddPatch
{
    private static readonly AccessTools.FieldRef<MerchantEntry, Player> PlayerRef =
        AccessTools.FieldRefAccess<MerchantEntry, Player>("_player");

    public static bool Prefix(MerchantCardEntry __instance, bool ignoreCost, ref Task<(bool, int)> __result)
    {
        if (__instance.CreationResult?.Card is not GvcCard card) return true;
        var player = PlayerRef(__instance);
        var merged = card is LevelCard
                     || card.IsSingleCopy && player.Deck.Cards.Any(c => c.Id == card.Id);
        if (!merged) return true;

        __result = PurchaseMerged(__instance, player, card, ignoreCost);
        return false;
    }

    private static async Task<(bool, int)> PurchaseMerged(MerchantCardEntry entry, Player player, GvcCard card,
        bool ignoreCost)
    {
        // Same as the base purchase, minus the "no space" bail-out: the prevented add applies the effect
        await CardPileCmd.Add(card, PileType.Deck);
        var cost = entry.Cost;
        if (!ignoreCost)
        {
            await PlayerCmd.LoseGold(cost, player, GoldLossType.Spent);
        }
#if !STS2_BETA
        // Beta: the MerchantSynchronizer syncs the whole purchase instead
        RunManager.Instance.RewardSynchronizer.SyncLocalGoldLost(cost);
        RunManager.Instance.RewardSynchronizer.SyncLocalObtainedCard(card);
#endif
        if (card.Pool is ColorlessCardPool)
        {
            player.RunState.CurrentMapPointHistoryEntry?.GetEntry(player.NetId).BoughtColorless.Add(card.Id);
        }
        return (true, ignoreCost ? 0 : cost);
    }
}
