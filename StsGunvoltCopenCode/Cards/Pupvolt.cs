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

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Tags-In Copen. Gunvolt can't Tag-In (you lose if Copen is KO'd). Exhaust all of Gunvolt's cards. Copen deals double
/// damage. 2 (1) cost.
/// </summary>
public class Pupvolt() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.TagIn)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<PupvoltPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

        // Gunvolt's cards: the ones that Tag him in
        var piles = new[] { PileType.Hand, PileType.Draw, PileType.Discard };
        var cards = piles.SelectMany(p => p.GetPile(Owner).Cards)
            .Where(c => c != this && c is GvcCard { TagsIn: DuoMember.Gunvolt })
            .ToList();
        foreach (var card in cards) await CardCmd.Exhaust(choiceContext, card);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
