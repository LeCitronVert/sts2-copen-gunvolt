using MegaCrit.Sts2.Core.Rooms;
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
/// Oversurge. Holds charges equal to your missing EP - 50. Kills an enemy with less HP than its charges; can only be
/// played on such an enemy. Per level: the -50 goes down by 10; once it's gone, +3 charges per level instead.
/// In Elite and Boss fights, the charges are capped at <see cref="EliteBossCapPercent"/>% of the enemy's max HP.
/// No cut-in: Gunvolt grabs the enemy and throws it into the edge of the screen (<see cref="SkillFx.VoltaicBuster"/>).
/// </summary>
public class VoltaicBuster() : OversurgeCard(3, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy), IRestrictedTarget
{
    public const int EliteBossCapPercent = 30;

    public override DuoMember? CutinMember => null;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Penalty", 50M),
        new DynamicVar("Bonus", 0M),
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("Charges").WithMultiplier((card, _) => ((VoltaicBuster)card).Charges),
        new DynamicVar("CapPercent", EliteBossCapPercent),
    ];

    /// <summary>Missing EP (none for other characters: they always have enough) - penalty + bonus.</summary>
    public int Charges
    {
        get
        {
            var missing = DuoSave.IsDuo(Owner) && CombatState != null ? EpKudos.MaxEp(Owner) - EpKudos.Get(Owner).Ep : 0;
            return Math.Max(0, missing - DynamicVars["Penalty"].IntValue + DynamicVars["Bonus"].IntValue);
        }
    }

    /// <summary>Elite and Boss fights: the charges count up to 30% of the enemy's max HP.</summary>
    private bool CapsCharges => Owner.RunState.CurrentRoom?.RoomType is RoomType.Elite or RoomType.Boss;

    public int ChargesAgainst(Creature target) =>
        CapsCharges ? Math.Min(Charges, target.MaxHp * EliteBossCapPercent / 100) : Charges;

    public bool CanKill(Creature target) => target.IsAlive && target.IsEnemy && target.CurrentHp < ChargesAgainst(target);

    public bool CanTarget(Creature target) => CanKill(target);

    protected override bool IsPlayable =>
        base.IsPlayable && (CombatState == null || CombatState.HittableEnemies.Any(CanKill));

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        // Replays and odd cases: only a valid target dies
        if (!CanKill(play.Target)) return;
        await SkillFx.VoltaicBuster(Owner.Creature, play.Target);
        await CreatureCmd.Kill(play.Target);
        SkillFx.RestoreVoltaicBusterTarget(play.Target);
    }

    protected override void OnUpgrade()
    {
        if (DynamicVars["Penalty"].IntValue > 0) DynamicVars["Penalty"].UpgradeValueBy(-10M);
        else DynamicVars["Bonus"].UpgradeValueBy(3M);
    }
}
