using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Multiplayer only. Tags-In Copen. Image Pulse: Copen. When you play an EX Skill, every other player gets an
/// Ethereal copy of it in hand and half your Kudos (<see cref="IpKamizonoFamilyPower"/>). 2 (1) cost.
/// </summary>
public class IpKamizonoFamily() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override bool UsesKudos => true;

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override DuoMember? PulseMember => DuoMember.Copen;

    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.ExSkill), HoverTipFactory.FromKeyword(GvcKeywords.Apex),
         HoverTipFactory.FromKeyword(CardKeyword.Ethereal)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKamizonoFamilyPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
