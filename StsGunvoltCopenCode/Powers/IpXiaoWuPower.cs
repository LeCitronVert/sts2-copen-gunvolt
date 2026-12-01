using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Xiao Wu: when Gunvolt loses HP, ALL enemies take that much damage (x the copy's multiplier). When the IP goes away
/// (destroyed or unequipped), ALL enemies take everything it dealt again.
/// </summary>
public class IpXiaoWuPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_xiao_wu";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (30, 54, 1);

    /// <summary>All the damage it dealt so far (dealt again when it goes).</summary>
    public int Dealt { get; private set; }

    private int Multiplier => Cards.OfType<IpXiaoWu>().Sum(c => c.DynamicVars["Multiplier"].IntValue);

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        // The retaliation first: the hit may then destroy the IP (which deals everything again)
        if (target == Owner && result.UnblockedDamage > 0 && IsActive && CombatManager.Instance.IsInProgress
            && result.UnblockedDamage * Multiplier is var damage and > 0)
        {
            Flash();
            Dealt += damage;
            await HitAll(choiceContext, damage);
        }
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        await base.AfterRemoved(oldOwner);
        if (Dealt <= 0 || !CombatManager.Instance.IsInProgress) return;
        var damage = Dealt;
        Dealt = 0;
        await HitAll(new ThrowingPlayerChoiceContext(), damage);
    }

    private async Task HitAll(PlayerChoiceContext choiceContext, int damage)
    {
        if (Owner.CombatState is not { } combatState) return;
        var enemies = combatState.HittableEnemies.ToList();
        if (enemies.Count == 0) return;
        await CreatureCmd.Damage(choiceContext, enemies, damage, ValueProp.Unpowered, Owner, null, null);
    }
}
