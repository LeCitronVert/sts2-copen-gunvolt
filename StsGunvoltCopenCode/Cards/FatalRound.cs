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
/// Tags-In Copen. EX Skill. Deal 30 (35) damage for each condition fulfilled: the enemy has 10 Vulnerable, Copen has 600
/// Kudos or more, the enemy is at 30% HP or under.
/// </summary>
public class FatalRound() : GvcCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public const string ApexThresholdVar = "ApexThreshold";

    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    public override int HighestApex => DynamicVars[ApexThresholdVar].IntValue;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0M),
        new ExtraDamageVar(30M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, target) => ((FatalRound)card).Conditions(target)),
        new DynamicVar("Vulnerable", 10M),
        new DynamicVar(ApexThresholdVar, 600M),
        new DynamicVar("HpPercent", 30M),
    ];

    /// <summary>How many conditions hold (only the Kudos one without a target).</summary>
    private int Conditions(Creature? target)
    {
        var met = 0;
        if (EpKudos.KudosAfterTagIn(Owner, DuoMember.Copen) >= DynamicVars[ApexThresholdVar].IntValue) met++;
        if (target == null) return met;
        if ((target.GetPower<VulnerablePower>()?.Amount ?? 0) >= DynamicVars["Vulnerable"].IntValue) met++;
        if (target.CurrentHp * 100 <= target.MaxHp * DynamicVars["HpPercent"].IntValue) met++;
        return met;
    }

    protected override bool LooksLethal(CardPlay play) =>
        play.Target is { } target && target.CurrentHp + target.Block <= DynamicVars.ExtraDamage.BaseValue * Conditions(target);

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var conditions = Conditions(play.Target);
        if (conditions <= 0) return;
        await DamageCmd.Attack(DynamicVars.ExtraDamage.BaseValue * conditions)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_giant_horizontal_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(5M);
}
