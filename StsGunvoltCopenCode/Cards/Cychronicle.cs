using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Multiplayer only. Lumen and Lola Sing for every player for 4 (6) turns: draw a card now and at the start of each
/// turn after (<see cref="CychroniclePower"/>).
/// </summary>
public class Cychronicle() : GvcCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 4M), new CardsVar(1)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        foreach (var creature in combatState.PlayerCreatures.Where(c => c.IsAlive && c.Player != null).ToList())
        {
            await PowerCmd.Apply<CychroniclePower>(choiceContext, creature, DynamicVars["Turns"].BaseValue,
                Owner.Creature, this);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, creature.Player!);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(2M);
}
