using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Mind Melder (debuff from Nova on every player; Emerald Power Vision's art as its icon). Before each players' turn,
/// the players share their next draw: of the base hand draw (<see cref="BaseDraw"/>), each player gets an equal part
/// from every other player's draw pile and draws the rest from their own (2 players: 2 from the partner and 3 of their
/// own; 3 players: 1 from each other player and 3 of their own; 4: 1 from each other and 2 of their own). Cards drawn
/// later in the turn come from the player's own pile as usual. Then a <see cref="PsychoFusion"/> is added to every
/// player's hand.
/// <para>How a card is shared: the owner's copy goes from the top of their draw pile to their discard pile, and the
/// receiver gets a copy of it that is theirs for the turn, removed from combat at the end of the players' turn.
/// Nothing reaches the decks. Everything runs on one player's instance, in a fixed order, so every client agrees.</para>
/// </summary>
public class MindMelderPower : StsGunvoltCopenPower
{
    public const int BaseDraw = 5;

    /// <summary>The copies handed out this turn (removed at the end of the players' turn).</summary>
    private static readonly ConditionalWeakTable<CardModel, object> SharedCopies = new();

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>How many cards each player gets from each other player, with <paramref name="players"/> melded players.</summary>
    public static int SharePerPlayer(int players) => players <= 1 ? 0 : BaseDraw / players;

    private static List<Player> Melded(ICombatState combatState) =>
        combatState.Players.Where(p => p.Creature.IsAlive && p.Creature.HasPower<MindMelderPower>()).ToList();

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player.Creature != Owner || Owner.CombatState is not { } combatState) return count;
        var melded = Melded(combatState).Count;
        return Math.Max(0m, count - (melded - 1) * SharePerPlayer(melded));
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player) return;
        var melded = Melded(combatState);
        // Only the first melded player's instance does it, for everyone
        if (melded.Count < 2 || melded[0].Creature != Owner) return;
        var share = SharePerPlayer(melded.Count);

        // Who gets what is decided first, from the piles as they are now
        List<(Player Receiver, CardModel Card)> gifts = [];
        foreach (var giver in melded)
        {
            var top = PileType.Draw.GetPile(giver).Cards.ToList();
            var next = 0;
            foreach (var receiver in melded.Where(r => r != giver))
            {
                for (var i = 0; i < share && next < top.Count; i++) gifts.Add((receiver, top[next++]));
            }
        }

        foreach (var (receiver, card) in gifts)
        {
            var copy = card.CreateCloneForPlayer(receiver);
            SharedCopies.AddOrUpdate(copy, receiver);
            await CardPileCmd.Add(card, PileType.Discard);
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, null);
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Owner.IsDead) return;
        await CardPileCmd.AddToCombatAndPreview<PsychoFusion>(Owner, PileType.Hand, 1, null);
    }

    /// <summary>The copies this player received go away with the turn, wherever they ended up.</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Owner.Player is not { } player || player.PlayerCombatState is not { } state) return;
        var copies = state.AllCards.Where(c => SharedCopies.TryGetValue(c, out _)).ToList();
        foreach (var copy in copies) SharedCopies.Remove(copy);
        if (copies.Count > 0) await CardPileCmd.RemoveFromCombat(copies, skipVisuals: true);
    }
}
