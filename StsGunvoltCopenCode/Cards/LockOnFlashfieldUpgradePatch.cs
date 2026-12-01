using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Lock-On Flashfield: whenever another Oversurge card is upgraded (smith, card effects, gaining a copy...), its owner's
/// Lock-On Flashfield in the same place (the deck, or this combat's piles) is upgraded once too.
/// </summary>
[HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Upgrade), typeof(IEnumerable<CardModel>), typeof(CardPreviewStyle))]
public static class LockOnFlashfieldUpgradePatch
{
    public static void Prefix(ref IEnumerable<CardModel> cards, out List<(CardModel Card, int Level)> __state)
    {
        var list = cards.ToList();
        cards = list;
        __state = list.Select(c => (c, c.CurrentUpgradeLevel)).ToList();
    }

    public static void Postfix(List<(CardModel Card, int Level)> __state, CardPreviewStyle style)
    {
        foreach (var (card, level) in __state)
        {
            if (card is not GvcCard { IsOversurge: true } || card is LockOnFlashfield) continue;
            if (card.CurrentUpgradeLevel <= level) continue;
            var inDeck = card.Pile?.Type == PileType.Deck;
            var pool = inDeck ? card.Owner.Deck.Cards : card.Owner.PlayerCombatState?.AllCards ?? [];
            foreach (var lockOn in pool.OfType<LockOnFlashfield>().Where(l => l.IsUpgradable).ToList())
            {
                CardCmd.Upgrade(lockOn, inDeck ? style : CardPreviewStyle.None);
            }
        }
    }
}
