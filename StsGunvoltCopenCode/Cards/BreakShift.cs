using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Razor Sliced becomes additional damage on Copen's Razor hits (<see cref="BreakShiftPower"/>). 2 (1) cost.</summary>
public class BreakShift() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Razor];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<RazorSlicedPower>(), HoverTipFactory.FromPower<BreakShiftPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<BreakShiftPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
