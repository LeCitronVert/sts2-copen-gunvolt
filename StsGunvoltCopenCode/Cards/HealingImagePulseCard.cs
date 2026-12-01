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

/// <summary>Image Pulse: Copen / Gunvolt. Heal 1 (2) HP at the end of every turn.</summary>
public abstract class HealingImagePulseCard(int cost, CardRarity rarity) : ImagePulseCard(cost, rarity)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(1M)];

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);

    public override bool SharesAtTurnEnd => true;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        if (!turnStart) await CreatureCmd.Heal(beneficiary.Creature, DynamicVars.Heal.BaseValue);
    }

    protected override void OnUpgrade() => DynamicVars.Heal.UpgradeValueBy(1M);
}
