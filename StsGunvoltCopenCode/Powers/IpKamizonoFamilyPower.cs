using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// IP: Kamizono Family (Nori and Mytyl), Copen's. When its owner plays an EX Skill while Copen is Tagged-In, every
/// other player gets an Ethereal copy of it in hand, and half the Kudos its owner had before playing it (per copy of
/// the IP). A player whose max Kudos is lower than the gift gets it as their new max.
/// </summary>
public class IpKamizonoFamilyPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_kamizono_family";
    public override (int Width, int Height, int Frames) SpriteStrip => (55, 67, 1);

    /// <summary>The EX Skill being played, and its owner's Kudos before it spent them.</summary>
    private CardModel? _played;
    private int _kudosBefore;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (!cardPlay.IsFirstInSeries || cardPlay.Card is not GvcCard { IsExSkill: true } card
            || card.Owner?.Creature != Owner) return Task.CompletedTask;
        _played = card;
        _kudosBefore = EpKudos.Get(card.Owner).Kudos;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card != _played || !cardPlay.IsLastInSeries) return;
        var card = cardPlay.Card;
        _played = null;
        // Checked after the card's own Tag-In
        if (!IsActive || Owner.CombatState is not { } combatState) return;

        var gift = _kudosBefore / 2 * Cards.Count;
        var others = combatState.PlayerCreatures.Where(c => c != Owner && c.IsAlive && c.Player != null)
            .Select(c => c.Player!).ToList();
        if (others.Count == 0) return;
        Flash();
        foreach (var other in others)
        {
            if (gift > 0) GiveKudos(other, gift);
            for (var i = 0; i < Cards.Count; i++)
            {
                var copy = card.CreateCloneForPlayer(other);
                CardCmd.ApplyKeyword(copy, CardKeyword.Ethereal);
                await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner.Player);
            }
        }
    }

    private void GiveKudos(Player player, int amount)
    {
        var state = EpKudos.Get(player);
        state.KudosGifted = true;
        // No Kudos gauge, or a smaller one: the gift sets it
        if (state.MaxKudos < amount) state.MaxKudos = amount;
        EpKudos.GainKudosForCopen(player, amount, Title.GetFormattedText());
    }
}
