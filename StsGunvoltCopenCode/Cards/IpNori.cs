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

/// <summary>Image Pulse: Copen. At the start of every turn, gain 2 (3) Vigor.</summary>
public class IpNori() : ImagePulseCard(1, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Copen;
    public override bool TriggersAtTurnEnd => false;
    public override bool TriggersAtTurnStart => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VigorPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(2M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpNoriPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);

    public override bool SharesAtTurnStart => true;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        if (!turnStart) return;
        await PowerCmd.Apply<VigorPower>(choiceContext, beneficiary.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);
    }

    protected override void OnUpgrade() => DynamicVars["VigorPower"].UpgradeValueBy(1M);
}
