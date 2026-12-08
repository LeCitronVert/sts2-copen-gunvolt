using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Gunvolt's Tag: Tagged enemies deal 1 less attack damage per Tag, up to <see cref="MaxTags"/> Tags, and Gunvolt's attacks
/// on them give Block equal to the unblocked damage dealt (<see cref="AfterDamageReceived"/>); when that hit isn't from a
/// card that applies Tags (<see cref="Cards.GvcCard.AppliesTags"/>), the enemy then loses 1 Tag.
/// Playing an Oversurge Attack or Skill consumes every Tag (<see cref="Singletons.DuoCombatSingleton.BeforeCardPlayed"/>),
/// except those that apply Tags, and unless its owner has Angelic Adept, which also makes each Tag lower the damage by 10% per stack.
/// Loses 1 at the start of the enemy's turn unless the enemy got Razor Sliced or Tag that turn (<see cref="IDecayingEnemyPower"/>).
/// </summary>
public class TagPower : StsGunvoltCopenPower, IDecayingEnemyPower
{
    public const int MaxTags = 3;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public bool AppliedThisTurn { get; set; }

    /// <summary>Angelic Adept: -10% damage per Tag per stack (all players' stacks count).</summary>
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || Owner.CombatState is not { } combatState) return 1m;
        var adept = combatState.Players.Sum(p => p.Creature.GetPower<AngelicAdeptPower>()?.Amount ?? 0);
        if (adept <= 0) return 1m;
        return Math.Max(0m, 1m - AngelicAdeptPower.ReductionPerTag * adept * Amount);
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack()) return 0m;
        return -Amount;
    }

    /// <summary>
    /// Gunvolt's attacks on this enemy: Block equal to the unblocked damage dealt. Only the duo's Gunvolt (Tagged-In);
    /// Copen and other characters don't get Block from Tag. A hit from a card that doesn't apply Tags costs 1 Tag.
    /// </summary>
    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0 || !props.IsPoweredAttack()) return;
        if (dealer?.Player is not { } player || dealer != player.Creature) return;
        if (!DuoSave.IsDuo(player) || DuoSave.Active(player) != DuoMember.Gunvolt) return;
        Flash();
        await CreatureCmd.GainBlock(dealer, result.UnblockedDamage, ValueProp.Unpowered, null);
        if (cardSource is not Cards.GvcCard { AppliesTags: true }) await PowerCmd.Decrement(this);
    }

    /// <summary>Caps the Tags at <see cref="MaxTags"/>.</summary>
    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner || canonicalPower is not TagPower || amount <= 0m) return false;
        modifiedAmount = Math.Min(amount, Math.Max(0, MaxTags - Amount));
        return modifiedAmount != amount;
    }
}
