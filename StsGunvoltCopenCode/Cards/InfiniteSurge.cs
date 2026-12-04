using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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

/// <summary>EP consumption is 0 and Copen's Kudos are protected for 2 turns. Per level: +1 turn.</summary>
public class InfiniteSurge() : OversurgeCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override bool UsesKudos => true;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromKeyword(GvcKeywords.Apex)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<InfiniteSurgePower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(1M);
}
