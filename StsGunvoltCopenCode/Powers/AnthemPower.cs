using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Anthem (Lola's Igniter for Copen, Lumen's Reincarnation for Gunvolt): revived with 1 HP and invincible for
/// <see cref="Turns"/> turns, or until Tagged out (<see cref="Duo.DuoTagIn"/> drops it).
/// Counts down at the end of each enemy turn.
/// </summary>
public class AnthemPower : StsGunvoltCopenPower
{
    public const int Turns = 3;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

#if STS2_BETA
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (!CombatManager.Instance.IsInProgress || target != Owner) return amount;
        return 0m;
    }

    public override decimal ModifyDamageCap(Creature? target, ValueProp props, Creature? dealer, CardModel? cardSource,
        CardPlay? cardPlay)
    {
        return target == Owner ? 0m : decimal.MaxValue;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy) return;
        await PowerCmd.Decrement(this);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        AnthemMusic.Stop();
        return Task.CompletedTask;
    }
}
