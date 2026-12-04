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
/// Tags-In Copen. ApeX 25: deal 1 (3) damage and lose 25 Kudos; repeat until the enemy dies or you can't pay, each
/// repeat costing 25 more Kudos than the last (25, 50, 75...).
/// </summary>
public class GatlingBlitz() : GvcCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool UsesKudos => true;

    /// <summary>Safety stop (the rising cost already ends the loop: each hit's Kudos refund can't keep up).</summary>
    private const int MaxHits = 200;

    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1M, ValueProp.Move), new DynamicVar(ApexVar, 25M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var step = DynamicVars[ApexVar].IntValue;
        if (!EpKudos.HasKudos(Owner, step)) return;
        // Lola flies between Copen and the enemy and fires a tiny light pellet per hit
        var lola = await SkillFx.GatlingStart(Owner.Creature, play.Target);
        try
        {
            for (var i = 0; i < MaxHits && play.Target.IsAlive; i++)
            {
                var cost = step * (i + 1);
                if (!EpKudos.HasKudos(Owner, cost)) break;
                EpKudos.SpendKudos(Owner, cost);
                await SkillFx.GatlingShot(lola, play.Target);
                await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                    .FromCard(this, play)
                    .Targeting(play.Target)
                    .WithHitFx("vfx/vfx_attack_blunt")
                    .Execute(choiceContext);
            }
        }
        finally
        {
            LolaFx.Release(Owner.Creature, lola);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2M);
}
