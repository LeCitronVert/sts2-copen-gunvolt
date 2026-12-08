using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Monsters;

/// <summary>
/// Nova, the multiplayer superboss (sheet "Boss: Nova"). Based on the Queen (Act 3 boss), a bit harder. Values are
/// first guesses (⚠️ todo: tune).
/// <list type="bullet">
/// <item>Turn 1, "???": Mind Melder (skill cut-in with its chant), on every player (<see cref="MindMelderPower"/>),
/// then he steals everyone's cards and scatters them (<see cref="SkillFx.NovaCardHeist"/>).</item>
/// <item>Then: Psychic Orbs (multi-hit) → Mind Crush (Weak + Frail on everyone, Block) → Psycho Blast (big hit) →
/// Focus (Strength) → Psychic Orbs...</item>
/// <item>At the Boss threshold, "???": Septimal Surge (<see cref="NovaSeptimalSurgePower"/>: double damage, Psycho
/// Fusion costs 1 more), Boss removed. Then: Orb Storm (5 hits) → Mind Split (3 hits + Weak) → Crushing Wave (hit +
/// Frail) → Focus (Strength + Block) → Orb Storm...</item>
/// <item>End of every players' turn: +<see cref="PsychoFusionStrength"/> Strength per player still holding a Psycho Fusion.</item>
/// </list>
/// </summary>
public class Nova : SuperbossMonster
{
    public const int PsychoFusionStrength = 3;

    private const string MindMelderMove = "MIND_MELDER_MOVE";
    private const string SurgeMoveId = "SEPTIMAL_SURGE_MOVE";

    public override string AssetName => "nova";
    public override Color CutinColor => new("b45cff");
    public override Vector2 CutinFace => new(0.42f, 0.33f);

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 480, 460);
    public override int MaxInitialHp => MinInitialHp;

    // Phase 1
    private static int OrbsDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);
    private const int OrbsHits = 3;
    private const int CrushDebuff = 2;
    private const int CrushBlock = 25;
    private static int BlastDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 24, 20);
    private static int FocusStrength => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 4, 3);

    // Phase 2 (doubled by Septimal Surge)
    private static int StormDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 4, 3);
    private const int StormHits = 5;
    private static int SplitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);
    private const int SplitHits = 3;
    private const int SplitWeak = 1;
    private static int WaveDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 14, 12);
    private const int WaveFrail = 2;
    private const int FocusBlock = 20;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var mindMelder = new MoveState(MindMelderMove, MindMelder, new UnknownIntent());
        var orbs = new MoveState("PSYCHIC_ORBS_MOVE", _ => MultiHit(OrbsDamage, OrbsHits),
            new MultiAttackIntent(OrbsDamage, OrbsHits));
        var crush = new MoveState("MIND_CRUSH_MOVE", MindCrush, new DebuffIntent(), new DefendIntent());
        var blast = new MoveState("PSYCHO_BLAST_MOVE", _ => Blast(BlastDamage), new SingleAttackIntent(BlastDamage));
        var focus = new MoveState("FOCUS_MOVE", _ => Focus(0), new BuffIntent());

        SurgeState = new MoveState(SurgeMoveId, SurgeMove, new UnknownIntent());
        var storm = new MoveState("ORB_STORM_MOVE", _ => MultiHit(StormDamage, StormHits),
            new MultiAttackIntent(StormDamage, StormHits));
        var split = new MoveState("MIND_SPLIT_MOVE", MindSplit, new MultiAttackIntent(SplitDamage, SplitHits), new DebuffIntent());
        var wave = new MoveState("CRUSHING_WAVE_MOVE", CrushingWave, new SingleAttackIntent(WaveDamage), new DebuffIntent());
        var focus2 = new MoveState("SURGED_FOCUS_MOVE", _ => Focus(FocusBlock), new BuffIntent(), new DefendIntent());

        mindMelder.FollowUpState = orbs;
        orbs.FollowUpState = crush;
        crush.FollowUpState = blast;
        blast.FollowUpState = focus;
        focus.FollowUpState = orbs;

        SurgeState.FollowUpState = storm;
        storm.FollowUpState = split;
        split.FollowUpState = wave;
        wave.FollowUpState = focus2;
        focus2.FollowUpState = storm;

        return new MonsterMoveStateMachine(
            [mindMelder, orbs, crush, blast, focus, SurgeState, storm, split, wave, focus2], mindMelder);
    }

    private IEnumerable<Creature> LivingPlayers =>
        CombatState?.Players.Select(p => p.Creature).Where(c => c.IsAlive) ?? [];

    private async Task MindMelder(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.3f);
        var title = new LocString("powers", "STSGUNVOLTCOPEN-MIND_MELDER_POWER.title").GetFormattedText();
        await PlayCutin(title, Chant("MIND_MELDER"));
        var players = LivingPlayers.ToList();
        await PowerCmd.Apply<MindMelderPower>(new ThrowingPlayerChoiceContext(), players, 1m, Creature, null);
        await SkillFx.NovaCardHeist(Creature, players);
    }

    private async Task MultiHit(int damage, int hits)
    {
        await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("AttackMulti", 0.4f)
            .OnlyPlayAnimOnce()
            .WithHitFx("vfx/vfx_attack_blunt", ModSfx.Electricity)
            .Execute(null);
    }

    private async Task Blast(int damage)
    {
        await DamageCmd.Attack(damage).FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .WithHitFx("vfx/vfx_attack_blunt", ModSfx.Electricity)
            .Execute(null);
    }

    private async Task MindCrush(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<WeakPower>(context, targets, CrushDebuff, Creature, null);
        await PowerCmd.Apply<FrailPower>(context, targets, CrushDebuff, Creature, null);
        await CreatureCmd.GainBlock(Creature, CrushBlock, ValueProp.Move, null);
    }

    private async Task Focus(int block)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, FocusStrength, Creature, null);
        if (block > 0) await CreatureCmd.GainBlock(Creature, block, ValueProp.Move, null);
    }

    private async Task MindSplit(IReadOnlyList<Creature> targets)
    {
        await MultiHit(SplitDamage, SplitHits);
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), LivingPlayers, SplitWeak, Creature, null);
    }

    private async Task CrushingWave(IReadOnlyList<Creature> targets)
    {
        await Blast(WaveDamage);
        await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), LivingPlayers, WaveFrail, Creature, null);
    }

    protected override async Task OnSurge()
    {
        PlayAnimation(Creature, "surge");
        await PowerCmd.Apply<NovaSeptimalSurgePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    /// <summary>End of the players' turn: Strength for every player still holding a Psycho Fusion.</summary>
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Creature.IsDead || CombatState is not { } combatState) return;
        var holders = combatState.Players.Count(p =>
            p.Creature.IsAlive && PileType.Hand.GetPile(p).Cards.Any(c => c is PsychoFusion));
        if (holders == 0) return;
        await PowerCmd.Apply<StrengthPower>(choiceContext, Creature, PsychoFusionStrength * holders, Creature, null);
    }
}
