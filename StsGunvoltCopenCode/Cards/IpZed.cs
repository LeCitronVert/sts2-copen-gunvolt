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

/// <summary>
/// Image Pulse. End of turn: heal 3 (4) HP if below 30% HP. Start of turn: remove 3 (4) Block from ALL enemies with
/// Block, then gain 3 (4) Vigor and 3 (4) Block.
/// </summary>
public class IpZed() : ImagePulseCard(2, CardRarity.Rare)
{
    private const decimal LowHp = 0.3m;

    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnStart => true;
    public override bool TriggersAtTurnEnd => Owner.Creature.CurrentHp < Owner.Creature.MaxHp * LowHp;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(3M),
        new DynamicVar("BlockLoss", 3M),
        new PowerVar<VigorPower>(3M),
        new BlockVar(3M, ValueProp.Unpowered),
    ];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpZedPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (Owner.Creature.CurrentHp < Owner.Creature.MaxHp * LowHp)
        {
            await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        }
    }

    public override async Task TriggerPulseTurnStart(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (Owner.Creature.CombatState is { } combatState)
        {
            foreach (var enemy in combatState.HittableEnemies.Where(e => e.Block > 0).ToList())
            {
                await CreatureCmd.LoseBlock(choiceContext, enemy, DynamicVars["BlockLoss"].BaseValue, Owner.Creature);
            }
        }
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue,
            Owner.Creature, null);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
    }

    // Mission Control: the heal, Vigor and Block (the Block removal is on the enemies)
    public override bool SharesAtTurnStart => true;
    public override bool SharesAtTurnEnd => true;

    public override async Task SharePulse(PlayerChoiceContext choiceContext, ImagePulsePower power, Player beneficiary,
        bool turnStart)
    {
        var creature = beneficiary.Creature;
        if (!turnStart)
        {
            if (creature.CurrentHp < creature.MaxHp * LowHp) await CreatureCmd.Heal(creature, DynamicVars.Heal.BaseValue);
            return;
        }
        await PowerCmd.Apply<VigorPower>(choiceContext, creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, null);
        await CreatureCmd.GainBlock(creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Heal.UpgradeValueBy(1M);
        DynamicVars["BlockLoss"].UpgradeValueBy(1M);
        DynamicVars["VigorPower"].UpgradeValueBy(1M);
        DynamicVars.Block.UpgradeValueBy(1M);
    }
}
