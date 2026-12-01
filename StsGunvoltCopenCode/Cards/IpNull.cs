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

/// <summary>Image Pulse: Copen. At the end of your turn, enemies with Razor Sliced lose 2 (3) HP.</summary>
public class IpNull() : ImagePulseCard(1, CardRarity.Common)
{
    public override DuoMember? PulseMember => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<RazorSlicedPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HpLoss", 2M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpNullPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    public override async Task TriggerPulse(PlayerChoiceContext choiceContext, ImagePulsePower power)
    {
        if (Owner.Creature.CombatState is not { } combatState) return;
        foreach (var enemy in combatState.HittableEnemies.Where(e => e.HasPower<RazorSlicedPower>()).ToList())
        {
            await CreatureCmd.Damage(choiceContext, enemy, DynamicVars["HpLoss"].BaseValue,
                ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature, null, null);
        }
    }

    protected override void OnUpgrade() => DynamicVars["HpLoss"].UpgradeValueBy(1M);
}
