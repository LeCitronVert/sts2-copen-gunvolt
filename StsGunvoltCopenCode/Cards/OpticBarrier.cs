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
/// Tags-In Copen. Gain Block and Thorns (this turn) equal to the enemy's Vulnerable, then remove it. 3 (2) cost.
/// </summary>
public class OpticBarrier() : GvcCard(3, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<ThornsPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (play.Target.GetPower<VulnerablePower>() is not { } vulnerable) return;
        var amount = vulnerable.Amount;
        await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Move, play);
        await PowerCmd.Apply<OpticBarrierPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
        await PowerCmd.Remove(vulnerable);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
