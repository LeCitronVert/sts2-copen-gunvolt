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

/// <summary>Tags-In Gunvolt. Lumen sings for 4 (6) turns: Gunvolt's Strikes deal double damage.</summary>
public class MemoriaOfHe() : GvcCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Song];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<MemoriaOfHePower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 4M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<MemoriaOfHePower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(2M);
}
