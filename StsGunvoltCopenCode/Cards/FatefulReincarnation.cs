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
/// Tags-In Gunvolt. Lumen sings for Gunvolt for 3 turns: he deals double damage, uses no EP and can't lose HP. When it
/// ends, Gunvolt is KO'd and plays Vanishing World, which kills EVERYONE (<see cref="FatefulReincarnationPower"/>).
/// Plays Lumen's Anthem cut-in. Upgrade: Retain.
/// </summary>
public class FatefulReincarnation() : GvcCard(0, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;
    public override DuoMember? CutinMember => DuoMember.Gunvolt;
    public override bool ForceCutin => true;
    protected override bool ShouldPlayCutin(CardPlay play) => true;

    protected override (string Art, Vector2 Face, Color Color)? CutinArt =>
        ("lumen", new Vector2(0.47f, 0.29f), new Color("4fd8ff"));

    /// <summary>Lumen's Anthem: the cut-in reads "Anthem", like her Anthem's.</summary>
    protected override string? CutinSkillName =>
        new MegaCrit.Sts2.Core.Localization.LocString("powers", "STSGUNVOLTCOPEN-ANTHEM_POWER.title").GetFormattedText();

    protected override float CutinFinalHold => 1f;

    /// <summary>Her song starts, then the cut-in a moment later.</summary>
    protected override async Task BeforeCutin()
    {
        SongMusic.PlayEarly("fateful_reincarnation");
        await Cmd.Wait(1.2f);
    }

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<FatefulReincarnationPower>(), HoverTipFactory.FromCard<VanishingWorld>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 3M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<FatefulReincarnationPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
