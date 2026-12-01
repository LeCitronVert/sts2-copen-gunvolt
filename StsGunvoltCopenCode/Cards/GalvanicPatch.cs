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

/// <summary>EP All: heal HP equal to EP/10. Per level: +1 HP.</summary>
public class GalvanicPatch() : OversurgeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool SpendsAllEp => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("HealAmount").WithMultiplier((card, _) => ((GalvanicPatch)card).EpPreview / 10),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var heal = DynamicVars.CalculationBase.BaseValue + EpSpent / 10;
        if (heal > 0) await CreatureCmd.Heal(Owner.Creature, heal);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1M);
}
