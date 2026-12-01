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
/// Tags-In Copen. EX Skill. Deal 4 (6) damage to ALL enemies, plus each enemy's Vulnerable; then their Vulnerable is
/// removed.
/// </summary>
public class OrbitalEdge() : GvcCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4M, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            if (enemy.IsDead) continue;
            var vulnerable = enemy.GetPower<VulnerablePower>();
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue + (vulnerable?.Amount ?? 0))
                .FromCard(this, play)
                .Targeting(enemy)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
            if (enemy.IsAlive && enemy.GetPower<VulnerablePower>() is { } stillVulnerable)
            {
                await PowerCmd.Remove(stillVulnerable);
            }
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2M);
}
