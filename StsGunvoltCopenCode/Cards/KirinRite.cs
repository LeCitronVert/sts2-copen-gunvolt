using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Kirin's Rites: deal damage to ALL enemies. Tokens, Exhaust. Each plays its own animation
/// (<see cref="KirinRiteFx"/>), which deals the damage when her blade lands.
/// </summary>
public abstract class KirinRite(int damage, int upgrade) : GvcCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    // Only ever created by their own effect: never offered by random generation
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(damage, ValueProp.Move)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;

        async Task Strike() =>
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, play)
                .TargetingAllOpponents(combatState)
                .WithNoAttackerAnim()
                .WithHitFx(HitVfx, HitSfx)
                .Execute(choiceContext);

        await Perform(Owner.Creature, combatState.HittableEnemies, Strike);
    }

    /// <summary>On each enemy when the damage lands.</summary>
    protected abstract string HitVfx { get; }

    /// <summary>Played when the damage lands.</summary>
    protected virtual string? HitSfx => ModSfx.SwordSheath;

    /// <summary>Her animation; calls <paramref name="strike"/> (the damage) once, when it lands.</summary>
    protected abstract Task Perform(Creature owner, IReadOnlyList<Creature> enemies, Func<Task> strike);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(upgrade);
}
