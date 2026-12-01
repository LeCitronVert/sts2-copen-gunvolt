using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
/// Tags-In Copen. EX Skill. Deal 1 damage. The enemy loses Strength equal to its Vulnerable for 1 (2) turns, then its
/// Vulnerable is removed (<see cref="ShroudSpearPower"/>).
/// </summary>
public class ShroudSpear() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1M, ValueProp.Move), new DynamicVar("Turns", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (target.IsDead || target.GetPower<VulnerablePower>() is not { } vulnerable) return;
        var amount = vulnerable.Amount;
        await PowerCmd.Apply<ShroudSpearPower>(choiceContext, target, amount, Owner.Creature, this);
        if (target.GetPower<ShroudSpearPower>() is { } shroud)
        {
            shroud.TurnsLeft = Math.Max(shroud.TurnsLeft, DynamicVars["Turns"].IntValue);
        }
        if (target.GetPower<VulnerablePower>() is { } stillVulnerable) await PowerCmd.Remove(stillVulnerable);
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(1M);
}
