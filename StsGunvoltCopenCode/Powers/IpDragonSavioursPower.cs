using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// IP: Dragon Saviours (Kirin and Dogvolt), Gunvolt's.
/// <list type="bullet">
/// <item>Each copy adds 100% to Gunvolt's max EP (<see cref="EpKudos.MaxEp"/>); the EP over it are lost when it goes.</item>
/// <item>While Gunvolt is Tagged-In, the unblocked attack damage meant for the other players hits him instead (his EP
/// can absorb it). He steps in front of the team meanwhile (<see cref="Visuals.DragonSaviourStep"/>).</item>
/// <item>Unequipped when Gunvolt enters Overheat.</item>
/// </list>
/// </summary>
public class IpDragonSavioursPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_dragon_saviours";
    public override (int Width, int Height, int Frames) SpriteStrip => (121, 58, 6);

    /// <summary>Whether Gunvolt is shielding the other players right now.</summary>
    public bool Shielding => IsActive && Owner.IsAlive;

    public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? dealer)
    {
        if (target == Owner || !target.IsPlayer || target.Side != Owner.Side) return target;
        if (!props.IsPoweredAttack() || !Shielding) return target;
        return Owner;
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is not OverheatPower || power.Owner != Owner || amount <= 0) return;
        foreach (var card in Cards.ToList()) await Release(card);
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        await base.AfterRemoved(oldOwner);
        if (oldOwner.Player is { } player) EpKudos.ClampEp(player);
    }
}
