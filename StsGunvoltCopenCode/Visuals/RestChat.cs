using Godot;
using MegaCrit.Sts2.Core.Localization;
using StsGunvoltCopen.StsGunvoltCopenCode.Config;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The rest site chats played by Talk (<see cref="RestSiteOptions.TalkOption"/>), Gunvolt GX style: a dark band across
/// the screen with the speaker's portrait. Each Talk with a character plays their next chat (they loop once all were
/// seen). Click or wait to close. Local and visual only.
/// <para>Lines are in characters.json: "STSGUNVOLTCOPEN-COPEN_GUNVOLT.restChat.(copen|gunvolt).(fast|full).N.speaker/.line".
/// Only the Fast Mode chats exist so far: with <see cref="GvcConfig.FastModeDialogues"/> off, the full ones play when
/// they exist and fall back to the Fast Mode ones otherwise.</para>
/// </summary>
public static class RestChat
{
    public const int FastChatCount = 7;
    private const float AutoCloseSeconds = 7f;

    private const string KeyPrefix = "STSGUNVOLTCOPEN-COPEN_GUNVOLT.restChat";

    private static string PortraitPath(string speaker) => Path.Join(MainFile.ResPath, "images", "portraits",
        speaker switch
        {
            "GUNVOLT" => "gv_portrait.png",
            "LUMEN" => "lumen_portrait.png",
            "LOLA" => "lola_portrait.png",
            _ => "copen_portrait.png",
        });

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
        Show(PortraitPath(speakerName.ToUpperInvariant()), speakerName, line.GetFormattedText(), member);
    }

    private static void Show(string portraitPath, string speakerName, string text, DuoMember member)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        var viewport = tree.Root.GetVisibleRect().Size;

        var layer = new CanvasLayer { Layer = 95 };
        var root = new Control { Size = viewport, MouseFilter = Control.MouseFilterEnum.Stop };
        layer.AddChild(root);

        root.AddChild(new ColorRect
        {
            Color = new Color(0, 0, 0, 0.35f), Size = viewport, MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        var bandHeight = viewport.Y * 0.34f;
        var bandTop = viewport.Y * 0.6f - bandHeight * 0.5f;
        var accent = member == DuoMember.Gunvolt ? new Color("3ec8e6") : new Color("e0457b");
        root.AddChild(new ColorRect
        {
            Color = new Color(accent, 0.9f),
            Position = new Vector2(0, bandTop - 6), Size = new Vector2(viewport.X, bandHeight + 12),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        root.AddChild(new ColorRect
        {
            Color = new Color("0b0b1c", 0.94f),
            Position = new Vector2(0, bandTop), Size = new Vector2(viewport.X, bandHeight),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        if (ResourceLoader.Exists(portraitPath))
        {
            var portraitSize = viewport.Y * 0.55f;
            root.AddChild(new TextureRect
            {
                Texture = ResourceLoader.Load<Texture2D>(portraitPath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = new Vector2(portraitSize, portraitSize),
                Position = new Vector2(viewport.X * 0.04f, bandTop + bandHeight - portraitSize),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }

        var textLeft = viewport.X * 0.04f + viewport.Y * 0.58f;
        var name = new Label
        {
            Text = speakerName,
            Position = new Vector2(textLeft, bandTop + bandHeight * 0.1f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        name.AddThemeFontSizeOverride("font_size", 40);
        name.AddThemeColorOverride("font_color", accent);
        root.AddChild(name);

        var body = new RichTextLabel
        {
            BbcodeEnabled = true,
            Text = text,
            FitContent = true,
            Position = new Vector2(textLeft, bandTop + bandHeight * 0.32f),
            Size = new Vector2(viewport.X - textLeft - viewport.X * 0.06f, bandHeight * 0.6f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        body.AddThemeFontSizeOverride("normal_font_size", 34);
        body.AddThemeFontSizeOverride("italics_font_size", 34);
        root.AddChild(body);

        root.Modulate = new Color(1, 1, 1, 0);
        tree.Root.AddChild(layer);

        var closing = false;
        void Close()
        {
            if (closing || !GodotObject.IsInstanceValid(root)) return;
            closing = true;
            var fade = root.CreateTween();
            fade.TweenProperty(root, "modulate:a", 0f, 0.2f);
            fade.TweenCallback(Callable.From(layer.QueueFree));
        }

        root.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true }) Close();
        };

        var tween = root.CreateTween();
        tween.TweenProperty(root, "modulate:a", 1f, 0.2f);
        tween.TweenInterval(AutoCloseSeconds);
        tween.TweenCallback(Callable.From(Close));
    }
}
