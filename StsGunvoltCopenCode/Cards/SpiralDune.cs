using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Tags-In Copen. Enemies lose 1 Strength this turn per debuff stack they have. 1 (0) cost.</summary>
public class SpiralDune() : GvcCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        // Counted first, so the Strength loss itself doesn't count
        var debuffs = combatState.HittableEnemies
            .Select(e => (Enemy: e, Count: DebuffStacks(e)))
            .Where(x => x.Count > 0)
            .ToList();
        foreach (var (enemy, count) in debuffs)
        {
            await PowerCmd.Apply<SpiralDunePower>(choiceContext, enemy, count, Owner.Creature, this);
        }
    }

    /// <summary>
    /// Every stack of every debuff (2 Weak + 3 Vulnerable = 5; a debuff without stacks counts 1). Negative Strength counts
    /// as a debuff; Muse's Kiss / Spiral Dune's own trackers don't (they mirror a Strength loss already counted).
    /// </summary>
    private static int DebuffStacks(Creature enemy) => enemy.Powers
        .Where(p => p.TypeForCurrentAmount == MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff
                    && p is not (MusesKissPower or SpiralDunePower))
        .Sum(p => Math.Max(1, (int)Math.Abs(p.Amount)));

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
