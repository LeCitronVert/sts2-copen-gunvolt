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
/// EP 10: deal 4 damage to the front-most enemy, then to the others in turn, 1 less per enemy struck.
/// Apply 1 Tag to each enemy hit (so it doesn't consume Tags). Per level: +1 damage, +2 EP.
/// </summary>
public class Crashbolt() : OversurgeCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    public override bool AppliesTags => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<TagPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4M, ValueProp.Move), new DynamicVar(EpVar, 10M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await SkillFx.CrashboltCharge(Owner.Creature);
        var damage = DynamicVars.Damage.BaseValue;
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            if (damage <= 0) break;
            if (enemy.IsDead) continue;
            SkillFx.CrashboltStrike(enemy);
            await DamageCmd.Attack(damage)
                .FromCard(this, play)
                .Targeting(enemy)
                .WithHitFx("vfx/vfx_attack_lightning", ModSfx.Electricity)
                .Execute(choiceContext);
            if (enemy.IsAlive) await PowerCmd.Apply<TagPower>(choiceContext, enemy, 1M, Owner.Creature, this);
            damage--;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1M);
        DynamicVars[EpVar].UpgradeValueBy(2M);
    }
}
