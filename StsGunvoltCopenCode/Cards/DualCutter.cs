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
/// Tags-In Copen. Only on an enemy with Vulnerable and 3 Tags: deal 14 (16) damage and reduce its Strength by 1 (2).
/// </summary>
public class DualCutter() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), IRestrictedTarget
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<TagPower>(),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14M, ValueProp.Move), new DynamicVar("Tags", TagPower.MaxTags), new DynamicVar("Strength", 1M)];

    public bool CanTarget(Creature target) =>
        target.IsAlive && target.IsEnemy && target.HasPower<VulnerablePower>()
        && (target.GetPower<TagPower>()?.Amount ?? 0) >= DynamicVars["Tags"].IntValue;

    protected override bool IsPlayable =>
        base.IsPlayable && (CombatState == null || CombatState.HittableEnemies.Any(CanTarget));

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (target.IsAlive)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, target, -DynamicVars["Strength"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2M);
        DynamicVars["Strength"].UpgradeValueBy(1M);
    }
}
