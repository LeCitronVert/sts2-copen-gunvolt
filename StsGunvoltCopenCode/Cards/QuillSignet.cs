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

/// <summary>Tags-In Gunvolt. While Overheated, EP comes back twice (three times) as fast.</summary>
public class QuillSignet() : GvcCard(1, CardType.Power, CardRarity.Common, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromPower<OverheatPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Multiplier", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<QuillSignetPower>(choiceContext, Owner.Creature, DynamicVars["Multiplier"].BaseValue - 1M,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Multiplier"].UpgradeValueBy(1M);
}
