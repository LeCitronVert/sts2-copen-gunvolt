using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Monsters;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Boss (superbosses, given at the start of the fight; Minion's icon): HP lost past <see cref="ThresholdFraction"/> of
/// max HP is strongly reduced, on a logarithmic curve (never immune, never killed: always at least 1 HP left).
/// Insta-kill effects bring him to the threshold instead. Reaching the threshold changes his intent
/// (<see cref="SuperbossMonster.OnThresholdReached"/>); he removes this power himself in his next move.
/// The health bar shows the threshold as a gray segment (Visuals/BossThresholdSegment.cs).
/// </summary>
public class BossPower : StsGunvoltCopenPower
{
    public const decimal ThresholdFraction = 1m / 3m;

    /// <summary>
    /// How hard the reduction bites, as a fraction of max HP: past the threshold, every such amount of HP he still loses
    /// takes about e times more damage than the one before.
    /// </summary>
    private const double Softness = 0.04;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => ModelDb.Power<MinionPower>().PackedIconPath;
    public override string CustomBigIconPath => ImageHelper.GetImagePath("powers/minion_power.png");

    /// <summary>The HP the reduction starts at.</summary>
    public static int Threshold(Creature creature) => (int)Math.Ceiling(creature.MaxHp * ThresholdFraction);

#if STS2_BETA
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
#endif
    {
        if (target != Owner || amount <= 0m) return amount;
        var hp = (double)Owner.CurrentHp;
        var threshold = (double)Threshold(Owner);
        var full = Math.Max(0.0, hp - threshold);
        if ((double)amount <= full) return amount;

        // Below the threshold, HP follows c * ln(1 + x / c) of the damage x taken past it
        var c = Math.Max(1.0, Owner.MaxHp * Softness);
        var depth = Math.Max(0.0, threshold - hp);
        var taken = c * (Math.Exp(depth / c) - 1.0) + ((double)amount - full);
        var newHp = threshold - c * Math.Log(1.0 + taken / c);
        var lost = Math.Floor(hp - Math.Max(1.0, newHp));
        return (decimal)Math.Max(Math.Min(full, (double)amount), lost);
    }

    public override bool ShouldDie(Creature creature) => creature != Owner;

    /// <summary>An insta-kill (Kill, which skips the HP loss hooks): back to the threshold.</summary>
    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner) return;
        Flash();
        await CreatureCmd.SetCurrentHp(Owner, Math.Max(1, Threshold(Owner)));
        CheckThreshold();
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Owner && delta < 0m) CheckThreshold();
        return Task.CompletedTask;
    }

    private void CheckThreshold()
    {
        if (Owner.IsAlive && Owner.CurrentHp <= Threshold(Owner) && Owner.Monster is SuperbossMonster boss)
        {
            boss.OnThresholdReached();
        }
    }
}
