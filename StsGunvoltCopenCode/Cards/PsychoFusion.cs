using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.CardPools;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Psycho Fusion (status, 1 cost; Nova's Mind Melder adds one to every player's hand each turn): when played, every
/// Psycho Fusion in every player's hand is Exhausted. At the end of the players' turn, Nova gains
/// <see cref="Monsters.Nova.PsychoFusionStrength"/> Strength per player still holding one. Exhaust.
/// Costs 1 more while Nova's Septimal Surge is up (<see cref="Powers.NovaSeptimalSurgePower"/>).
/// No art yet: placeholder portrait.
/// </summary>
[Pool(typeof(StatusCardPool))]
public class PsychoFusion() : CustomCardModel(1, CardType.Status, CardRarity.Status, TargetType.None)
{
    public override string CustomPortraitPath => "psycho_fusion.png".BigCardImagePath();
    public override string PortraitPath => "psycho_fusion.png".CardImagePath();
    public override string BetaPortraitPath => "beta/psycho_fusion.png".CardImagePath();

    public override int MaxUpgradeLevel => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combatState) return;
        foreach (var player in combatState.Players)
        {
            if (player.Creature.IsDead) continue;
            var copies = PileType.Hand.GetPile(player).Cards.Where(c => c is PsychoFusion && c != this).ToList();
            foreach (var copy in copies) await CardCmd.Exhaust(choiceContext, copy);
        }
    }
}
