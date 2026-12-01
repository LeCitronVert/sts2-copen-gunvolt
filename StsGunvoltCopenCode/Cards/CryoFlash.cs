using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Tags-In Copen. Inflict Slow on ALL enemies. Exhaust. Upgrade: Innate.</summary>
public class CryoFlash() : GvcCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    // Has a skill chant, so it always plays Copen's cut-in
    public override DuoMember? CutinMember => DuoMember.Copen;
    protected override bool ShouldPlayCutin(CardPlay play) => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<SlowPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        await PowerCmd.Apply<SlowPower>(choiceContext, combatState.HittableEnemies, 1M, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
