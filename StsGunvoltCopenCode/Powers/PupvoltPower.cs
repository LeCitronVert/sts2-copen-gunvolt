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
/// Pupvolt: Gunvolt can't Tag-In for the rest of the fight (so you lose if Copen is KO'd: <see cref="DuoTagIn.DecideOnDeath"/>),
/// and Copen deals double damage. Gunvolt flies behind Copen in his puppy form (<see cref="DuoVisuals"/>).
/// </summary>
public class PupvoltPower : StsGunvoltCopenPower, IDuoSharedPower, IBlocksGunvoltTagIn
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || target == Owner || !props.IsPoweredAttack()) return 1m;
        if (Owner.Player is { } player && DuoSave.IsDuo(player) && DuoSave.Active(player) != DuoMember.Copen) return 1m;
        return 2m;
    }
}
