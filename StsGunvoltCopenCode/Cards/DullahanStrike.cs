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

/// <summary>Deal 18 (22) damage. Consumes the enemy's Tags: +8 damage per Tag.</summary>
public class DullahanStrike() : GunvoltStrike(1, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override decimal TagCount => 0M;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<TagPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(18M),
        new ExtraDamageVar(8M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((_, target) => TagsOn(target)),
    ];

    private static int TagsOn(Creature? target) => (int)(target?.GetPower<TagPower>()?.Amount ?? 0);

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var damage = DynamicVars.CalculationBase.BaseValue + DynamicVars.ExtraDamage.BaseValue * TagsOn(target);
        if (target.GetPower<TagPower>() is { } tags) await PowerCmd.Remove(tags);
        await Hit(choiceContext, play, target, damage);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(4M);
}
