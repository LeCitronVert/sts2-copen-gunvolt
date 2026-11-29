using Godot;
using MegaCrit.Sts2.Core.Localization;
using StsGunvoltCopen.StsGunvoltCopenCode.Config;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The rest site chats played by Talk (<see cref="RestSiteOptions.TalkOption"/>), Gunvolt style (see
/// dialogues/dialogue_screen_example.png): a geometric backdrop, torn black ink panels, the speaker in a jagged oval at
/// the top left with their line typed out beside them, the one they talk to dimmed on the right, and a streak of energy
/// between the two. Each Talk with a character plays their next chat (they loop once all were seen). Click or wait to
/// close. Local and visual only.
/// <para>Lines are in characters.json: "STSGUNVOLTCOPEN-COPEN_GUNVOLT.restChat.(copen|gunvolt).(fast|full).N.speaker/.line".
/// Only the Fast Mode chats exist so far: with <see cref="GvcConfig.FastModeDialogues"/> off, the full ones play when
/// they exist and fall back to the Fast Mode ones otherwise.</para>
/// </summary>
public static class RestChat
{
    public const int FastChatCount = 7;
    private const float AutoCloseSeconds = 7f;
    private const float CharactersPerSecond = 45f;

    private const string KeyPrefix = "STSGUNVOLTCOPEN-COPEN_GUNVOLT.restChat";

    private static readonly Color BlueAccent = new("3aa0ff");
    private static readonly Color PinkAccent = new("ff5c9a");
    private static readonly Color Ink = new("07070d");

    /// <summary>A portrait: its file, where the face is (fraction of the image) and how much of the image's width the oval shows.</summary>
    private sealed record Portrait(string File, Vector2 Face, float Span, Color Accent);

    private static Portrait PortraitOf(string speaker) => speaker switch
    {
        "GUNVOLT" => new Portrait("gv_portrait.png", new Vector2(0.6f, 0.3f), 0.75f, BlueAccent),
        "LUMEN" => new Portrait("lumen_portrait.png", new Vector2(0.45f, 0.32f), 0.5f, BlueAccent),
        "LOLA" => new Portrait("lola_portrait.png", new Vector2(0.23f, 0.46f), 0.42f, PinkAccent),
        _ => new Portrait("copen_portrait.png", new Vector2(0.43f, 0.33f), 0.5f, PinkAccent),
    };

    /// <summary>Who the speaker is talking to (shown dimmed on the right).</summary>
    private static string ListenerOf(string speaker) => speaker switch
    {
        "GUNVOLT" or "LOLA" => "COPEN",
        _ => "GUNVOLT", // Copen, Lumen
    };

    public static void Play(DuoMember member, int talkIndex)
    {
        var who = member == DuoMember.Gunvolt ? "gunvolt" : "copen";
        var number = talkIndex % FastChatCount + 1;
        var mode = GvcConfig.FastModeDialogues ? "fast" : "full";
        var speaker = LocString.GetIfExists("characters", $"{KeyPrefix}.{who}.{mode}.{number}.speaker")
                      ?? LocString.GetIfExists("characters", $"{KeyPrefix}.{who}.fast.{number}.speaker");
        var line = LocString.GetIfExists("characters", $"{KeyPrefix}.{who}.{mode}.{number}.line")
                   ?? LocString.GetIfExists("characters", $"{KeyPrefix}.{who}.fast.{number}.line");
        if (speaker == null || line == null) return;

        var speakerName = speaker.GetFormattedText();
        var key = speakerName.ToUpperInvariant();
        Show(PortraitOf(key), PortraitOf(ListenerOf(key)), speakerName, line.GetFormattedText(), number);
    }

    private static void Show(Portrait speaker, Portrait listener, string speakerName, string text, int seed)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        var vp = tree.Root.GetVisibleRect().Size;
        var h = vp.Y;

        var layer = new CanvasLayer { Layer = 95 };
        var root = new Control { Size = vp, MouseFilter = Control.MouseFilterEnum.Stop };
        layer.AddChild(root);

        // ── Backdrop: navy to magenta with big faint triangles ───────────
        var backdrop = GvcUi.Rect(Colors.White, Vector2.Zero, vp);
        backdrop.Material = BackdropMaterial(vp);
        root.AddChild(backdrop);

        // Light shards scattered around, like the example's glass fragments
        var shardRng = new Random(seed * 31 + 7);
        for (var i = 0; i < 9; i++)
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

        // ── Torn ink panels ───────────────────────────────────────────────
        var topBand = new Polygon2D
        {
            Polygon = GvcUi.TornBand(new Vector2(vp.X * 0.12f, h * 0.31f), new Vector2(vp.X * 0.97f, h * 0.2f), h * 0.2f, h * 0.05f, seed),
            Color = Ink,
        };
        var bottomBand = new Polygon2D
        {
            Polygon = GvcUi.TornBand(new Vector2(vp.X * 0.04f, h * 0.77f), new Vector2(vp.X * 0.85f, h * 0.7f), h * 0.17f, h * 0.05f, seed + 1),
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
        root.AddChild(streakGlow);
        root.AddChild(streak);

        // ── Portraits ─────────────────────────────────────────────────────
        var listenerNode = MakePortrait(listener, new Vector2(vp.X * 0.86f, h * 0.6f), new Vector2(h * 0.25f, h * 0.31f), seed + 2);
        listenerNode.Modulate = new Color(0.55f, 0.55f, 0.65f);
        root.AddChild(listenerNode);
        var speakerNode = MakePortrait(speaker, new Vector2(vp.X * 0.15f, h * 0.3f), new Vector2(h * 0.21f, h * 0.24f), seed + 3);
        root.AddChild(speakerNode);

        // ── Name and line, in the top panel, following its slant ─────────
        var textBox = new Control
        {
            Position = new Vector2(vp.X * 0.29f, h * 0.13f),
            Size = new Vector2(vp.X * 0.56f, h * 0.3f),
            RotationDegrees = -4f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(textBox);

        var name = GvcUi.MakeLabel(34, speaker.Accent, GvcUi.BoldFont(), 0);
        name.Text = speakerName;
        textBox.AddChild(name);

        var body = new RichTextLabel
        {
            BbcodeEnabled = true,
            Text = text,
            Position = new Vector2(0, 52f),
            Size = new Vector2(textBox.Size.X, textBox.Size.Y - 52f),
            VisibleRatio = 0f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        if (GvcUi.RegularFont() is { } font) body.AddThemeFontOverride("normal_font", font);
        body.AddThemeFontSizeOverride("normal_font_size", 38);
        body.AddThemeFontSizeOverride("italics_font_size", 38);
        body.AddThemeConstantOverride("line_separation", 10);
        textBox.AddChild(body);

        root.Modulate = new Color(1, 1, 1, 0);
        tree.Root.AddChild(layer);

        var closing = false;
        var typeTime = Math.Max(0.3f, text.Length / CharactersPerSecond);
        Tween? typing = null;
        void Close()
        {
            if (closing || !GodotObject.IsInstanceValid(root)) return;
            // First click finishes the line, the next one closes
            if (typing != null && typing.IsRunning())
            {
                typing.Kill();
                body.VisibleRatio = 1f;
                return;
            }
            closing = true;
            var fade = root.CreateTween();
            fade.TweenProperty(root, "modulate:a", 0f, 0.2f);
            fade.TweenCallback(Callable.From(layer.QueueFree));
        }

        root.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true }) Close();
        };

        // Intro: fade in, the speaker's oval pops, the panels slide in from the sides
        speakerNode.Scale = Vector2.One * 0.6f;
        var intro = root.CreateTween().SetParallel();
        intro.TweenProperty(root, "modulate:a", 1f, 0.2f);
        intro.TweenProperty(speakerNode, "scale", Vector2.One, 0.5f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        topBand.Position = new Vector2(vp.X * 0.2f, 0);
        bottomBand.Position = new Vector2(-vp.X * 0.2f, 0);
        intro.TweenProperty(topBand, "position:x", 0f, 0.3f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        intro.TweenProperty(bottomBand, "position:x", 0f, 0.3f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        streak.Modulate = streakGlow.Modulate = new Color(1, 1, 1, 0);
        intro.TweenProperty(streak, "modulate:a", 1f, 0.3f).SetDelay(0.15f);
        intro.TweenProperty(streakGlow, "modulate:a", 1f, 0.3f).SetDelay(0.15f);

        typing = body.CreateTween();
        typing.TweenInterval(0.25f);
        typing.TweenProperty(body, "visible_ratio", 1f, typeTime);

        // The streak flickers while the chat is open
        var flicker = streak.CreateTween().SetLoops();
        flicker.TweenProperty(streak, "width", h * 0.034f, 0.12f);
        flicker.TweenProperty(streak, "width", h * 0.024f, 0.16f);

        var auto = root.CreateTween();
        auto.TweenInterval(AutoCloseSeconds + typeTime);
        auto.TweenCallback(Callable.From(() =>
        {
            typing?.Kill();
            typing = null;
            Close();
        }));
    }

    /// <summary>A portrait clipped to a jagged oval, with a doubled jagged outline in its accent color.</summary>
    private static Node2D MakePortrait(Portrait portrait, Vector2 center, Vector2 radius, int seed)
    {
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

        if (GvcUi.LoadTexture(GvcUi.Image("portraits", portrait.File)) is { } texture)
        {
            var size = texture.GetSize();
            var scale = radius.X * 2f / (portrait.Span * size.X);
            mask.AddChild(new Sprite2D
            {
                Texture = texture,
                Centered = true,
                Offset = (new Vector2(0.5f, 0.5f) - portrait.Face) * size,
                Scale = Vector2.One * scale,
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
