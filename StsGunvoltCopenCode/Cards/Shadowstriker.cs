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

/// <summary>EP 40: the next card you play this turn is played 1 additional time. Per level: +1 time, +5 EP.</summary>
public class Shadowstriker() : OversurgeCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<ShadowstrikerPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Times", 1M), new DynamicVar(EpVar, 40M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<ShadowstrikerPower>(choiceContext, Owner.Creature, DynamicVars["Times"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade()
    {
        DynamicVars["Times"].UpgradeValueBy(1M);
        DynamicVars[EpVar].UpgradeValueBy(5M);
    }
}
