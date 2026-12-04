using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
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
/// EP All: heal HP equal to EP/10. Per level: +1 HP. Once used, it sits out your next <see cref="RestFights"/> fights
/// (<see cref="DuoSave.GalvanicPatchRest"/>): removed from combat before the first hand is drawn.
/// </summary>
public class GalvanicPatch() : OversurgeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public const int RestFights = 3;

    public override bool SpendsAllEp => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("HealAmount").WithMultiplier((card, _) => ((GalvanicPatch)card).EpPreview / 10),
        new DynamicVar("Fights", RestFights),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ModSfx.Play(ModSfx.GalvanicPatch);
        SkillFx.GalvanicPatch(Owner.Creature);
        var heal = DynamicVars.CalculationBase.BaseValue + EpSpent / 10;
        if (heal > 0) await CreatureCmd.Heal(Owner.Creature, heal);
        DuoSave.GalvanicPatchRest[Owner] = RestFights;
    }

    /// <summary>Resting: out of this fight before the first hand (and one fight fewer to go).</summary>
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner || combatState.RoundNumber != 1 || DuoSave.GalvanicPatchRest[Owner] <= 0) return;
        if (Pile?.Type is not (PileType.Draw or PileType.Hand)) return;
        DuoSave.GalvanicPatchRest[Owner]--;
        await CardPileCmd.RemoveFromCombat(this, skipVisuals: true);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1M);
}
