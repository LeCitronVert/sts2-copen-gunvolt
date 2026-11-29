using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Gunvolt gathers Kudos for Copen and gives them on Tag-In (<see cref="SprintingThroughDarknessPower"/>). 2 (1) cost.</summary>
public class SprintingThroughDarkness() : GvcCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<SprintingThroughDarknessPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<SprintingThroughDarknessPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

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

/// <summary>Every 3 Razor Sliced give 1 (2) Strength to Copen instead of Vulnerable (<see cref="BullitShiftPower"/>).</summary>
public class BullitShift() : GvcCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<RazorSlicedPower>(), HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Strength", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<BullitShiftPower>(choiceContext, Owner.Creature, DynamicVars["Strength"].BaseValue,
            Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Strength"].UpgradeValueBy(1M);
}

/// <summary>Tags aren't consumed by your Oversurge cards and lower damage by 10% each (<see cref="AngelicAdeptPower"/>). Upgrade: Innate.</summary>
public class AngelicAdept() : GvcCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    // Hover tip only: a keyword would make the card itself read "Oversurge."
    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Oversurge), HoverTipFactory.FromPower<TagPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<AngelicAdeptPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
