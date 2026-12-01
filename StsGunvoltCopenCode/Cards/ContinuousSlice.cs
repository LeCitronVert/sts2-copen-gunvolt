using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>X cost. Tags-In Copen. Deal 5 Razor damage X (X+1) times (each hit applies its own Razor Sliced).</summary>
public class ContinuousSlice() : GvcCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Razor];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<RazorSlicedPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5M, ValueProp.Move),
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar("HitAmount").WithMultiplier((card, _) => PreviewX(card)),
    ];

    /// <summary>Preview: X = current energy, after X modifiers.</summary>
    private static int PreviewX(CardModel card) =>
        card.CombatState == null ? 0 : Hook.ModifyXValue(card.CombatState, card, card.Owner.PlayerCombatState?.Energy ?? 0);

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var hits = ResolveEnergyXValue() + DynamicVars.CalculationBase.IntValue;
        for (var i = 0; i < hits && play.Target.IsAlive; i++)
        {
            await RazorHelper.RazorAttack(choiceContext, this, play, play.Target, DynamicVars.Damage.BaseValue);
        }
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1M);
}
