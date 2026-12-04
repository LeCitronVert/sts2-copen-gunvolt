using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Tags-In Copen. EX Skill. Gain 2 Strength, plus 1 (2) per 100 Kudos. At the end of your turn, add a random curse to
/// your hand with Retain (<see cref="DarknessTriggerPower"/>). Lola's Darkness Trigger form, and her cut-in in purple
/// (always played, though it has no chant).
/// </summary>
public class DarknessTrigger() : GvcCard(0, CardType.Power, CardRarity.Ancient, TargetType.Self)
{
    public override bool UsesKudos => true;

    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    // No chant, but its cut-in always plays
    public override bool ForceCutin => true;

    protected override (string Art, Vector2 Face, Color Color)? CutinArt =>
        ("lola_darkness", new Vector2(0.56f, 0.36f), new Color("5b1a99"));

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex, GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DarknessTriggerPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(2M),
        new CalculationExtraVar(1M),
        new CalculatedVar("StrengthGain").WithMultiplier((card, _) => EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / 100),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var strength = DynamicVars.CalculationBase.BaseValue
                       + DynamicVars.CalculationExtra.BaseValue * (EpKudos.Get(Owner).Kudos / 100);
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, strength, Owner.Creature, this);
        await PowerCmd.Apply<DarknessTriggerPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationExtra.UpgradeValueBy(1M);
}
