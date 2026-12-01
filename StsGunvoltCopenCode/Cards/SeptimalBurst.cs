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

/// <summary>
/// EP 40: your Oversurge Attacks hit 1 additional time. Per level: +10 EP, and +1 time every 2 levels (Lv.3, Lv.5...).
/// </summary>
public class SeptimalBurst() : OversurgeCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const int BaseEp = 40;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<SeptimalBurstPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Times", 1M), new DynamicVar(EpVar, BaseEp)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<SeptimalBurstPower>(choiceContext, Owner.Creature, DynamicVars["Times"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade()
    {
        DynamicVars[EpVar].UpgradeValueBy(10M);
        // The level this upgrade reaches, read off the EP (base 40 = Lv.1): odd levels add a hit
        var level = (DynamicVars[EpVar].IntValue - BaseEp) / 10 + 1;
        if (level % 2 == 1) DynamicVars["Times"].UpgradeValueBy(1M);
    }
}
