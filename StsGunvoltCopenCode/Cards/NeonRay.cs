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

/// <summary>Tags-In Copen. EX Skill. Deal 10 damage to a random enemy for each 100 Kudos you have (upgraded: +1 hit).</summary>
public class NeonRay() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    public override bool UsesKudos => true;

    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;


    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10M, ValueProp.Move),
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("Hits").WithMultiplier((card, _) => EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / 100),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        var hits = DynamicVars.CalculationBase.IntValue + EpKudos.Get(Owner).Kudos / 100;
        for (var i = 0; i < hits && combatState.HittableEnemies.Any(); i++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, play)
                .TargetingRandomOpponents(combatState)
                .WithHitFx("vfx/vfx_attack_lightning")
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1M);
}
