using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Darkness Trigger (Copen): at the end of your turn, add <c>Amount</c> random curse(s) to your hand, with Retain.
/// Lola takes her Darkness Trigger form and sings "Beyond Probability" while it's active (<see cref="DuoVisuals"/>,
/// <see cref="SongMusic"/>).
/// </summary>
public class DarknessTriggerPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.Player is not { } player || Owner.CombatState is not { } combatState)
        {
            return;
        }
        var curses = ModelDb.CardPool<CurseCardPool>()
            .GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .Where(c => c.CanBeGeneratedByModifiers)
            .OrderBy(c => c.Id)
            .ToList();
        if (curses.Count == 0) return;
        Flash();
        for (var i = 0; i < Amount; i++)
        {
            var curse = combatState.CreateCard(player.RunState.Rng.CombatCardGeneration.NextItem(curses)!, player);
            CardCmd.ApplyKeyword(curse, CardKeyword.Retain);
            await CardPileCmd.AddGeneratedCardToCombat(curse, PileType.Hand, player);
        }
    }
}
