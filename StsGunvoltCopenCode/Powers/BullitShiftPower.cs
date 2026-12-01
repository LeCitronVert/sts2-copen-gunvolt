using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Bullit Shift: every 3 Razor Sliced applied give this power's amount of Strength to Copen instead of 1 Vulnerable to
/// the enemy (<see cref="Helpers.RazorHelper"/>), up to <see cref="TriggersPerTurn"/> times per turn. Past that, the
/// Razor Sliced are still consumed but give nothing.
/// </summary>
public class BullitShiftPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public const int TriggersPerTurn = 2;

    /// <summary>Strength gains already given this turn.</summary>
    public int TriggersThisTurn { get; set; }

    /// <summary>How many of <paramref name="triggers"/> still give Strength this turn (and counts them).</summary>
    public int Take(int triggers)
    {
        var allowed = Math.Clamp(TriggersPerTurn - TriggersThisTurn, 0, triggers);
        TriggersThisTurn += allowed;
        return allowed;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner) TriggersThisTurn = 0;
        return Task.CompletedTask;
    }
}
