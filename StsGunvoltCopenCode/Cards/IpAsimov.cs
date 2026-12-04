using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Image Pulse. Copen Tagged-In: +20 to every Kudos gain. Gunvolt Tagged-In: +10 EP per card played. 2 (1) cost.</summary>
public class IpAsimov() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override bool UsesKudos => true;

    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Apex), HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Kudos", IpAsimovPower.KudosBonus), new DynamicVar("EpGain", IpAsimovPower.EpBonus)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpAsimovPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
