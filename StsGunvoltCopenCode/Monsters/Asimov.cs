using MegaCrit.Sts2.Core.Entities.Cards;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Monsters;

/// <summary>
/// Azure Striker Asimov, the singleplayer superboss (sheet "Boss: Asimov"). Based on Aeonglass (Act 3 boss), a bit
/// harder. Values are first guesses (⚠️ todo: tune).
/// <list type="bullet">
/// <item>Starts with Boss, <see cref="StartingStats"/> Strength and Dexterity, <see cref="PrevasionPower"/> and
/// <see cref="GreedSnatcherPower"/>.</item>
/// <item>Voltaic Shot (big hit + Block) → Lightning Rush (2 hits) → Charge (buff turn: +1 Strength and Dexterity,
/// his power-up animation and a Crashbolt striking him) → Voltaic Shot...</item>
/// <item>At the Boss threshold, "???": Septimal Surge (cut-in), Strength and Dexterity doubled, Plating equal to their
/// sum, Boss removed. Then his biggest attacks are Gunvolt's skills, with his cut-in (the skill's name and chant) and
/// their animations: Astrasphere (3 hits) → Luxcalibur (big hit) → Crashbolt (3 hits, a bolt on each) → Charge → ...
/// While his Plating holds he doesn't Block, and he deals <see cref="PlatedDamageBonus"/> more damage; once it's gone,
/// Luxcalibur also Blocks.</item>
/// <item>Fully Blocking an attack plays Gunvolt's EP absorb afterimages on him.</item>
/// </list>
/// </summary>
public class Asimov : SuperbossMonster
{
    public const int StartingStats = 3;
    public const decimal PlatedDamageBonus = 1.25m;

    public override string AssetName => "asimov";
    public override Color CutinColor => new("3fb6ff");
    public override Vector2 CutinFace => new(0.53f, 0.37f);

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 590, 560);
    public override int MaxInitialHp => MinInitialHp;

    // Phase 1
    private static int ShotDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 24, 20);
    private const int ShotBlock = 25;
    private static int RushDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);
    private const int RushHits = 2;
    private const int ChargeStats = 1;

    // Phase 2
    private static int AstrasphereDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 7, 6);
    private const int AstrasphereHits = 3;
    private static int LuxcaliburDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 30, 26);
    private const int LuxcaliburBlock = 20;
    private static int CrashboltDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 9, 8);
    private const int CrashboltHits = 3;

    private bool IsPlated => Creature.HasPower<PlatingPower>();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = new MoveState("VOLTAIC_SHOT_MOVE", VoltaicShot, new SingleAttackIntent(ShotDamage), new DefendIntent());
        var rush = new MoveState("LIGHTNING_RUSH_MOVE", LightningRush, new MultiAttackIntent(RushDamage, RushHits));
        var charge = new MoveState("CHARGE_MOVE", Charge, new BuffIntent());

        SurgeState = new MoveState("SEPTIMAL_SURGE_MOVE", SurgeMove, new UnknownIntent());
        var astrasphere = new MoveState("ASTRASPHERE_MOVE", Astrasphere, new MultiAttackIntent(AstrasphereDamage, AstrasphereHits));
        var luxcaliburBranch = new ConditionalBranchState("LUXCALIBUR_BRANCH");
        var luxcalibur = new MoveState("LUXCALIBUR_MOVE", _ => Luxcalibur(false), new SingleAttackIntent(LuxcaliburDamage));
        var luxcaliburGuard = new MoveState("LUXCALIBUR_GUARD_MOVE", _ => Luxcalibur(true),
            new SingleAttackIntent(LuxcaliburDamage), new DefendIntent());
        var crashbolt = new MoveState("CRASHBOLT_MOVE", Crashbolt, new MultiAttackIntent(CrashboltDamage, CrashboltHits));
        var surgedCharge = new MoveState("SURGED_CHARGE_MOVE", Charge, new BuffIntent());

        shot.FollowUpState = rush;
        rush.FollowUpState = charge;
        charge.FollowUpState = shot;

        SurgeState.FollowUpState = astrasphere;
        astrasphere.FollowUpState = luxcaliburBranch;
        luxcaliburBranch.AddState(luxcalibur, () => IsPlated);
        luxcaliburBranch.AddState(luxcaliburGuard, () => !IsPlated);
        luxcalibur.FollowUpState = crashbolt;
        luxcaliburGuard.FollowUpState = crashbolt;
        crashbolt.FollowUpState = surgedCharge;
        surgedCharge.FollowUpState = astrasphere;

        return new MonsterMoveStateMachine(
            [shot, rush, charge, SurgeState, astrasphere, luxcaliburBranch, luxcalibur, luxcaliburGuard, crashbolt, surgedCharge],
            shot);
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<StrengthPower>(context, Creature, StartingStats, Creature, null);
        await PowerCmd.Apply<DexterityPower>(context, Creature, StartingStats, Creature, null);
        await PowerCmd.Apply<PrevasionPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<GreedSnatcherPower>(context, Creature, 1m, Creature, null);
    }

    private IReadOnlyList<Creature> LivingPlayers =>
        CombatState?.Players.Select(p => p.Creature).Where(c => c.IsAlive).ToList() ?? [];

    private async Task VoltaicShot(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(ShotDamage).FromMonster(this)
            .WithAttackerAnim("Attack", 0.45f)
            .WithHitFx("vfx/vfx_attack_lightning", ModSfx.Electricity)
            .Execute(null);
        await CreatureCmd.GainBlock(Creature, ShotBlock, ValueProp.Move, null);
    }

    /// <summary>His Flashfield comes on and he rams into the player, both hits on impact.</summary>
    private async Task LightningRush(IReadOnlyList<Creature> targets)
    {
        Task Strike() => DamageCmd.Attack(RushDamage).WithHitCount(RushHits).FromMonster(this)
            .WithHitFx("vfx/vfx_attack_lightning", ModSfx.Electricity)
            .Execute(null);
        if (LivingPlayers.FirstOrDefault() is { } target) await SkillFx.AsimovFlashRam(Creature, target, Strike);
        else await Strike();
    }

    /// <summary>Buff turn: his power-up animation, a Crashbolt crashes on him, +1 Strength and Dexterity.</summary>
    private async Task Charge(IReadOnlyList<Creature> targets)
    {
        _ = CreatureCmd.TriggerAnim(Creature, "Cast", 0f);
        await Cmd.CustomScaledWait(0.2f, 0.35f);
        SkillFx.CrashboltStrike(Creature);
        ModSfx.Play(ModSfx.Electricity);
        await Cmd.CustomScaledWait(0.2f, 0.4f);
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<StrengthPower>(context, Creature, ChargeStats, Creature, null);
        await PowerCmd.Apply<DexterityPower>(context, Creature, ChargeStats, Creature, null);
    }

    protected override async Task OnSurge()
    {
        PlayAnimation(Creature, "cast");
        SkillFx.CrashboltStrike(Creature);
        var context = new ThrowingPlayerChoiceContext();
        var strength = Creature.GetPower<StrengthPower>()?.Amount ?? 0;
        var dexterity = Creature.GetPower<DexterityPower>()?.Amount ?? 0;
        if (strength > 0) await PowerCmd.Apply<StrengthPower>(context, Creature, strength, Creature, null);
        if (dexterity > 0) await PowerCmd.Apply<DexterityPower>(context, Creature, dexterity, Creature, null);
        var plating = Math.Max(0, strength * 2) + Math.Max(0, dexterity * 2);
        if (plating > 0) await PowerCmd.Apply<PlatingPower>(context, Creature, plating, Creature, null);
        await PowerCmd.Apply<AsimovSeptimalSurgePower>(context, Creature, 1m, Creature, null);
    }

    // ── Gunvolt's skills ─────────────────────────────────────────────────────

    private async Task Astrasphere(IReadOnlyList<Creature> targets)
    {
        var (title, chant) = SkillOf<Cards.Astrasphere>();
        await PlayCutin(title, chant);
        _ = CreatureCmd.TriggerAnim(Creature, "Cast", 0f);
        await SkillFx.Astrasphere(Creature, LivingPlayers);
        await DamageCmd.Attack(AstrasphereDamage).WithHitCount(AstrasphereHits).FromMonster(this)
            .WithHitFx("vfx/vfx_attack_lightning", ModSfx.Electricity)
            .Execute(null);
    }

    private async Task Luxcalibur(bool guard)
    {
        var (title, chant) = SkillOf<Cards.Luxcalibur>();
        await PlayCutin(title, chant);
        _ = CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
        if (LivingPlayers.FirstOrDefault() is { } target) await SkillFx.Luxcalibur(Creature, target);
        await DamageCmd.Attack(LuxcaliburDamage).FromMonster(this)
            .WithHitFx("vfx/vfx_attack_slash", ModSfx.Electricity)
            .Execute(null);
        if (!guard) return;
        await CreatureCmd.GainBlock(Creature, LuxcaliburBlock, ValueProp.Move, null);
    }

    private async Task Crashbolt(IReadOnlyList<Creature> targets)
    {
        var (title, chant) = SkillOf<Cards.Crashbolt>();
        await PlayCutin(title, chant);
        _ = CreatureCmd.TriggerAnim(Creature, "Cast", 0f);
        await SkillFx.CrashboltCharge(Creature, behind: 1f);
        for (var i = 0; i < CrashboltHits; i++)
        {
            var players = LivingPlayers;
            if (players.Count == 0 || Creature.IsDead) break;
            foreach (var player in players) SkillFx.CrashboltStrike(player);
            await DamageCmd.Attack(CrashboltDamage).FromMonster(this)
                .WithHitFx("vfx/vfx_attack_lightning", ModSfx.Electricity)
                .Execute(null);
        }
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, MegaCrit.Sts2.Core.Entities.Cards.CardPlay? cardPlay) =>
        dealer == Creature && Surged && IsPlated && props.IsPoweredAttack() ? PlatedDamageBonus : 1m;

    /// <summary>A fully Blocked attack: Gunvolt's EP absorb afterimages on him.</summary>
    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Creature || !result.WasFullyBlocked || result.BlockedDamage <= 0) return Task.CompletedTask;
        if (NCombatRoom.Instance?.GetCreatureNode(Creature)?.Visuals is { } visuals) DuoVisuals.PlayAfterimages(visuals);
        return Task.CompletedTask;
    }
}
