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
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Tags-In Copen. EX Skill. The enemy loses Strength equal to your Kudos / 10 for 3 turns. Upgrade: Retain.
/// </summary>
public class MusesKiss() : GvcCard(3, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool UsesKudos => true;

    public override DuoMember? TagsIn => DuoMember.Copen;
    public override bool IsExSkill => true;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new DynamicVar("Turns", MusesKissPower.Duration),
        new CalculatedVar("StrengthLoss").WithMultiplier((card, _) => EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / 10),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var loss = EpKudos.Get(Owner).Kudos / 10;
        // Lola touches the enemy and a heart flies out of it
        await SkillFx.MusesKiss(Owner.Creature, target, async () =>
        {
            if (loss > 0) await PowerCmd.Apply<MusesKissPower>(choiceContext, target, loss, Owner.Creature, this);
        });
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
