using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Image Pulse: Copen. At the end of your turn, gain 2 (3) Block and 20 (30) Kudos.</summary>
public class IpKohaku() : ImagePulseCard(1, CardRarity.Common)
{
    public override bool UsesKudos => true;

    public override DuoMember? PulseMember => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Apex)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(2M, ValueProp.Unpowered),
        new DynamicVar("Kudos", 20M),
    ];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKohakuPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        Benefit(Owner, power);

    public override bool SharesAtTurnEnd => true;

    public override Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart) => turnStart ? Task.CompletedTask : Benefit(beneficiary, power);

    private async Task Benefit(Player player, ImagePulsePower power)
    {
        await CreatureCmd.GainBlock(player.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
        EpKudos.GainKudos(player, DynamicVars["Kudos"].IntValue, power.Title.GetFormattedText());
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(1M);
        DynamicVars["Kudos"].UpgradeValueBy(10M);
    }
}
