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

/// <summary>Image Pulse: Copen. At the start of your turn, put an EX Skill from your Draw Pile into your hand; it costs 1 less this combat. 2 (1) cost.</summary>
public class IpLolaBot() : ImagePulseCard(2, CardRarity.Common)
{
    public override DuoMember? PulseMember => DuoMember.Copen;
    public override bool TriggersAtTurnEnd => false;
    public override bool TriggersAtTurnStart => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.ExSkill)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpLolaBotPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    /// <summary>The top-most EX Skill of the Draw Pile (its order is already shuffled).</summary>
    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (PileType.Draw.GetPile(Owner).Cards.FirstOrDefault(c => c is GvcCard { IsExSkill: true }) is not { } card) return;
        await CardPileCmd.Add(card, PileType.Hand);
        card.EnergyCost.AddThisCombat(-1, reduceOnly: true);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
