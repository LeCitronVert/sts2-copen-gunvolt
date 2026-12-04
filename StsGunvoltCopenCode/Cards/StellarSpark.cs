using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// EX Skill. Tags-In Copen. Deal 12 (13) damage to ALL enemies. ApeX 300: +5 (6) damage. ApeX 600: +5 (6) damage.
/// The ApeX values are bonuses here, not requirements: the Kudos are read before the EX Skill consumes them.
/// </summary>
public class StellarSpark() : GvcCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public const string ApexLowVar = "ApexLow";
    public const string ApexHighVar = "ApexHigh";

    public override DuoMember? TagsIn => DuoMember.Copen;

    public override bool IsExSkill => true;

    public override int HighestApex => DynamicVars[ApexHighVar].IntValue;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(12M),
        new ExtraDamageVar(5M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => ThresholdsMet(card)),
        new DynamicVar(ApexLowVar, 300M),
        new DynamicVar(ApexHighVar, 600M),
    ];

    /// <summary>How many of the two ApeX bonuses the current Kudos reach (counting Gunvolt's, given on Tag-In).</summary>
    private static int ThresholdsMet(CardModel card)
    {
        var kudos = EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen);
        var met = 0;
        if (kudos >= card.DynamicVars[ApexLowVar].IntValue) met++;
        if (kudos >= card.DynamicVars[ApexHighVar].IntValue) met++;
        return met;
    }

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        // Lola goes in front of Copen and shoots electricity at the enemies
        await SkillFx.StellarSpark(Owner.Creature, combatState.HittableEnemies.ToList(), async () =>
        {
            await DamageCmd.Attack(DynamicVars.CalculatedDamage)
                .FromCard(this, play)
                .TargetingAllOpponents(combatState)
                .WithHitFx("vfx/vfx_attack_lightning")
                .Execute(choiceContext);
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(1M);
        DynamicVars.ExtraDamage.UpgradeValueBy(1M);
    }
}
