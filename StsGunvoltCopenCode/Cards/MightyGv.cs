using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Tags-In Gunvolt. When added to your deck or played, this is removed instead, and every Oversurge card you have is
/// permanently upgraded 3 (5) times (<see cref="Singletons.DuoRunSingleton.ShouldAddToDeck"/>).
/// </summary>
public class MightyGv() : GvcCard(0, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Oversurge)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Times", 3M)];

    private int Times => DynamicVars["Times"].IntValue;

    /// <summary>Every Oversurge card in the deck, <see cref="Times"/> times.</summary>
    public void UpgradeDeck() => Upgrade(Owner.Deck.Cards, CardPreviewStyle.HorizontalLayout);

    private void Upgrade(IEnumerable<CardModel> cards, CardPreviewStyle style)
    {
        foreach (var card in cards.OfType<GvcCard>().Where(c => c.IsOversurge).ToList())
        {
            for (var i = 0; i < Times && card.IsUpgradable; i++) CardCmd.Upgrade(card, style);
        }
    }

    protected override Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        // Permanently (the deck) and for this fight (the copies in combat)
        UpgradeDeck();
        LevelUpNotice.OversurgeUp(Owner);
        Upgrade(Owner.PlayerCombatState?.AllCards ?? [], CardPreviewStyle.None);
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => DynamicVars["Times"].UpgradeValueBy(2M);
}
