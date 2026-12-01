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

/// <summary>Anchor Nexus (Copen): attacking an enemy without Block deals <c>Amount</c> more damage.</summary>
public class AnchorNexusPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || target is not { IsEnemy: true } || target.Block > 0) return 0m;
        return Amount;
    }
}

/// <summary>Photon Detonator: this turn, every attack hit also makes the enemy lose <c>Amount</c> HP (an explosion).</summary>
public class PhotonDetonatorPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || !target.IsEnemy || target.IsDead || !props.IsPoweredAttack()) return;
        Flash();
        SkillFx.PlayOn(target, "astrasphere_hit", 24f, 2.2f);
        await CreatureCmd.Damage(choiceContext, target, Amount, ValueProp.Unblockable | ValueProp.Unpowered, Owner,
            null, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) await PowerCmd.Remove(this);
    }
}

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

/// <summary>
/// Beyond the Blue (Lumen's Song, Gunvolt): +1 energy at the start of each of your turns, for <c>Amount</c> turns
/// (the card gives the first one). Paused while Gunvolt is Tagged out; its song plays meanwhile (<see cref="SongMusic"/>).
/// </summary>
public class BeyondTheBluePower : TurnsPower
{
    public override PowerType Type => PowerType.Buff;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Amount <= 0) return;
        Flash();
        await PlayerCmd.GainEnergy(1m, player);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}
