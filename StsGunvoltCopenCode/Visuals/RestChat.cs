using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Config;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The rest site chats played by Talk (<see cref="RestSiteOptions.TalkOption"/>), Gunvolt style (see
/// dialogues/dialogue_screen_example.png): a geometric backdrop, torn black ink panels, two jagged ovals (top left, and
/// bottom right mirrored to face it), the one talking lit with their line typed out in their panel, the other dimmed,
/// and a streak of energy between the two. Click to finish the line, click again for the next one; lines never advance
/// on their own. The listener's last line stays up in their panel, dimmed. A Skip button (top right) closes it at once;
/// a Log button next to it lists every line so far, compact and scrollable. Local and visual only.
/// <para>Which chat plays (<see cref="RestConversations"/>):
/// <list type="bullet">
/// <item>"Fast mode rest site chats" on: one short line, in order, looping forever (the Multiplayer ones in
/// multiplayer). Keys: "STSGUNVOLTCOPEN-COPEN_GUNVOLT.restChat.(copen|gunvolt).(fast|multi).N.speaker/.line".</item>
/// <item>Off: a full conversation the player hasn't seen yet, the ones whose condition holds first; once all were seen,
/// a short line as above. Keys:
/// "...restChat.(copen|gunvolt).full.(id).M.speaker/.line", plus optional ".portrait" (portrait key, e.g. LOLA_IDOL),
/// ".shadow" (shown as a silhouette, named "???") and ".card" (shows that card instead of a line).</item>
/// </list></para>
/// <para>Slots, for any number of speakers: the first speaker takes the top slot, and the bottom one goes to whoever talks
/// second (or the speaker's usual partner, <see cref="ListenerOf"/>, in a monologue). People never move once on screen:
/// the one talking is lit and their line goes in their own panel, the other is dimmed. A newcomer takes the slot of the
/// one listening.</para>
/// </summary>
public static class RestChat
{
    private const float CharactersPerSecond = 45f;

    public const string KeyPrefix = "STSGUNVOLTCOPEN-COPEN_GUNVOLT.restChat";

    private static readonly Color BlueAccent = new("3aa0ff");
    private static readonly Color PinkAccent = new("ff5c9a");
    private static readonly Color Ink = new("07070d");
    private static readonly Color ListenerTint = new(0.55f, 0.55f, 0.65f);
    private static readonly Color ShadowTint = new(0.06f, 0.06f, 0.1f);

    /// <summary>Opacity of the listener's last line, left up in their panel.</summary>
    private const float ListenerTextAlpha = 0.55f;

    /// <summary>
    /// A portrait: its file, where the face is (fraction of the image) and how much of the image's width the oval shows.
    /// <paramref name="Scene"/>: a character select background scene to show instead of the file (other characters).
    /// <paramref name="Mirrored"/>: the art faces the other way from the duo's portraits (flipped in both slots).
    /// </summary>
    public sealed record Portrait(string File, Vector2 Face, float Span, Color Accent, string? Scene = null, bool Mirrored = false);

    /// <summary>
    /// One line. <paramref name="Card"/>: a card ID to show instead of a line ("Game" lines). <paramref name="Narration"/>:
    /// no speaker, the text goes in the middle. <paramref name="Action"/>: no text, the chat hides while it runs.
    /// </summary>
    private sealed record ChatLine(string Speaker, string Key, string Text, bool Shadow, string? Card,
        bool Narration = false, Func<Task>? Action = null);

    /// <summary>Portraits registered by scripted chats (<see cref="PlayScript"/>), by key.</summary>
    private static readonly Dictionary<string, Portrait> ExtraPortraits = new();

    public static void RegisterPortrait(string key, Portrait portrait) => ExtraPortraits[key] = portrait;

    private static Portrait PortraitOf(string key) => ExtraPortraits.TryGetValue(key, out var extra) ? extra : key switch
    {
        "GUNVOLT" => new Portrait("gv_portrait.png", new Vector2(0.6f, 0.3f), 0.68f, BlueAccent),
        "LUMEN" => new Portrait("lumen_portrait.png", new Vector2(0.45f, 0.32f), 0.45f, BlueAccent),
        "LOLA" => new Portrait("lola_portrait.png", new Vector2(0.23f, 0.46f), 0.38f, PinkAccent),
        "LOLA_IDOL" => new Portrait("lola_idol_portrait.png", new Vector2(0.5f, 0.3f), 0.45f, PinkAccent),
        "KIRIN" => new Portrait("kirin_portrait.png", new Vector2(0.6f, 0.32f), 0.62f, PinkAccent),
        _ => new Portrait("copen_portrait.png", new Vector2(0.43f, 0.33f), 0.45f, PinkAccent),
    };

    /// <summary>Who a speaker talks to when the chat names no one else.</summary>
    private static string ListenerOf(string key) => key switch
    {
        "GUNVOLT" or "LOLA" or "LOLA_IDOL" => "COPEN",
        "KIRIN" => "GUNVOLT",
        _ => "GUNVOLT", // Copen, Lumen
    };

    public static void Play(Player player, DuoMember member, int talkIndex)
    {
        var who = member == DuoMember.Gunvolt ? "gunvolt" : "copen";
        List<ChatLine> lines = [];
        var seed = talkIndex + 1;
        CardModel? showcase = null;
        if (!GvcConfig.FastModeDialogues && RestConversations.Pick(player, member) is { } id)
        {
            lines = LoadChat($"{KeyPrefix}.{who}.full.{id}");
            if (lines.Count > 0)
            {
                RestConversations.MarkSeen(member, id);
                showcase = RestConversations.Showcase(player, member, id);
            }
            seed = id.GetHashCode() & 0xffff;
        }
        if (lines.Count == 0)
        {
            // Short lines, looping: the multiplayer ones in multiplayer
            var pool = player.RunState.Players.Count > 1 ? "multi" : "fast";
            var count = CountShortLines(who, pool);
            if (count == 0 && pool == "multi") count = CountShortLines(who, pool = "fast");
            if (count == 0) return;
            lines = LoadChat($"{KeyPrefix}.{who}.{pool}.{talkIndex % count + 1}");
        }
        if (lines.Count == 0) return;
        Show(lines, seed, showcase);
    }

    private static int CountShortLines(string who, string pool)
    {
        var n = 0;
        while (LocString.Exists("characters", $"{KeyPrefix}.{who}.{pool}.{n + 1}.line")) n++;
        return n;
    }

    private static List<ChatLine> LoadChat(string prefix)
    {
        var lines = new List<ChatLine>();
        for (var m = 1; TryLoadLine($"{prefix}.{m}") is { } line; m++) lines.Add(line);
        if (lines.Count == 0 && TryLoadLine(prefix) is { } single) lines.Add(single);
        return lines;
    }

    private static ChatLine? TryLoadLine(string key)
    {
        var speaker = LocString.GetIfExists("characters", $"{key}.speaker");
        var line = LocString.GetIfExists("characters", $"{key}.line");
        var card = LocString.GetIfExists("characters", $"{key}.card")?.GetFormattedText();
        if (speaker == null || (line == null && card == null)) return null;
        var name = speaker.GetFormattedText();
        var portrait = LocString.GetIfExists("characters", $"{key}.portrait")?.GetFormattedText() ?? name.ToUpperInvariant();
        var shadow = LocString.Exists("characters", $"{key}.shadow");
        return new ChatLine(shadow ? "???" : name, portrait, line?.GetFormattedText() ?? "", shadow, card);
    }

    // ── Scripted chats (superboss cutscenes) ─────────────────────────────────

    /// <summary>One line of a scripted chat: a speaker's line, narration, or an action played with the chat hidden.</summary>
    public sealed record ScriptLine(string? Speaker, string? PortraitKey, string Text, Func<Task>? Action = null)
    {
        public static ScriptLine Say(string speaker, string portraitKey, string text) => new(speaker, portraitKey, text);
        public static ScriptLine Narrate(string text) => new(null, null, text);
        public static ScriptLine Do(Func<Task> action) => new(null, null, "", action);
    }

    /// <summary>
    /// Plays a scripted chat in the Talk interface: no backdrop when <paramref name="transparent"/> (what's behind stays
    /// visible), no Talk theme (the caller plays its own music). Skip runs the remaining actions at once. Completes
    /// once the chat is closed.
    /// </summary>
    public static Task PlayScript(IReadOnlyList<ScriptLine> script, bool transparent, int seed = 1)
    {
        var lines = script.Select(l => l.Action != null
            ? new ChatLine("", "", "", false, null, Action: l.Action)
            : l.Speaker == null
                ? new ChatLine("", "", l.Text, false, null, Narration: true)
                : new ChatLine(l.Speaker, l.PortraitKey ?? l.Speaker.ToUpperInvariant(), l.Text, false, null)).ToList();
        var done = new TaskCompletionSource();
        if (lines.Count == 0 || !Show(lines, seed, null, transparent, talkMusic: false, () => done.TrySetResult(), defaultListener: false)) done.TrySetResult();
        return done.Task;
    }

    /// <param name="showcase">The card that triggered the conversation: flashed in the middle before the first line.</param>
    /// <returns>Whether the chat opened (<paramref name="onClosed"/> is called once it closes).</returns>
    private static bool Show(List<ChatLine> lines, int seed, CardModel? showcase, bool transparent = false,
        bool talkMusic = true, Action? onClosed = null, bool defaultListener = true)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        var vp = tree.Root.GetVisibleRect().Size;
        var h = vp.Y;

        var layer = new CanvasLayer { Layer = 95 };
        var root = new Control { Size = vp, MouseFilter = Control.MouseFilterEnum.Stop };
        layer.AddChild(root);

        // ── Backdrop: navy to magenta with big faint triangles ───────────
        var backdrop = GvcUi.Rect(Colors.White, Vector2.Zero, vp);
        backdrop.Material = BackdropMaterial(vp);
        if (!transparent) root.AddChild(backdrop);

        // Light shards scattered around, like the example's glass fragments
        var shardRng = new Random(seed * 31 + 7);
        for (var i = 0; i < (transparent ? 0 : 9); i++)
        {
            var center = new Vector2((float)shardRng.NextDouble() * vp.X, (float)shardRng.NextDouble() * vp.Y);
            var size = h * (0.03f + (float)shardRng.NextDouble() * 0.05f);
            var angle = (float)shardRng.NextDouble() * Mathf.Tau;
            root.AddChild(new Polygon2D
            {
                Polygon = [center + Vector2.FromAngle(angle) * size, center + Vector2.FromAngle(angle + 2.3f) * size * 0.6f, center + Vector2.FromAngle(angle + 4f) * size * 0.8f],
                Color = new Color(0.75f, 0.78f, 0.85f, 0.45f),
            });
        }

        // Transparent (cutscenes): a compact layout hugging the top and bottom edges, so the fighters stay visible
        var compact = transparent;

        // ── Torn ink panels ───────────────────────────────────────────────
        var topBand = new Polygon2D
        {
            Polygon = compact
                ? GvcUi.TornBand(new Vector2(vp.X * 0.05f, h * 0.145f), new Vector2(vp.X * 0.84f, h * 0.13f), h * 0.13f, h * 0.02f, seed)
                : GvcUi.TornBand(new Vector2(vp.X * 0.12f, h * 0.31f), new Vector2(vp.X * 0.97f, h * 0.2f), h * 0.2f, h * 0.05f, seed),
            Color = Ink,
        };
        var bottomBand = new Polygon2D
        {
            Polygon = compact
                ? GvcUi.TornBand(new Vector2(vp.X * 0.16f, h * 0.87f), new Vector2(vp.X * 0.95f, h * 0.855f), h * 0.13f, h * 0.02f, seed + 1)
                : GvcUi.TornBand(new Vector2(vp.X * 0.04f, h * 0.77f), new Vector2(vp.X * 0.85f, h * 0.7f), h * 0.17f, h * 0.05f, seed + 1),
            Color = Ink,
        };
        root.AddChild(bottomBand);
        root.AddChild(topBand);

        // ── Energy streak between the two ─────────────────────────────────
        var streakRng = new Random(seed * 13 + 3);
        var streakPoints = new Vector2[18];
        var streakStart = new Vector2(vp.X * 0.22f, h * 0.56f);
        var streakEnd = new Vector2(vp.X * 0.8f, h * 0.48f);
        for (var i = 0; i < streakPoints.Length; i++)
        {
            var t = i / (float)(streakPoints.Length - 1);
            streakPoints[i] = streakStart.Lerp(streakEnd, t) + new Vector2(0, ((float)streakRng.NextDouble() - 0.5f) * h * 0.035f);
        }
        var streakWidth = new Curve();
        streakWidth.AddPoint(new Vector2(0f, 0.1f));
        streakWidth.AddPoint(new Vector2(0.5f, 1f));
        streakWidth.AddPoint(new Vector2(1f, 0.6f));
        var streakGlow = new Line2D { Points = streakPoints, Width = h * 0.06f, WidthCurve = streakWidth, DefaultColor = new Color("1d3fa8", 0.8f) };
        var streak = new Line2D { Points = streakPoints, Width = h * 0.028f, WidthCurve = streakWidth, DefaultColor = new Color("3fe0c8", 0.9f) };
        if (!compact)
        {
            root.AddChild(streakGlow);
            root.AddChild(streak);
        }

        // ── Portrait slots: 0 = top left, 1 = bottom right (mirrored) ────
        var slotNodes = new[] { new Node2D(), new Node2D() };
        root.AddChild(slotNodes[1]);
        root.AddChild(slotNodes[0]);
        var slotCenters = compact
            ? new[] { new Vector2(vp.X * 0.07f, h * 0.14f), new Vector2(vp.X * 0.93f, h * 0.86f) }
            : new[] { new Vector2(vp.X * 0.15f, h * 0.3f), new Vector2(vp.X * 0.86f, h * 0.6f) };
        var slotRadii = compact
            ? new[] { new Vector2(h * 0.1f, h * 0.115f), new Vector2(h * 0.1f, h * 0.115f) }
            : new[] { new Vector2(h * 0.21f, h * 0.24f), new Vector2(h * 0.25f, h * 0.31f) };

        // ── Name and line, in the speaker's own panel, following its slant ─
        var textPositions = compact
            ? new[] { new Vector2(vp.X * 0.15f, h * 0.045f), new Vector2(vp.X * 0.22f, h * 0.76f) }
            : new[] { new Vector2(vp.X * 0.29f, h * 0.13f), new Vector2(vp.X * 0.14f, h * 0.63f) };
        var textSizes = compact
            ? new[] { new Vector2(vp.X * 0.62f, h * 0.2f), new Vector2(vp.X * 0.62f, h * 0.2f) }
            : new[] { new Vector2(vp.X * 0.56f, h * 0.3f), new Vector2(vp.X * 0.54f, h * 0.26f) };
        var textRotations = compact ? new[] { -1f, -1f } : new[] { -4f, -3f };
        var nameSize = compact ? 26 : 34;
        var lineSize = compact ? 26 : 38;
        var lineTop = compact ? 34f : 52f;
        // One text box per slot: the listener's last line stays up, dimmed (ListenerTextAlpha)
        var textBoxes = new Control[2];
        var names = new Label[2];
        var bodies = new RichTextLabel[2];
        for (var s = 0; s < 2; s++)
        {
            var box = new Control
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = textPositions[s],
                Size = textSizes[s],
                RotationDegrees = textRotations[s],
                Modulate = new Color(1, 1, 1, 0),
            };
            root.AddChild(box);

            var label = GvcUi.MakeLabel(nameSize, PinkAccent, GvcUi.BoldFont(), 0);
            box.AddChild(label);

            var text = new RichTextLabel
            {
                BbcodeEnabled = true,
                Position = new Vector2(0, lineTop),
                Size = new Vector2(textSizes[s].X, textSizes[s].Y - lineTop),
                VisibleRatio = 0f,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            if (GvcUi.RegularFont() is { } font) text.AddThemeFontOverride("normal_font", font);
            text.AddThemeFontSizeOverride("normal_font_size", lineSize);
            text.AddThemeFontSizeOverride("italics_font_size", lineSize);
            text.AddThemeConstantOverride("line_separation", compact ? 6 : 10);
            box.AddChild(text);

            textBoxes[s] = box;
            names[s] = label;
            bodies[s] = text;
        }
        var body = bodies[0];

        // Narration: no speaker, in the middle of the screen
        var narration = new RichTextLabel
        {
            BbcodeEnabled = true,
            // Compact: near the top, above the fighters
            Position = compact ? new Vector2(vp.X * 0.2f, h * 0.06f) : new Vector2(vp.X * 0.2f, h * 0.4f),
            Size = new Vector2(vp.X * 0.6f, h * 0.22f),
            VisibleRatio = 0f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = new Color(1, 1, 1, 0),
        };
        if (GvcUi.RegularFont() is { } narrationFont) narration.AddThemeFontOverride("normal_font", narrationFont);
        narration.AddThemeFontSizeOverride("normal_font_size", 38);
        narration.AddThemeFontSizeOverride("italics_font_size", 38);
        narration.AddThemeConstantOverride("line_separation", 10);
        narration.AddThemeConstantOverride("outline_size", 10);
        narration.AddThemeColorOverride("font_outline_color", Ink);
        root.AddChild(narration);

        root.Modulate = new Color(1, 1, 1, 0);
        tree.Root.AddChild(layer);

        // The Talk theme plays while the chat is open, however it goes away
        if (talkMusic)
        {
            TalkMusic.Play();
            layer.TreeExiting += TalkMusic.Stop;
        }
        if (onClosed != null) layer.TreeExiting += onClosed;

        // ── Line sequencing ───────────────────────────────────────────────
        var index = -1;
        var closing = false;
        // Who is in each slot, and which slot talks. People never change slots once on screen: a newcomer takes the
        // listener's slot.
        var occupants = new string?[2];
        var portraits = new Node2D?[2];
        var shadowed = new bool[2];
        Control? shownCard = null;
        var active = 0;
        var hasText = new bool[2];
        // Every line shown so far, for the log
        var shownLines = new List<ChatLine>();
        Tween? typing = null;
        // An action line is running (the chat is hidden): clicks do nothing
        var acting = false;

        void Close()
        {
            if (closing || acting || !GodotObject.IsInstanceValid(root)) return;
            closing = true;
            // Skipped: the remaining actions still happen (a boss still has to arrive), quickly and in order
            var pending = lines.Skip(index + 1).Where(l => l.Action != null).Select(l => l.Action!).ToList();
            if (pending.Count > 0 && !acting)
            {
                root.MouseFilter = Control.MouseFilterEnum.Ignore;
                root.Modulate = new Color(1, 1, 1, 0);
                async Task RunPending()
                {
                    foreach (var action in pending) await action();
                    layer.QueueFree();
                }
                MegaCrit.Sts2.Core.Helpers.TaskHelper.RunSafely(RunPending());
                return;
            }
            var fade = root.CreateTween();
            fade.TweenProperty(root, "modulate:a", 0f, 0.2f);
            fade.TweenCallback(Callable.From(layer.QueueFree));
        }

        void Place(int slot, string key, int salt)
        {
            portraits[slot]?.QueueFree();
            occupants[slot] = key;
            var node = MakePortrait(PortraitOf(key), slotCenters[slot], slotRadii[slot], seed + 2 + slot + salt * 7, flip: slot == 1);
            node.Modulate = new Color(ListenerTint, 0f);
            slotNodes[slot].AddChild(node);
            portraits[slot] = node;
        }

        void ShowLine(int i)
        {
            index = i;
            var line = lines[i];
            if (shownCard != null && GodotObject.IsInstanceValid(shownCard)) shownCard.QueueFree();
            shownCard = null;
            if (line.Action != null)
            {
                RunAction(line.Action);
                return;
            }
            shownLines.Add(line);
            if (line.Card != null)
            {
                ShowCardLine(line.Card);
                return;
            }
            if (line.Narration)
            {
                ShowNarration(line);
                return;
            }
            narration.CreateTween().TweenProperty(narration, "modulate:a", 0f, 0.15f);
            var previous = active;
            var arrived = -1;
            if (occupants[0] == null && occupants[1] == null)
            {
                Place(0, line.Key, i);
                // Scripted chats: no stand-in partner when nobody else speaks
                var listener = lines.Skip(i).FirstOrDefault(l => l.Key != line.Key && !l.Narration && l.Action == null && l.Card == null)?.Key
                               ?? (defaultListener ? ListenerOf(line.Key) : null);
                if (listener != null) Place(1, listener, i);
                active = 0;
                arrived = 0;
            }
            else if (Array.IndexOf(occupants, line.Key) is var slot and >= 0)
            {
                active = slot;
            }
            else
            {
                active = 1 - active;
                Place(active, line.Key, i);
                arrived = active;
            }

            shadowed[active] = line.Shadow;
            for (var s = 0; s < 2; s++)
            {
                if (portraits[s] is not { } node) continue;
                var lit = s == active;
                var tint = shadowed[s] ? ShadowTint : lit ? Colors.White : ListenerTint;
                node.CreateTween().TweenProperty(node, "modulate", tint, 0.2f);
                if (lit && (s == arrived || s != previous))
                {
                    // Pops in when they arrive, a smaller bump when they take the word back
                    node.Scale = Vector2.One * (s == arrived ? 0.6f : 0.88f);
                    node.CreateTween().TweenProperty(node, "scale", Vector2.One, 0.5f)
                        .SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
                }
            }

            typing?.Kill();
            body.VisibleRatio = 1f;
            hasText[active] = true;
            for (var s = 0; s < 2; s++)
            {
                var box = textBoxes[s];
                var alpha = s == active ? 1f : hasText[s] ? ListenerTextAlpha : 0f;
                box.CreateTween().TweenProperty(box, "modulate:a", alpha, 0.15f);
            }

            var speakerChanged = i == 0 || active != previous;
            body = bodies[active];
            var name = names[active];
            name.Text = line.Speaker;
            name.AddThemeColorOverride("font_color", PortraitOf(line.Key).Accent);
            body.Text = line.Text;
            if (compact) FitText(body, lineSize);
            body.VisibleRatio = 0f;

            var typeTime = Math.Max(0.3f, line.Text.Length / CharactersPerSecond);
            typing = body.CreateTween();
            typing.TweenInterval(speakerChanged ? 0.25f : 0.1f);
            typing.TweenProperty(body, "visible_ratio", 1f, typeTime);
        }

        // Narration: everyone dimmed, the text typed out in the middle
        void ShowNarration(ChatLine line)
        {
            for (var s = 0; s < 2; s++)
            {
                if (portraits[s] is { } node) node.CreateTween().TweenProperty(node, "modulate", shadowed[s] ? ShadowTint : ListenerTint, 0.2f);
            }
            typing?.Kill();
            body.VisibleRatio = 1f;
            foreach (var box in textBoxes) box.CreateTween().TweenProperty(box, "modulate:a", 0f, 0.15f);
            body = narration;
            narration.Text = $"[center][i]{line.Text}[/i][/center]";
            narration.VisibleRatio = 0f;
            narration.CreateTween().TweenProperty(narration, "modulate:a", 1f, 0.15f);
            typing = narration.CreateTween();
            typing.TweenInterval(0.2f);
            typing.TweenProperty(narration, "visible_ratio", 1f, Math.Max(0.3f, line.Text.Length / CharactersPerSecond));
        }

        // An action: the chat fades away while it plays, then comes back on the next line
        void RunAction(Func<Task> action)
        {
            typing?.Kill();
            acting = true;
            root.MouseFilter = Control.MouseFilterEnum.Ignore;
            var hide = root.CreateTween();
            hide.TweenProperty(root, "modulate:a", 0f, 0.2f);
            async Task Run()
            {
                await hide.ToSignal(hide, Tween.SignalName.Finished);
                await action();
                acting = false;
                if (closing || !GodotObject.IsInstanceValid(root)) return;
                root.MouseFilter = Control.MouseFilterEnum.Stop;
                root.CreateTween().TweenProperty(root, "modulate:a", 1f, 0.2f);
                Advance();
            }
            MegaCrit.Sts2.Core.Helpers.TaskHelper.RunSafely(Run());
        }

        // A "Game" line: the card pops up in the middle, everyone dimmed, no text
        void ShowCardLine(string cardId)
        {
            for (var s = 0; s < 2; s++)
            {
                if (portraits[s] is { } node) node.CreateTween().TweenProperty(node, "modulate", ListenerTint, 0.2f);
            }
            typing?.Kill();
            body.VisibleRatio = 1f;
            foreach (var box in textBoxes) box.Modulate = new Color(1, 1, 1, 0);
            shownCard = MakeCard(cardId, vp);
            if (shownCard != null)
            {
                root.AddChild(shownCard);
                shownCard.Scale = Vector2.One * 0.2f;
                shownCard.CreateTween().TweenProperty(shownCard, "scale", Vector2.One, 0.35f)
                    .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            }
        }

        // ── Trigger reveal: the card that unlocked this chat flashes in before anyone talks ─
        Control? reveal = null;
        Tween? revealTween = null;

        void EndReveal()
        {
            if (reveal == null) return;
            var card = reveal;
            reveal = null;
            revealTween?.Kill();
            if (GodotObject.IsInstanceValid(card))
            {
                var outro = card.CreateTween().SetParallel();
                outro.TweenProperty(card, "scale", Vector2.One * 0.6f, 0.2f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
                outro.TweenProperty(card, "modulate:a", 0f, 0.2f);
                outro.Chain().TweenCallback(Callable.From(card.QueueFree));
            }
            ShowLine(0);
        }

        void StartReveal(CardModel card)
        {
            reveal = MakeCard(card, vp);
            if (reveal == null)
            {
                ShowLine(0);
                return;
            }
            // Glow behind the card, pulsing in the accent color
            var glow = new Polygon2D
            {
                Polygon = GvcUi.JaggedEllipse(Vector2.Zero, new Vector2(h * 0.3f, h * 0.36f), 40, 0.08f, seed + 21),
                Color = new Color(PinkAccent, 0.45f),
            };
            reveal.AddChild(glow);
            reveal.MoveChild(glow, 0);
            var pulse = glow.CreateTween().SetLoops();
            pulse.TweenProperty(glow, "scale", Vector2.One * 1.12f, 0.45f).SetTrans(Tween.TransitionType.Sine);
            pulse.TweenProperty(glow, "scale", Vector2.One, 0.45f).SetTrans(Tween.TransitionType.Sine);

            // White flash over the whole screen
            var flash = GvcUi.Rect(Colors.White, Vector2.Zero, vp);
            flash.MouseFilter = Control.MouseFilterEnum.Ignore;

            root.AddChild(reveal);
            root.AddChild(flash);
            var flashTween = flash.CreateTween();
            flashTween.TweenInterval(0.15f);
            flashTween.TweenProperty(flash, "modulate:a", 0f, 0.35f);
            flashTween.TweenCallback(Callable.From(flash.QueueFree));

            reveal.Scale = Vector2.One * 1.6f;
            revealTween = reveal.CreateTween();
            revealTween.TweenInterval(0.15f);
            revealTween.TweenProperty(reveal, "scale", Vector2.One * 1.15f, 0.4f)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            // A little shake, then the chat starts on its own (or on click)
            revealTween.TweenProperty(reveal, "rotation_degrees", -4f, 0.06f);
            revealTween.TweenProperty(reveal, "rotation_degrees", 4f, 0.08f);
            revealTween.TweenProperty(reveal, "rotation_degrees", 0f, 0.06f);
            revealTween.TweenInterval(1.4f);
            revealTween.TweenCallback(Callable.From(EndReveal));
        }

        void Advance()
        {
            if (closing || acting || !GodotObject.IsInstanceValid(root)) return;
            if (reveal != null)
            {
                EndReveal();
                return;
            }
            if (index + 1 < lines.Count) ShowLine(index + 1);
            else Close();
        }

        root.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { Pressed: true }) return;
            // First click finishes the line, the next one moves on
            if (typing != null && typing.IsRunning())
            {
                typing.Kill();
                body.VisibleRatio = 1f;
                return;
            }
            Advance();
        };

        // ── Skip button, top right: closes the chat at once. Log button, to its left ─
        var skip = MakeButton((LocString.GetIfExists("characters", $"{KeyPrefix}.skip")?.GetFormattedText() ?? "SKIP") + "  \u25b6\u25b6");
        skip.Pressed += Close;
        root.AddChild(skip);
        skip.Position = new Vector2(vp.X - skip.GetCombinedMinimumSize().X - h * 0.04f, h * 0.04f);

        var logButton = MakeButton(LocString.GetIfExists("characters", $"{KeyPrefix}.log")?.GetFormattedText() ?? "LOG");
        root.AddChild(logButton);
        logButton.Position = new Vector2(skip.Position.X - logButton.GetCombinedMinimumSize().X - h * 0.02f, h * 0.04f);

        // ── Log: every line so far, compact and without portraits, scrollable (VN style) ─
        Control? log = null;

        void CloseLog()
        {
            if (log == null) return;
            var panel = log;
            log = null;
            var fade = panel.CreateTween();
            fade.TweenProperty(panel, "modulate:a", 0f, 0.12f);
            fade.TweenCallback(Callable.From(panel.QueueFree));
        }

        void OpenLog()
        {
            if (log != null || closing) return;
            log = MakeLog(shownLines, vp, CloseLog);
            root.AddChild(log);
            // The buttons stay on top: Log closes it again, Skip still closes everything
            root.MoveChild(logButton, -1);
            root.MoveChild(skip, -1);
            log.Modulate = new Color(1, 1, 1, 0);
            log.CreateTween().TweenProperty(log, "modulate:a", 1f, 0.12f);
        }

        logButton.Pressed += () =>
        {
            if (log != null) CloseLog();
            else OpenLog();
        };

        // Intro: fade in, the panels slide in from the sides
        var intro = root.CreateTween().SetParallel();
        intro.TweenProperty(root, "modulate:a", 1f, 0.2f);
        topBand.Position = new Vector2(vp.X * 0.2f, 0);
        bottomBand.Position = new Vector2(-vp.X * 0.2f, 0);
        intro.TweenProperty(topBand, "position:x", 0f, 0.3f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        intro.TweenProperty(bottomBand, "position:x", 0f, 0.3f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        streak.Modulate = streakGlow.Modulate = new Color(1, 1, 1, 0);
        intro.TweenProperty(streak, "modulate:a", 1f, 0.3f).SetDelay(0.15f);
        intro.TweenProperty(streakGlow, "modulate:a", 1f, 0.3f).SetDelay(0.15f);

        // The streak flickers while the chat is open
        var flicker = streak.CreateTween().SetLoops();
        flicker.TweenProperty(streak, "width", h * 0.034f, 0.12f);
        flicker.TweenProperty(streak, "width", h * 0.024f, 0.16f);

        if (showcase != null) StartReveal(showcase);
        else ShowLine(0);
        return true;
    }

    /// <summary>A slanted ink button with a pink border, like the Skip one.</summary>
    private static Button MakeButton(string text)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(Ink, 0.85f),
            BorderColor = PinkAccent,
            ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 8, ContentMarginBottom = 8,
            Skew = new Vector2(0.25f, 0f),
        };
        style.SetBorderWidthAll(3);
        var hover = (StyleBoxFlat)style.Duplicate();
        hover.BgColor = new Color(PinkAccent, 0.35f);
        var button = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        if (GvcUi.BoldFont() is { } font) button.AddThemeFontOverride("font", font);
        button.AddThemeFontSizeOverride("font_size", 28);
        button.AddThemeColorOverride("font_color", Colors.White);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", PinkAccent);
        button.AddThemeStyleboxOverride("normal", style);
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", hover);
        return button;
    }

    /// <summary>
    /// The log: a dark full-screen veil (click it to close) with a scrollable ink panel listing the lines shown so far,
    /// one entry each, the speaker's name in their accent color and no portrait. Opens scrolled to the latest line.
    /// </summary>
    private static Control MakeLog(List<ChatLine> lines, Vector2 vp, Action close)
    {
        var h = vp.Y;
        var veil = GvcUi.Rect(new Color(0, 0, 0, 0.6f), Vector2.Zero, vp);
        veil.MouseFilter = Control.MouseFilterEnum.Stop;
        veil.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right }) close();
        };

        var panelStyle = new StyleBoxFlat
        {
            BgColor = new Color(Ink, 0.94f),
            BorderColor = PinkAccent,
            ContentMarginLeft = 36, ContentMarginRight = 24, ContentMarginTop = 24, ContentMarginBottom = 24,
        };
        panelStyle.SetBorderWidthAll(3);
        var panel = new PanelContainer
        {
            Position = new Vector2(vp.X * 0.18f, h * 0.13f),
            Size = new Vector2(vp.X * 0.64f, h * 0.78f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        veil.AddChild(panel);

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        panel.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 14);
        scroll.AddChild(list);

        foreach (var line in lines)
        {
            var text = line.Card == null
                ? line.Text
                : $"[i]{ModelDb.AllCards.FirstOrDefault(c => c.Id.Entry == line.Card)?.Title ?? line.Card}[/i]";
            var entry = new RichTextLabel
            {
                BbcodeEnabled = true,
                FitContent = true,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Pass,
                Text = $"[color=#{PortraitOf(line.Key).Accent.ToHtml(false)}][b]{line.Speaker}[/b][/color]   {text}",
            };
            if (GvcUi.RegularFont() is { } font) entry.AddThemeFontOverride("normal_font", font);
            if (GvcUi.BoldFont() is { } bold) entry.AddThemeFontOverride("bold_font", bold);
            entry.AddThemeFontSizeOverride("normal_font_size", 26);
            entry.AddThemeFontSizeOverride("bold_font_size", 26);
            entry.AddThemeFontSizeOverride("italics_font_size", 26);
            entry.AddThemeConstantOverride("line_separation", 4);
            list.AddChild(entry);
        }

        // Start at the bottom: the range only changes while the entries get their height (scrolling moves the value)
        var bar = scroll.GetVScrollBar();
        bar.Changed += () => scroll.ScrollVertical = (int)bar.MaxValue;
        return veil;
    }

    /// <summary>The card with that ID (e.g. "STSGUNVOLTCOPEN-IP_COPEN_ADEPT_SLAYER"), centered on screen.</summary>
    private static Control? MakeCard(string cardId, Vector2 vp) =>
        ModelDb.AllCards.FirstOrDefault(c => c.Id.Entry == cardId) is { } model ? MakeCard(model, vp) : null;

    /// <summary>That card (e.g. the deck's own copy, upgrades and all), centered on screen.</summary>
    private static Control? MakeCard(CardModel model, Vector2 vp)
    {
        try
        {
            if (NCard.Create(model) is not { } card) return null;
            var holder = new Control
            {
                Position = vp / 2f,
                PivotOffset = Vector2.Zero,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            holder.AddChild(card);
            // UpdateVisuals is a no-op until the card is ready (in the tree), and its _Ready doesn't fill the
            // title/description: a fresh pooled card would keep the scene's "Broken Card" placeholder text
            if (card.IsNodeReady())
            {
                card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            }
            else
            {
                void OnReady()
                {
                    card.Ready -= OnReady;
                    card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
                }
                card.Ready += OnReady;
            }
            return holder;
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Rest chat card failed: {e}");
            return null;
        }
    }

    /// <summary>
    /// A portrait clipped to a jagged oval, with a doubled jagged outline in its accent color. <paramref name="flip"/>
    /// mirrors the picture (not the frame) so the bottom slot faces the speaker.
    /// </summary>
    /// <summary>The compact layout's small boxes: the line's font shrinks until it fits its box.</summary>
    private static void FitText(RichTextLabel text, int maxSize)
    {
        for (var size = maxSize; size >= 16; size -= 2)
        {
            text.AddThemeFontSizeOverride("normal_font_size", size);
            text.AddThemeFontSizeOverride("italics_font_size", size);
            if (text.GetContentHeight() <= text.Size.Y) return;
        }
    }

    private static Node2D MakePortrait(Portrait portrait, Vector2 center, Vector2 radius, int seed, bool flip)
    {
        flip ^= portrait.Mirrored;
        var holder = new Node2D { Position = center };

        var outer = GvcUi.JaggedEllipse(Vector2.Zero, radius * 1.1f, 46, 0.05f, seed);
        holder.AddChild(new Polygon2D { Polygon = outer, Color = Ink });

        var mask = new Polygon2D
        {
            Polygon = GvcUi.JaggedEllipse(Vector2.Zero, radius, 46, 0.035f, seed + 5),
            Color = new Color("1b1c34"),
            ClipChildren = CanvasItem.ClipChildrenMode.AndDraw,
        };
        holder.AddChild(mask);

        if (portrait.Scene != null && CutinOverlay.MakeCharacterSelectArt(portrait.Scene) is { } art
            && Engine.GetMainLoop() is SceneTree tree)
        {
            // Another character's select screen art, laid out for the whole screen: its face goes in the oval
            var screen = tree.Root.GetVisibleRect().Size;
            art.Size = screen;
            art.MouseFilter = Control.MouseFilterEnum.Ignore;
            art.Position = -portrait.Face * screen;
            var scale = radius.X * 2f / (portrait.Span * screen.X);
            var holder2 = new Node2D { Scale = new Vector2(flip ? -scale : scale, scale) };
            holder2.AddChild(art);
            mask.AddChild(holder2);
        }
        else if (GvcUi.LoadTexture(GvcUi.Image("portraits", portrait.File)) is { } texture)
        {
            var size = texture.GetSize();
            var scale = radius.X * 2f / (portrait.Span * size.X);
            mask.AddChild(new Sprite2D
            {
                Texture = texture,
                Centered = true,
                Offset = (new Vector2(0.5f, 0.5f) - portrait.Face) * size,
                // A negative X scale mirrors the offset too, so the face stays centered in the oval
                Scale = new Vector2(flip ? -scale : scale, scale),
            });
        }

        holder.AddChild(new Line2D
        {
            Points = GvcUi.JaggedEllipse(Vector2.Zero, radius * 1.06f, 40, 0.06f, seed + 9),
            Closed = true,
            Width = 6f,
            DefaultColor = portrait.Accent,
        });
        holder.AddChild(new Line2D
        {
            Points = GvcUi.JaggedEllipse(new Vector2(-radius.X * 0.04f, radius.Y * 0.05f), radius * 1.13f, 34, 0.07f, seed + 11),
            Closed = true,
            Width = 3f,
            DefaultColor = new Color(portrait.Accent, 0.6f),
        });
        return holder;
    }

    private static ShaderMaterial BackdropMaterial(Vector2 size)
    {
        var shader = new Shader
        {
            Code = """
                   shader_type canvas_item;
                   uniform vec2 rect_size = vec2(1920.0, 1080.0);
                   void fragment() {
                       vec2 p = UV * rect_size;
                       float d = clamp((UV.x * 0.8 + UV.y * 0.4), 0.0, 1.0);
                       vec3 navy = vec3(0.07, 0.09, 0.27);
                       vec3 blue = vec3(0.13, 0.2, 0.5);
                       vec3 magenta = vec3(0.42, 0.2, 0.42);
                       vec3 c = mix(mix(navy, blue, smoothstep(0.0, 0.45, d)), magenta, smoothstep(0.45, 1.0, d));
                       // Triangle tiling
                       float s = 140.0;
                       vec2 q = vec2(p.x / s + p.y / (s * 1.732), p.y / (s * 0.866));
                       vec2 f = fract(q);
                       float edge = min(min(f.x, f.y), abs(f.x - f.y));
                       float tri = step(f.x, f.y);
                       c += (tri * 0.035) + (1.0 - smoothstep(0.0, 0.025, edge)) * 0.06;
                       COLOR = vec4(c, 0.96);
                   }
                   """,
        };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("rect_size", size);
        return material;
    }
}
