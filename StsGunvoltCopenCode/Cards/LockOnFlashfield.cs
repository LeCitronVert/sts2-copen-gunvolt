using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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

/// <summary>
/// Oversurge. Same as Flashfield, upgraded only for Block; after upgrading another Oversurge card, this one is
/// upgraded once too (<see cref="LockOnFlashfieldUpgradePatch"/>).
/// </summary>
public class LockOnFlashfield() : OversurgeCard(0, CardType.Skill, CardRarity.Ancient, TargetType.Self),
    IReturnsToHandUnlessOverheated
{
    public override DuoMember? CutinMember => null;

    public override bool AppliesTags => true;

    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<TagPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(7M, ValueProp.Move),
        new DynamicVar(EpVar, 20M),
        new DynamicVar("Tags", 1M),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        SkillFx.Flashfield(Owner.Creature);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (CombatState is { } combatState)
        {
            await PowerCmd.Apply<TagPower>(choiceContext, combatState.HittableEnemies, DynamicVars["Tags"].BaseValue,
                Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2M);
}
