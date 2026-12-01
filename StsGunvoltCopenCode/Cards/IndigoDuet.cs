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
/// Lumen and Lola sing for 4 turns: whoever Tags-In gains 1 (2) Strength and 1 Dexterity (<see cref="IndigoDuetPower"/>).
/// </summary>
public class IndigoDuet() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromKeyword(GvcKeywords.TagIn), HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Turns", 4M), new DynamicVar("Strength", 1M), new DynamicVar("Dexterity", IndigoDuetPower.Dexterity)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PowerCmd.Apply<IndigoDuetPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);
        if (Owner.Creature.GetPower<IndigoDuetPower>() is { } duet)
        {
            duet.Strength = Math.Max(duet.Strength, DynamicVars["Strength"].IntValue);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Strength"].UpgradeValueBy(1M);
}
