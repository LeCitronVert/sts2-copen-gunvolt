namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Razor Sliced and Tag: at the start of the enemy's turn, an enemy that got neither of them during the player's turn
/// loses 1 of each (all its Razor Sliced with Break Shift). See <see cref="Singletons.DuoCombatSingleton"/>.
/// </summary>
public interface IDecayingEnemyPower
{
    /// <summary>Set when stacks are applied; cleared once the enemy's turn has started.</summary>
    bool AppliedThisTurn { get; set; }
}
