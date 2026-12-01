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

/// <summary>Oversurge. Copen's Attacks consume 10 EP but deal 1 more damage. Per level: +1 damage.</summary>
public class ArcUnleash() : OversurgeCard(1, CardType.Power, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromPower<ArcUnleashPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 1M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<ArcUnleashPower>(choiceContext, Owner.Creature, DynamicVars["Damage"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(1M);
}
