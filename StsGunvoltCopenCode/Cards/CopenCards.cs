using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Tags-In Copen. EX Skill. Gain 2 Strength, plus 1 (2) per 100 Kudos. At the end of your turn, add a random curse to
/// your hand with Retain (<see cref="DarknessTriggerPower"/>). Lola's Darkness Trigger form, and her cut-in in purple.
/// </summary>
public class DarknessTrigger() : GvcCard(0, CardType.Power, CardRarity.Ancient, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override (string Art, Vector2 Face, Color Color)? CutinArt =>
        ("lola_darkness", new Vector2(0.56f, 0.36f), new Color("5b1a99"));

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex, GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DarknessTriggerPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(2M),
        new CalculationExtraVar(1M),
        new CalculatedVar("StrengthGain").WithMultiplier((card, _) => EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / 100),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var strength = DynamicVars.CalculationBase.BaseValue
                       + DynamicVars.CalculationExtra.BaseValue * (EpKudos.Get(Owner).Kudos / 100);
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, strength, Owner.Creature, this);
        await PowerCmd.Apply<DarknessTriggerPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationExtra.UpgradeValueBy(1M);
}

/// <summary>Tags-In Copen. Attacking an enemy without Block deals 1 (2) more damage.</summary>
public class AnchorNexus() : GvcCard(1, CardType.Power, CardRarity.Common, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<AnchorNexusPower>(choiceContext, Owner.Creature, DynamicVars["Damage"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(1M);
}

/// <summary>Tags-In Copen. This turn, every attack hit also makes the enemy lose 2 HP. 1 (0) cost.</summary>
public class PhotonDetonator() : GvcCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HpLoss", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<PhotonDetonatorPower>(choiceContext, Owner.Creature, DynamicVars["HpLoss"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Tags-In Copen. EX Skill. The enemy loses Strength equal to your Kudos / 10. Upgrade: Retain.</summary>
public class MusesKiss() : GvcCard(3, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("StrengthLoss").WithMultiplier((card, _) => EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / 10),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var loss = EpKudos.Get(Owner).Kudos / 10;
        if (loss > 0) await PowerCmd.Apply<StrengthPower>(choiceContext, play.Target, -loss, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

/// <summary>Tags-In Copen. Inflict Slow on ALL enemies. Exhaust. Upgrade: Innate.</summary>
public class CryoFlash() : GvcCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    // Has a skill chant, so it always plays Copen's cut-in
    public override DuoMember? CutinMember => DuoMember.Copen;
    protected override bool ShouldPlayCutin(CardPlay play) => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<SlowPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await PowerCmd.Apply<SlowPower>(choiceContext, combatState.HittableEnemies, 1M, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
