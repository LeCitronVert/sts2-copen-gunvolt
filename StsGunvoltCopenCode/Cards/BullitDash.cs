using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Tags-In Copen. ApeX 100: deal 3 (6) damage. Put a random Tag-In: Copen card from your Draw Pile into your hand;
/// it costs 1 less this combat. Played by another character, any card of the Draw Pile qualifies.
/// </summary>
public class BullitDash() : GvcCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    /// <summary>No skill cut-in: the one ApeX skill without a cut-in.</summary>
    public override DuoMember? CutinMember => null;

    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<CardKeyword> CardKeywords => [GvcKeywords.Razor];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(3M, ValueProp.Move),
        new DynamicVar(ApexVar, 100M),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        // Copen dashes into the enemy: the damage lands on impact
        await SkillFx.BullitDash(Owner.Creature, target, async () =>
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, play)
                .Targeting(target)
                .WithHitFx("vfx/vfx_attack_blunt")
                .Execute(choiceContext);
        });

        var candidates = PileType.Draw.GetPile(Owner).Cards
            .Where(c => !DuoSave.IsDuo(Owner) || c is GvcCard { TagsIn: DuoMember.Copen })
            .ToList();
        if (Owner.RunState.Rng.CombatCardGeneration.NextItem(candidates) is not { } card) return;
        await CardPileCmd.Add(card, PileType.Hand);
        card.EnergyCost.AddThisCombat(-1, reduceOnly: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3M);
    }
}
