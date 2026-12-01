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

/// <summary>Deal 3 (5) damage. Apply 1 (2) Weak and Vulnerable. Tag 1.</summary>
public class TechnosStrike() : GunvoltStrike(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>(),
        HoverTipFactory.FromPower<TagPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(3M, ValueProp.Move), new DynamicVar("Debuff", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Hit(choiceContext, play, play.Target, DynamicVars.Damage.BaseValue);
        if (play.Target.IsDead) return;
        var amount = DynamicVars["Debuff"].BaseValue;
        await PowerCmd.Apply<WeakPower>(choiceContext, play.Target, amount, Owner.Creature, this);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, play.Target, amount, Owner.Creature, this);
        await ApplyTags(choiceContext, [play.Target]);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
        DynamicVars["Debuff"].UpgradeValueBy(1M);
    }
}
