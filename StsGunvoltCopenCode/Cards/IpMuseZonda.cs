using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Image Pulse. Anthem can no longer trigger. Reduce all incoming damage by 20% (30%).</summary>
public class IpMuseZonda() : ImagePulseCard(2, CardRarity.Rare)
{
    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<AnthemPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Percent", 20M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpMuseZondaPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Percent"].UpgradeValueBy(10M);
}
