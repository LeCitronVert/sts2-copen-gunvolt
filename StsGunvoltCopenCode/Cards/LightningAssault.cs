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
/// Oversurge. Deal 4 damage. The enemy loses Strength equal to the unblocked damage dealt, until the end of its turn
/// (<see cref="LightningAssaultPower"/>). Per level: +1 damage.
/// </summary>
public class LightningAssault() : OversurgeCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_lightning", ModSfx.Electricity)
            .Execute(choiceContext);
        var unblocked = attack.Results.SelectMany(hit => hit).Where(r => r.Receiver == target).Sum(r => r.UnblockedDamage);
        if (unblocked > 0 && target.IsAlive)
        {
            await PowerCmd.Apply<LightningAssaultPower>(choiceContext, target, unblocked, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1M);
}
