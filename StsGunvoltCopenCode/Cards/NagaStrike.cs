using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Remove ALL enemies' Block, then deal 4 (6) damage to them. Tag 1.</summary>
public class NagaStrike() : GunvoltStrike(1, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            if (enemy.Block > 0) await CreatureCmd.LoseBlock(choiceContext, enemy, enemy.Block, Owner.Creature);
        }
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_lightning", ModSfx.GvShoot)
            .Execute(choiceContext);
        await ApplyTags(choiceContext, combatState.HittableEnemies);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2M);
}
