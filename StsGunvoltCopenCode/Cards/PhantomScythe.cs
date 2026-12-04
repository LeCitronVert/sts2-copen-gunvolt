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
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Tags-In Copen. Deal 12 (15) Razor damage. Apply Doom equal to the enemy's Vulnerable, then remove it.</summary>
public class PhantomScythe() : GvcCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Razor];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<DoomPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        // The giant slash, in green
        await RazorHelper.RazorAttack(choiceContext, this, play, target, DynamicVars.Damage.BaseValue,
            hitVfx: null, hitVfxNode: SkillFx.PhantomScytheHit);
        if (target.IsDead || target.GetPower<VulnerablePower>() is not { } vulnerable) return;
        var amount = vulnerable.Amount;
        await PowerCmd.Apply<DoomPower>(choiceContext, target, amount, Owner.Creature, this);
        if (target.GetPower<VulnerablePower>() is { } stillVulnerable) await PowerCmd.Remove(stillVulnerable);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3M);
}
