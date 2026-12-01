using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Oversurge. Tags-In Gunvolt. EP 20: gain 7 Block, apply 1 Tag to ALL enemies. If not in Overheat after playing it,
/// it returns to your hand (<see cref="Singletons.DuoCombatSingleton.ModifyCardPlayResultLocation"/>).
/// Each Oversurge level: +2 Block and +2 EP.
/// </summary>
public class Flashfield() : GvcCard(0, CardType.Skill, CardRarity.Basic, TargetType.Self), IReturnsToHandUnlessOverheated
{
    /// <summary>No skill cut-in: the one Oversurge skill without a cut-in.</summary>
    public override DuoMember? CutinMember => null;

    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    public override bool IsOversurge => true;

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
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (CombatState is { } combatState)
        {
            await PowerCmd.Apply<TagPower>(choiceContext, combatState.HittableEnemies, DynamicVars["Tags"].BaseValue,
                Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2M);
        DynamicVars[EpVar].UpgradeValueBy(2M);
    }
}

/// <summary>Cards that go back to the hand after being played, unless their owner is Overheated.</summary>
public interface IReturnsToHandUnlessOverheated;
