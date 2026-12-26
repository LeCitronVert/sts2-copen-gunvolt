using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Monsters;

/// <summary>
/// Shared base of the superbosses (<see cref="Nova"/>, <see cref="Asimov"/>): animated sprite visuals
/// (scenes/boss_(name).tscn, built by tools/build_boss_frames.py), <see cref="BossPower"/> from the start, and the
/// phase change: reaching the Boss threshold turns his next move into his Septimal Surge ("???" intent), which removes
/// Boss and starts his second, harder pattern.
/// </summary>
public abstract class SuperbossMonster : CustomMonsterModel
{
    private bool _surgePending;
    private bool _surged;

    /// <summary>File name part of his scene, sprites, portraits and cut-in ("nova", "asimov").</summary>
    public abstract string AssetName { get; }

    /// <summary>His skill cut-in's colour and where its face is.</summary>
    public abstract Color CutinColor { get; }
    public abstract Vector2 CutinFace { get; }

    /// <summary>The Septimal Surge move ("???"), set by <see cref="GenerateMoveStateMachine"/>.</summary>
    protected MoveState SurgeState { get; set; } = new();

    /// <summary>Whether he cast his Septimal Surge (second phase).</summary>
    public bool Surged => _surged;

    public override bool ShouldDisappearFromDoom => false;

    public override NCreatureVisuals? CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(Path.Join(MainFile.ResPath, "scenes", $"boss_{AssetName}.tscn"));

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<BossPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    /// <summary>From <see cref="BossPower"/>: once, his next move becomes his Septimal Surge.</summary>
    public void OnThresholdReached()
    {
        if (_surgePending || _surged) return;
        _surgePending = true;
        // Reached during his own turn (Thorns...), the next move roll would otherwise skip to the surge's follow-up
        SurgeState.MustPerformOnceBeforeTransitioning = true;
        SetMoveImmediate(SurgeState, forceTransition: true);
    }

    /// <summary>The Septimal Surge move: cut-in (his own chant), Boss removed, then <see cref="OnSurge"/>.</summary>
    protected async Task SurgeMove(IReadOnlyList<Creature> targets)
    {
        _surged = true;
        _surgePending = false;
        await PlayCutin(new LocString("powers", "STSGUNVOLTCOPEN-SEPTIMAL_SURGE_POWER.title").GetFormattedText(),
            Chant("SEPTIMAL_SURGE"));
        await PowerCmd.Remove<BossPower>(Creature);
        await OnSurge();
    }

    protected abstract Task OnSurge();

    /// <summary>His skill cut-in (images/cutins/boss_(name).png), always shown.</summary>
    protected Task PlayCutin(string title, IReadOnlyList<string>? chant = null) =>
        CutinOverlay.PlayArt($"boss_{AssetName}", CutinFace, CutinColor, title, always: true, chant: chant);

    /// <summary>One of his chants: monsters.json "(ID).chant.(key)", lines split by "/" (null if missing).</summary>
    protected IReadOnlyList<string>? Chant(string key) =>
        LocString.GetIfExists("monsters", $"{Id.Entry}.chant.{key}")?.GetFormattedText()
            .Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>A Gunvolt card's name and chant, for the moves that borrow his skills.</summary>
    protected static (string Title, IReadOnlyList<string>? Chant) SkillOf<T>() where T : CardModel
    {
        var card = ModelDb.Card<T>();
        return (card.TitleLocString.GetFormattedText(), CutinOverlay.ChantFor(card));
    }

    // ── Visuals ──────────────────────────────────────────────────────────────

    /// <summary>His animated sprite, if his node is on screen.</summary>
    public static AnimatedSprite2D? Body(Creature creature) =>
        NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals?.GetNodeOrNull<AnimatedSprite2D>("Visuals");

    /// <summary>Plays one of his animations directly (the ones with no animation trigger: float, surge, transform).</summary>
    public static void PlayAnimation(Creature creature, string name)
    {
        if (Body(creature) is { SpriteFrames: { } frames } body && frames.HasAnimation(name)) body.Play(name);
    }
}
