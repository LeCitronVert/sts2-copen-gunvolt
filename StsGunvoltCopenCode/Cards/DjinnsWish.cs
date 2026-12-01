using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// The Djinn sings: Anthem is guaranteed if you're KO'd this fight, and until then gain 3 Vigor at the start of each
/// turn (<see cref="DjinnsWishPower"/>). Removed from your deck when played. Always plays Luxia's cut-in.
/// Upgrade: Retain.
/// </summary>
public class DjinnsWish() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? CutinMember => DuoMember.Copen;
    public override bool ForceCutin => true;
    protected override bool ShouldPlayCutin(CardPlay play) => true;

    protected override (string Art, Vector2 Face, Color Color)? CutinArt =>
        ("luxia", new Vector2(0.39f, 0.31f), new Color("6a3fb0"));

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<AnthemPower>(), HoverTipFactory.FromPower<VigorPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(3M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<DjinnsWishPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, this);
        if (DeckVersion is { } deckCard)
        {
            await CardPileCmd.RemoveFromDeck(deckCard);
            DeckVersion = null;
        }
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
