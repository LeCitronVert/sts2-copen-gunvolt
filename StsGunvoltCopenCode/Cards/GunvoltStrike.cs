using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Gunvolt's Strikes (the Gunvolt 1 darts): Tag-In Gunvolt, Strike tag (Memoria of He doubles them), most apply Tag.
/// </summary>
public abstract class GunvoltStrike(int cost, CardRarity rarity, TargetType target)
    : GvcCard(cost, CardType.Attack, rarity, target)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    /// <summary>How many Tags the card applies ("Tag X."), 0 for none.</summary>
    protected virtual decimal TagCount => 1M;

    public override bool AppliesTags => TagCount > 0;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        TagCount > 0 ? [HoverTipFactory.FromPower<TagPower>()] : [];

    protected async Task ApplyTags(PlayerChoiceContext choiceContext, IEnumerable<Creature> enemies)
    {
        var alive = enemies.Where(e => e.IsAlive).Distinct().ToList();
        if (TagCount <= 0 || alive.Count == 0) return;
        await PowerCmd.Apply<TagPower>(choiceContext, alive, TagCount, Owner.Creature, this);
    }

    protected Task<AttackCommand> Hit(PlayerChoiceContext choiceContext, CardPlay play, Creature target, decimal damage) =>
        DamageCmd.Attack(damage)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_lightning", ModSfx.GvShoot)
            .Execute(choiceContext);
}
