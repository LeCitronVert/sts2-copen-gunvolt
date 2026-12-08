using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Vanishing World (Status, played by Fateful Reincarnation): kills EVERYONE, players first. Death prevention still
/// works (Fairy in a Bottle, Anthem...). A game over from it goes straight back to the title
/// (<see cref="SkillFx.SkipGameOverScreen"/>); otherwise the screen slowly comes back to normal.
/// </summary>
public class VanishingWorld() : GvcCard(0, CardType.Status, CardRarity.Status, TargetType.None)
{
    // Only ever created by their own effect: never offered by random generation
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override bool HasUpgrade => false;

    // Never played by hand, only auto-played (the Unplayable keyword would stop the auto-play too)
    protected override bool IsPlayable => false;

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        var title = TitleLocString.GetFormattedText().ToUpperInvariant();
        var scene = await SkillFx.VanishingWorld(Owner.Creature, DuoSave.IsDuo(Owner), title);

        // Players first: once the enemies are all dead the fight is over and nobody else can die
        var everyone = combatState.PlayerCreatures.Where(c => c.IsAlive)
            .Concat(combatState.Enemies.Where(c => c.IsAlive))
            .ToList();
        SkillFx.SkipGameOverScreen = true;
        try
        {
            await CreatureCmd.Kill(everyone);
        }
        finally
        {
            SkillFx.SkipGameOverScreen = false;
        }
        if (combatState.PlayerCreatures.Any(c => c.IsAlive)) await scene.Restore();
    }
}
