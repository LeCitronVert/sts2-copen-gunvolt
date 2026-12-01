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

/// <summary>Image Pulse. End of every odd turn: 1 (2) Weak to ALL enemies. Start of every even turn: gain 1 (2) Vigor.</summary>
public class IpZonda() : ImagePulseCard(2, CardRarity.Common)
{
    public override DuoMember? PulseMember => null;

    private bool OddTurn => (Owner.Creature.CombatState?.RoundNumber ?? 1) % 2 == 1;

    public override bool TriggersAtTurnEnd => OddTurn;
    public override bool TriggersAtTurnStart => !OddTurn;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VigorPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<WeakPower>(1M), new PowerVar<VigorPower>(1M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpZondaPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (Owner.Creature.CombatState is not { } combatState) return;
        await PowerCmd.Apply<WeakPower>(choiceContext, combatState.HittableEnemies, DynamicVars["WeakPower"].BaseValue,
            Owner.Creature, null);
    }

    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power) =>
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);

    // Mission Control: male Zonda's Vigor (the Weak is on the enemies)
    public override bool SharesAtTurnStart => !OddTurn;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        if (!turnStart || OddTurn) return;
        await PowerCmd.Apply<VigorPower>(choiceContext, beneficiary.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["WeakPower"].UpgradeValueBy(1M);
        DynamicVars["VigorPower"].UpgradeValueBy(1M);
    }
}
