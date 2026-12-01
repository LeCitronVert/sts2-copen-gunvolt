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

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Deal 8 (11) damage. Damage ALL other enemies equal to the damage dealt. Tag 1.</summary>
public class VasukiStrike() : GunvoltStrike(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var attack = await Hit(choiceContext, play, target, DynamicVars.Damage.BaseValue);
        var dealt = attack.Results.SelectMany(hit => hit).Where(r => r.Receiver == target).Sum(r => r.TotalDamage);
        if (dealt > 0 && CombatState is { } combatState)
        {
            var others = combatState.HittableEnemies.Where(e => e != target).ToList();
            if (others.Count > 0)
            {
                await CreatureCmd.Damage(choiceContext, others, dealt, ValueProp.Unpowered, Owner.Creature, this, play);
            }
        }
        await ApplyTags(choiceContext, [target]);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3M);
}
