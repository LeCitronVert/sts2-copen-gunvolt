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
/// EP All: deal 1 damage, +EP/10 and +Copen's Kudos/100 additional damage. EX Skill.
/// Per level, alternately: -1 to the EP divisor (stops at <see cref="MinEpDivisor"/>) or -10 to the Kudos divisor (stops
/// at <see cref="MinKudosDivisor"/>); once both are at their floor, +3 base damage.
/// </summary>
public class GrandStrizer() : OversurgeCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool UsesKudos => true;

    private const int MinEpDivisor = 4;
    private const int MinKudosDivisor = 40;

    public override bool IsExSkill => true;
    public override bool SpendsAllEp => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(1M),
        new ExtraDamageVar(1M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => ((GrandStrizer)card).Bonus(((GrandStrizer)card).EpPreview)),
        new DynamicVar("EpDivisor", 10M),
        new DynamicVar("KudosDivisor", 100M),
    ];

    /// <summary>The additional damage from <paramref name="ep"/> and Copen's current Kudos.</summary>
    private int Bonus(int ep)
    {
        var kudos = EpKudos.Get(Owner).Kudos;
        return ep / Math.Max(1, DynamicVars["EpDivisor"].IntValue) + kudos / Math.Max(1, DynamicVars["KudosDivisor"].IntValue);
    }

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var damage = DynamicVars.CalculationBase.BaseValue + Bonus(EpSpent);
        await SkillFx.GrandStrizer(Owner.Creature, play.Target);
        await DamageCmd.Attack(damage)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_giant_horizontal_slash", ModSfx.Electricity)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        var ep = DynamicVars["EpDivisor"];
        var kudos = DynamicVars["KudosDivisor"];
        // Steps left before each divisor reaches its floor: lower the one with more left (EP first on a tie)
        var epSteps = ep.IntValue - MinEpDivisor;
        var kudosSteps = (kudos.IntValue - MinKudosDivisor + 9) / 10;
        if (epSteps > 0 && epSteps >= kudosSteps) ep.UpgradeValueBy(-1M);
        else if (kudosSteps > 0) kudos.UpgradeValueBy(-Math.Min(10M, kudos.BaseValue - MinKudosDivisor));
        else DynamicVars.CalculationBase.UpgradeValueBy(3M);
    }
}
