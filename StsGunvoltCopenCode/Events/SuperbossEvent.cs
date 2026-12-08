using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;
using StsGunvoltCopen.StsGunvoltCopenCode.Encounters;
using StsGunvoltCopen.StsGunvoltCopenCode.Monsters;
using StsGunvoltCopen.StsGunvoltCopenCode.Superboss;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Events;

/// <summary>
/// The superboss crossroads (sheet "Pre Superboss dialogue"), after the last Act 3 boss (<see cref="SuperbossActPatch"/>).
/// Shared (everyone votes), Combat layout in the Architect's room, the boss hidden. On entering, the local player's
/// chat plays in the Talk interface (duo, Shion, or narration for anyone else). Then:
/// <list type="bullet">
/// <item>Rush for the Architect: on to the Architect as usual.</item>
/// <item>Check the ominous presence: heal <see cref="HealPercent"/>% Max HP, an upgraded Rare card reward, then the
/// boss's cutscene (sheet "Boss: Nova" / "Boss: Asimov": the Talk interface without a backdrop, his dialogue music)
/// and the fight, with his battle music. Nova in multiplayer, Asimov in singleplayer.</item>
/// </list>
/// All the text is in events.json, "(ID).chat.(SCRIPT).(n)": <c>.speaker</c>, <c>.line</c>, <c>.portrait</c>
/// (RestChat portrait key; PLAYER: the character the block is about), or <c>.action</c> (a cutscene step); a line with
/// no speaker is narration.
/// </summary>
public sealed class SuperbossEvent : EventModel, BaseLib.Abstracts.ICustomModel
{
    private const string Table = "events";
    private const decimal HealPercent = 30m;

    /// <summary>How long the cutscene shows the room before its first line.</summary>
    private const float SilentIntroSeconds = 1.8f;

    private bool _shionBerserk;

    public override bool IsShared => true;

    public override EventLayoutType LayoutType => EventLayoutType.Combat;

    public override IEnumerable<LocString> GameInfoOptions => [];

    public override bool IsAllowed(IRunState runState) => false;

    private static bool IsNovaRun(IRunState? state) => state != null && SuperbossRules.IsMultiplayer(state);

    private SuperbossEncounter Encounter => IsNovaRun(Owner?.RunState)
        ? ModelDb.Encounter<NovaEncounter>()
        : ModelDb.Encounter<AsimovEncounter>();

    public override EncounterModel CanonicalEncounter => Encounter;

    private Creature? Boss => _combatSynchronizer?.CombatStateForLayout?.Enemies.FirstOrDefault();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new(this, Rush, $"{Id.Entry}.pages.INITIAL.options.RUSH"),
        new(this, Check, $"{Id.Entry}.pages.INITIAL.options.CHECK"),
    ];

    public override void OnRoomEnter()
    {
        base.OnRoomEnter();
        _shionBerserk = Rng.NextInt(2) == 1;
        TaskHelper.RunSafely(PlayCrossroads());
    }

    private bool IsLocal => Owner != null && LocalContext.IsMe(Owner);

    private async Task PlayCrossroads()
    {
        if (Boss is { } boss) SkillFx.SetCreatureVisible(boss, false);
        await SkillFx.RealWait(0.75f);
        if (Boss is { } later) SkillFx.SetCreatureVisible(later, false);
        if (!IsLocal || Owner is not { } me) return;
        var script = IntroKey(me.Character);
        RegisterPortraits(me.RunState);
        await RestChat.PlayScript(Load(script, me.Character), transparent: true);
    }

    private static string IntroKey(CharacterModel character) => character switch
    {
        CopenGunvolt => "INTRO_DUO",
        _ when IsShion(character) => "INTRO_SHION",
        _ => "INTRO_OTHER",
    };

    // ── Options ─────────────────────────────────────────────────────────────

    private Task Rush()
    {
        if (IsLocal) RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady();
        return Task.CompletedTask;
    }

    private async Task Check()
    {
        var player = Owner!;
        await CreatureCmd.Heal(player.Creature, Math.Floor(player.Creature.MaxHp * HealPercent / 100m));

        var options = CardCreationOptions.ForNonCombatWithUniformOdds([player.Character.CardPool], c => c.Rarity == CardRarity.Rare)
            .WithFlags(CardCreationFlags.NoRarityModification | CardCreationFlags.NoCardPoolModifications);
        var reward = new CardReward(options, 3, player);
        reward.AfterGenerated += () =>
        {
            foreach (var card in reward.Cards) CardCmd.Upgrade(card);
        };
        await RewardsCmd.OfferCustom(player, [reward]);

        if (IsLocal) await PlayCutscene(player.RunState);
        // Must be the canonical instance (EventCombatSynchronizer compares the players' encounters by reference)
        EnterCombatWithoutExitingEvent(Encounter, Array.Empty<Reward>(), shouldResumeAfterCombat: false);
    }

    // ── Cutscenes ───────────────────────────────────────────────────────────

    private async Task PlayCutscene(IRunState state)
    {
        var encounter = Encounter;
        RegisterPortraits(state);
        var boss = Boss;
        var me = LocalContext.GetMe(state.Players) ?? Owner!;

        // Fade to black, and back into "his" room: the crossroads' text and options gone, Asimov standing there in
        // his normal form, Nova nowhere to be seen (he floats down mid-cutscene)
        await RunManager.Instance.FadeOut();
        HideEventUi();
        if (boss != null)
        {
            var asimov = encounter is AsimovEncounter;
            SkillFx.SetCreatureVisible(boss, asimov);
            if (asimov) SuperbossMonster.PlayAnimation(boss, "normal_idle");
        }
        SuperbossMusic.Play($"{encounter.MusicName}_dialogue");
        await RunManager.Instance.FadeIn();

        List<RestChat.ScriptLine> script = [];
        if (encounter is NovaEncounter)
        {
            // A moment of the empty room (and his music) before anyone speaks
            await SkillFx.RealWait(SilentIntroSeconds);
            var duo = state.Players.Any(p => p.Character is CopenGunvolt);
            script.AddRange(Load(duo ? "NOVA_START_DUO" : "NOVA_START_OTHER", me.Character));
            foreach (var player in state.Players.DistinctBy(p => p.Character.Id))
            {
                script.AddRange(Load($"NOVA_PARTY_{PartyKey(player.Character)}", player.Character));
            }
            script.AddRange(Load("NOVA_END", me.Character));
        }
        else
        {
            // A moment with him standing there before anyone speaks
            await SkillFx.RealWait(SilentIntroSeconds);
            var key = me.Character switch
            {
                CopenGunvolt => "DUO",
                _ when IsShion(me.Character) => _shionBerserk ? "SHION_BERSERK" : "SHION",
                _ => "OTHER",
            };
            script.AddRange(Load($"ASIMOV_{key}", me.Character));
        }

        await RestChat.PlayScript(script, transparent: true);

        SuperbossMusic.Play($"{encounter.MusicName}_battle");
        if (boss == null) return;
        SkillFx.SetCreatureVisible(boss, true);
        if (encounter is AsimovEncounter) await SkillFx.AsimovTransform(boss);
    }

    /// <summary>The crossroads' title, text and options (the fight's start hides them for good).</summary>
    private static void HideEventUi()
    {
        if (NEventRoom.Instance?.Layout is not { } layout) return;
        foreach (var name in new[] { "%Title", "%EventDescription", "%SharedEventLabel", "%OptionsContainer", "%Portrait" })
        {
            if (layout.GetNodeOrNull<CanvasItem>(name) is { } node) node.Visible = false;
        }
    }

    /// <summary>A cutscene step named by a line's <c>.action</c>.</summary>
    private Func<Task>? Action(string name) => name switch
    {
        "NOVA_DESCEND" => () => Boss is { } boss ? SkillFx.NovaDescend(boss) : Task.CompletedTask,
        _ => null,
    };

    /// <summary>Nova's line about each party member (by character), then their answer.</summary>
    private string PartyKey(CharacterModel character) => character switch
    {
        CopenGunvolt => "DUO",
        Ironclad => "IRONCLAD",
        Silent => "SILENT",
        Defect => "DEFECT",
        Regent => "REGENT",
        Necrobinder => "NECROBINDER",
        _ when character.Id.Entry == "FOOL" => "FOOL",
        _ when IsShion(character) => _shionBerserk ? "SHION_BERSERK" : "SHION",
        _ when IsShionMod(character, "SLAL_THE_ENDLESS") => "SLAL",
        _ when IsShionMod(character, "SEELS_THE_RECKLESS") => "SEELS",
        _ when IsShionMod(character, "FRY_THE_COMMANDER") => "FRY",
        _ => "OTHER",
    };

    // ShionTheBruiser mod characters, by ID (no dependency on that mod)
    private static bool IsShionMod(CharacterModel character, string entry) =>
        character.Id.Entry.EndsWith(entry, StringComparison.OrdinalIgnoreCase);

    private static bool IsShion(CharacterModel character) => IsShionMod(character, "SHION_THE_BRUISER");

    // ── Loading the chats ───────────────────────────────────────────────────

    private List<RestChat.ScriptLine> Load(string script, CharacterModel subject)
    {
        var prefix = $"{Id.Entry}.chat.{script}";
        var lines = new List<RestChat.ScriptLine>();
        for (var n = 1; ; n++)
        {
            var key = $"{prefix}.{n}";
            if (LocString.GetIfExists(Table, $"{key}.action")?.GetFormattedText() is { } actionName)
            {
                if (Action(actionName.Trim()) is { } action) lines.Add(RestChat.ScriptLine.Do(action));
                continue;
            }
            if (LocString.GetIfExists(Table, $"{key}.line") is not { } line) break;
            line.Add("ClassName", ClassName(subject));
            var text = line.GetFormattedText();
            if (LocString.GetIfExists(Table, $"{key}.speaker")?.GetFormattedText() is not { } speaker)
            {
                lines.Add(RestChat.ScriptLine.Narrate(text));
                continue;
            }
            var portrait = LocString.GetIfExists(Table, $"{key}.portrait")?.GetFormattedText() ?? speaker.ToUpperInvariant();
            if (portrait == "PLAYER") portrait = CharacterPortraitKey(subject);
            lines.Add(RestChat.ScriptLine.Say(speaker, portrait, text));
        }
        return lines;
    }

    /// <summary>The class name without its leading "The" ("Ironclad").</summary>
    private static string ClassName(CharacterModel character)
    {
        var title = character.Title.GetFormattedText().Trim();
        return title.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? title[4..].Trim() : title;
    }

    // ── Portraits ───────────────────────────────────────────────────────────

    private static readonly Color NovaAccent = new("b45cff");
    private static readonly Color AsimovAccent = new("3fb6ff");

    /// <summary>Where another character's face is on their character select screen (fraction of the screen).</summary>
    private static readonly Vector2 CharacterSelectFace = new(0.62f, 0.32f);
    private const float CharacterSelectSpan = 0.3f;

    private static string CharacterPortraitKey(CharacterModel character) => $"CHARACTER_{character.Id.Entry}";

    /// <summary>The bosses' portraits (⚠️ face points guessed), and every party character's select screen art.</summary>
    private static void RegisterPortraits(IRunState state)
    {
        RestChat.RegisterPortrait("NOVA", new RestChat.Portrait("boss_nova.png", new Vector2(0.45f, 0.42f), 0.8f, NovaAccent, Mirrored: true));
        RestChat.RegisterPortrait("NOVA_SHADOWED", new RestChat.Portrait("boss_nova_shadowed.png", new Vector2(0.45f, 0.42f), 0.8f, NovaAccent, Mirrored: true));
        RestChat.RegisterPortrait("ASIMOV", new RestChat.Portrait("boss_asimov.png", new Vector2(0.5f, 0.35f), 0.8f, AsimovAccent, Mirrored: true));
        foreach (var player in state.Players)
        {
            var character = player.Character;
            if (character is CopenGunvolt) continue;
            RestChat.RegisterPortrait(CharacterPortraitKey(character),
                new RestChat.Portrait("", CharacterSelectFace, CharacterSelectSpan, character.NameColor, character.CharacterSelectBg));
        }
    }
}
