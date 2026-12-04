using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
/// Tags-In Copen. Deal 14 damage, plus your Kudos / 10 (7). If it doesn't kill, lose all your Kudos.
/// </summary>
public class DoomsdayCharge() : GvcCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool UsesKudos => true;

    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Apex];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(14M),
        new ExtraDamageVar(1M),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) =>
            EpKudos.KudosAfterTagIn(card.Owner, DuoMember.Copen) / Math.Max(1, card.DynamicVars["KudosDivisor"].IntValue)),
        new DynamicVar("KudosDivisor", 10M),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_giant_horizontal_slash")
            .Execute(choiceContext);
        if (play.Target.IsAlive) EpKudos.SpendAllKudos(Owner);
    }

    protected override void OnUpgrade() => DynamicVars["KudosDivisor"].UpgradeValueBy(-3M);
}
