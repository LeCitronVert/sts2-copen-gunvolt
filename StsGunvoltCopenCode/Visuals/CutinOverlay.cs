using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Config;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Full-screen skill cut-ins, Gunvolt GX style: the character art slides in from the right over a slanted colored band
/// with the skill's name. Oversurge cards play Gunvolt's; Anthem plays the singer's (Lola for Copen, Lumen for Gunvolt).
/// <para>Visual only. The card play waits for it on the clients that show it (like Fast Mode, the wait is local).</para>
/// How often it plays is a mod setting (<see cref="GvcConfig.CutinMode"/>).
/// </summary>
public static class CutinOverlay
{
    private const float SlideIn = 0.18f;
    private const float Hold = 0.75f;
    private const float FadeOut = 0.25f;

    private static readonly Color GunvoltColor = new("1e6fd9");
    private static readonly Color CopenColor = new("c8245a");
    private static readonly Color LolaColor = new("e0457b");
    private static readonly Color LumenColor = new("3ec8e6");

    /// <summary>Cut-ins already shown this run, for <see cref="CutinMode.OncePerRun"/>.</summary>
    private static readonly ConditionalWeakTable<RunState, HashSet<string>> ShownThisRun = new();

    private static string CutinPath(string name) => Path.Join(MainFile.ResPath, "images", "cutins", name + ".png");

    public static async Task PlaySkill(GvcCard card, DuoMember member, string skillName)
    {
        if (!ShouldShow("skill_" + card.Id.Entry, card.CombatState?.Encounter?.RoomType)) return;
        var (art, color) = member == DuoMember.Gunvolt ? ("gunvolt", GunvoltColor) : ("copen", CopenColor);
        Show(CutinPath(art), skillName, color);
        await Cmd.CustomScaledWait(0.5f, SlideIn + Hold);
    }

    public static async Task PlayAnthem(DuoMember revived)
    {
        var roomType = CombatManager.Instance.DebugOnlyGetState()?.Encounter?.RoomType;
        if (!ShouldShow("anthem_" + revived, roomType)) return;
        var (art, color) = revived == DuoMember.Copen ? ("lola", LolaColor) : ("lumen", LumenColor);
        var title = new LocString("powers", "STSGUNVOLTCOPEN-ANTHEM_POWER.title").GetFormattedText();
        Show(CutinPath(art), title, color);
        await Cmd.CustomScaledWait(0.5f, SlideIn + Hold);
    }

    private static bool ShouldShow(string key, RoomType? roomType)
    {
        switch (GvcConfig.CutinMode)
        {
            case CutinMode.Never:
                return false;
            case CutinMode.Cinematic:
                return roomType is RoomType.Elite or RoomType.Boss;
            case CutinMode.OncePerRun:
                if (RunManager.Instance.DebugOnlyGetState() is not { } run) return true;
                return ShownThisRun.GetOrCreateValue(run).Add(key);
            default:
                return true;
        }
    }

    private static void Show(string artPath, string title, Color color)
    {
        if (Engine.GetMainLoop() is not SceneTree tree || !ResourceLoader.Exists(artPath)) return;
        var viewport = tree.Root.GetVisibleRect().Size;

        var layer = new CanvasLayer { Layer = 90 };
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = viewport };
        layer.AddChild(root);

        root.AddChild(new ColorRect
        {
            Color = new Color(0, 0, 0, 0.45f), Size = viewport, MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        // Slanted band behind the art
        var bandHeight = viewport.Y * 0.42f;
        var band = new ColorRect
        {
            Color = new Color(color, 0.85f),
            Size = new Vector2(viewport.X * 1.4f, bandHeight),
            Position = new Vector2(-viewport.X * 0.2f, viewport.Y * 0.5f - bandHeight * 0.5f),
            PivotOffset = new Vector2(viewport.X * 0.7f, bandHeight * 0.5f),
            RotationDegrees = -4f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(band);

        var art = new TextureRect
        {
            Texture = ResourceLoader.Load<Texture2D>(artPath),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            Size = new Vector2(viewport.X * 0.62f, viewport.Y),
            Position = new Vector2(viewport.X, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(art);

        var label = new Label
        {
            Text = title.ToUpperInvariant(),
            Position = new Vector2(-viewport.X * 0.6f, viewport.Y * 0.62f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", (int)(viewport.Y * 0.11f));
        label.AddThemeColorOverride("font_color", Colors.White);
        label.AddThemeColorOverride("font_outline_color", color.Darkened(0.5f));
        label.AddThemeConstantOverride("outline_size", 18);
        root.AddChild(label);

        tree.Root.AddChild(layer);

        var tween = root.CreateTween();
        tween.SetParallel();
        tween.TweenProperty(art, "position:x", viewport.X * 0.38f, SlideIn)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(label, "position:x", viewport.X * 0.05f, SlideIn)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.Chain().TweenInterval(Hold);
        tween.Chain().TweenProperty(root, "modulate:a", 0f, FadeOut);
        tween.Chain().TweenCallback(Callable.From(layer.QueueFree));
    }
}
