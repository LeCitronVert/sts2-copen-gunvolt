using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Config;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Full-screen skill cut-ins, Gunvolt style (see skills_cut_in/cutin_example.jpg): a gold-framed window over a blue grid.
/// The camera starts tight on the character's face for about a second, then springs back out (elastic) to the whole art
/// while the skill's name slams in on a slanted banner. Oversurge cards play Gunvolt's; Anthem plays the singer's
/// (Lola for Copen, Lumen for Gunvolt).
/// <para>Visual only. The card play waits for the whole cut-in (fade-out included) before the card resolves, on the
/// clients that show it (like Fast Mode, the wait is local). Fast Mode plays it sped up.</para>
/// How often it plays is a mod setting (<see cref="GvcConfig.CutinMode"/>).
/// <para>Skills with a chant (cards.json "(ID).chant", three lines split by "/") show it during the close-up, in the
/// cut-in's colour: the top and bottom lines slide in slowly from the left, the middle one from the right, and they
/// vanish in the de-zoom.</para>
/// </summary>
public static class CutinOverlay
{
    private const float FadeIn = 0.08f;
    private const float FaceHold = 1.0f;     // Close-up on the face
    private const float ChantExtraHold = 1.8f; // Longer close-up when there's a chant, so it can be read
    private const float ZoomOut = 0.8f;      // Elastic de-zoom
    private const float NameHold = 0.9f;     // Full art + skill name
    private const float FadeOut = 0.25f;
    private const float FaceZoom = 2.6f;
    private const float FacePush = 0.35f;    // How much further the close-up slowly zooms in while it holds

    private const float PunchIn = 0.18f;     // Fade-in and punch on the face, together
    private const float Flash = 0.04f;

    /// <summary>The close-up's hold: longer when a chant has to be read.</summary>
    private static float FaceHoldFor(bool chant) => FaceHold + (chant ? ChantExtraHold : 0f);

    /// <summary>The whole timeline at normal speed (see <see cref="Show"/>): the card resolves once it has ended.</summary>
    private static float Duration(bool chant) =>
        PunchIn + (FaceHoldFor(chant) - 0.1f) + Flash + ZoomOut + NameHold + FadeOut;

    /// <summary>Fast Mode plays the whole cut-in in this long (a chant still gets some reading time).</summary>
    private static float DurationFast(bool chant) => chant ? 2.4f : 1.4f;

    private static float SpeedScale(bool chant) =>
        SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? Duration(chant) / DurationFast(chant) : 1f;

    /// <summary>Waits until the cut-in has fully played (none in Instant mode).</summary>
    private static Task WaitUntilPlayed(bool chant) => Cmd.CustomScaledWait(DurationFast(chant), Duration(chant));

    private static bool HasChant(IReadOnlyList<string>? chant) => chant is { Count: > 0 };

    /// <summary>A cut-in's colours: the window frame, the grid backdrop and its lines, the name banner's accent.</summary>
    private sealed record Palette(Color Frame, Color FrameInner, Color Backdrop, Color Grid, Color BannerFill, Color Accent)
    {
        /// <summary>A palette built around one colour (other characters: their <c>NameColor</c>).</summary>
        public static Palette From(Color color)
        {
            color = new Color(color, 1f);
            // Very dark colours are lightened so the frame and accent stay visible
            var accent = color.Luminance < 0.25f ? color.Lightened(0.35f) : color;
            return new Palette(
                Frame: accent.Lightened(0.15f),
                FrameInner: color.Darkened(0.7f),
                Backdrop: color.Darkened(0.72f),
                Grid: new Color(accent.Lightened(0.2f), 0.35f),
                BannerFill: new Color(color.Darkened(0.85f), 0.88f),
                Accent: accent);
        }
    }

    /// <summary>Gunvolt: gold frame over the blue grid, like the example.</summary>
    private static readonly Palette GunvoltPalette = new(
        new Color("f2a91f"), new Color("3a2200"), new Color("0b2a66"), new Color(0.35f, 0.6f, 1f, 0.35f),
        new Color(0.02f, 0.08f, 0.25f, 0.88f), new Color("2f8bff"));

    /// <summary>Copen: his white armour as the frame, over his crimson.</summary>
    private static readonly Palette CopenPalette = new(
        new Color("eef0f8"), new Color("5a0f24"), new Color("4a0a1f"), new Color(1f, 0.35f, 0.5f, 0.35f),
        new Color(0.2f, 0.02f, 0.07f, 0.88f), new Color("e8264f"));

    private static readonly Palette LolaPalette = Palette.From(new Color("ff6fae"));
    private static readonly Palette LumenPalette = Palette.From(new Color("4fd8ff"));

    /// <summary>Where each cut-in's face is, as a fraction of the image (the close-up centers on it).</summary>
    private static readonly Dictionary<string, Vector2> FacePoints = new()
    {
        ["copen"] = new Vector2(0.46f, 0.43f),
        ["gunvolt"] = new Vector2(0.55f, 0.43f),
        ["lola"] = new Vector2(0.64f, 0.29f),
        ["lumen"] = new Vector2(0.47f, 0.29f),
    };

    /// <summary>
    /// Where the close-up aims on other characters' select illustrations. They're laid out for the select screen, with
    /// the character on the right of the info panel and their head in the upper part: a guess, there's no face data.
    /// </summary>
    private static readonly Vector2 OtherCharacterFace = new(0.62f, 0.32f);

    /// <summary>Cut-ins already shown this run, for <see cref="CutinMode.OncePerRun"/>.</summary>
    private static readonly ConditionalWeakTable<RunState, HashSet<string>> ShownThisRun = new();

    /// <summary>Card cut-ins already shown this combat (once per card name, every mode).</summary>
    private static readonly ConditionalWeakTable<CombatState, HashSet<string>> ShownThisCombat = new();

    /// <summary>
    /// A skill cut-in for <paramref name="card"/>. The duo shows <paramref name="member"/>'s art; any other character
    /// shows their own character select illustration (its background scene, so modded characters work too).
    /// <paramref name="force"/> ignores the cut-in setting (test cards).
    /// </summary>
    public static async Task PlaySkill(GvcCard card, DuoMember member, string skillName, bool force = false,
        bool repeatable = false)
    {
        var chant = ChantFor(card);
        if (!force && !ShouldShow(CardKey(card), card.CombatState?.Encounter?.RoomType, repeatable, card.Owner)) return;
        var (art, color) = member == DuoMember.Gunvolt ? ("gunvolt", GunvoltPalette) : ("copen", CopenPalette);
        var character = card.Owner?.Character;
        if (character != null && !DuoSave.IsDuo(card.Owner) && MakeCharacterSelectArt(character.CharacterSelectBg) is { } scene)
        {
            Show(scene, Vector2.Zero, OtherCharacterFace, skillName, Palette.From(character.NameColor), chant);
        }
        else if (GvcUi.LoadTexture(GvcUi.Image("cutins", art + ".png")) is { } texture)
        {
            Show(MakeTextureArt(texture), texture.GetSize(), FacePoints[art], skillName, color, chant);
        }
        await WaitUntilPlayed(HasChant(chant));
    }

    /// <summary>
    /// A cut-in with its own art (images/cutins/(art).png): Kirin's Rites, Lola's Darkness Trigger.
    /// <paramref name="face"/>: where the face is, as a fraction of the art. <paramref name="always"/> ignores the
    /// cut-in setting (Kirin's cut-ins are always played). <paramref name="chant"/>: its lines (<see cref="ChantFor"/>).
    /// <paramref name="finalHold"/>: seconds the final frame (full art + name) stays on before fading out.
    /// <paramref name="key"/>: what counts as "already shown" (defaults to the art; cards pass <see cref="CardKey"/>).
    /// <paramref name="repeatable"/>: shows it even if already shown this combat (lethal Attacks).
    /// <paramref name="owner"/>: who played it (Cinematic mode skips other players' non-lethal cut-ins).
    /// </summary>
    public static async Task PlayArt(string art, Vector2 face, Color color, string title, bool always,
        IReadOnlyList<string>? chant = null, float finalHold = 0f, string? key = null, bool repeatable = false,
        Player? owner = null)
    {
        var roomType = CombatManager.Instance.DebugOnlyGetState()?.Encounter?.RoomType;
        if (!always && !ShouldShow(key ?? "art_" + art, roomType, repeatable, owner)) return;
        if (GvcUi.LoadTexture(GvcUi.Image("cutins", art + ".png")) is not { } texture) return;
        var hasChant = HasChant(chant);
        // The tween runs sped up in Fast mode: the extra hold too
        var holdTween = finalHold * SpeedScale(hasChant);
        Show(MakeTextureArt(texture), texture.GetSize(), face, title, Palette.From(color), chant, holdTween);
        await Cmd.CustomScaledWait(DurationFast(hasChant) + finalHold, Duration(hasChant) + finalHold);
    }

    /// <summary>Gunvolt and Copen together: Gunvolt's blue grid and banner inside Copen's crimson frame.</summary>
    private static readonly Palette DuoPalette = new(
        new Color("e8264f"), new Color("0b2a66"), new Color("0b2a66"), new Color(1f, 0.35f, 0.5f, 0.35f),
        new Color(0.02f, 0.08f, 0.25f, 0.88f), new Color("2f8bff"));

    /// <summary>
    /// The Act 4 (ShionTheBruiser) finale's "Final X-Shredder" cut-in: both of them (images/cutins/copen_gunvolt.png),
    /// in blue and red. Always shown.
    /// </summary>
    public static async Task PlayDuoFinale(string title)
    {
        if (GvcUi.LoadTexture(GvcUi.Image("cutins", "copen_gunvolt.png")) is not { } texture) return;
        Show(MakeTextureArt(texture), texture.GetSize(), new Vector2(0.5f, 0.38f), title, DuoPalette, null, 0.4f);
        await Cmd.CustomScaledWait(DurationFast(false) + 0.4f, Duration(false) + 0.4f);
    }

    public static async Task PlayAnthem(DuoMember revived)
    {
        var roomType = CombatManager.Instance.DebugOnlyGetState()?.Encounter?.RoomType;
        if (!ShouldShow("anthem_" + revived, roomType)) return;
        var (art, color) = revived == DuoMember.Copen ? ("lola", LolaPalette) : ("lumen", LumenPalette);
        var title = new LocString("powers", "STSGUNVOLTCOPEN-ANTHEM_POWER.title").GetFormattedText();
        if (GvcUi.LoadTexture(GvcUi.Image("cutins", art + ".png")) is { } texture)
        {
            Show(MakeTextureArt(texture), texture.GetSize(), FacePoints[art], title, color);
        }
        await WaitUntilPlayed(false);
    }

    /// <summary>A card's skill chant: cards.json "(ID).chant", its lines split by "/" (null if it has none).</summary>
    public static IReadOnlyList<string>? ChantFor(CardModel card)
    {
        if (LocString.GetIfExists("cards", $"{card.Id.Entry}.chant") is not { } loc) return null;
        var lines = loc.GetFormattedText().Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return lines.Length > 0 ? lines : null;
    }

    /// <summary>
    /// A card's cut-in key: per card name (base title, no upgrade suffix), so every copy of a card, and every card
    /// sharing its name, shares it.
    /// </summary>
    public static string CardKey(CardModel card) => "skill_" + card.TitleLocString.GetFormattedText();

    /// <summary>
    /// Whether a cut-in shows under the cut-in setting. Card cut-ins (keys from <see cref="CardKey"/>) show once per
    /// combat in every mode; <paramref name="repeatable"/> (lethal Attacks) shows even if already shown.
    /// <paramref name="owner"/>: who played it; Cinematic mode skips other players' cut-ins unless they're lethal.
    /// </summary>
    private static bool ShouldShow(string key, RoomType? roomType, bool repeatable = false, Player? owner = null)
    {
        var mode = GvcConfig.CutinMode;
        if (mode == CutinMode.Never) return false;
        if (mode == CutinMode.Cinematic)
        {
            if (roomType is not (RoomType.Elite or RoomType.Boss)) return false;
            if (owner != null && !LocalContext.IsMe(owner) && !repeatable) return false;
        }
        // Each card's cut-in once per combat whatever the mode (every cut-in in Cinematic); a lethal Attack still gets its
        if ((key.StartsWith("skill_") || mode == CutinMode.Cinematic) && CombatManager.Instance.DebugOnlyGetState() is { } combat
            && !ShownThisCombat.GetOrCreateValue(combat).Add(key) && !repeatable)
        {
            return false;
        }
        switch (mode)
        {
            case CutinMode.Cinematic:
                return true;
            case CutinMode.OncePerRun:
                if (RunManager.Instance.DebugOnlyGetState() is not { } run) return true;
                return ShownThisRun.GetOrCreateValue(run).Add(key);
            default:
                return true;
        }
    }

    private static Control MakeTextureArt(Texture2D texture) => new TextureRect
    {
        Texture = texture,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.Scale,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>A character's select screen background, or null if it can't be loaded.</summary>
    internal static Control? MakeCharacterSelectArt(string scenePath)
    {
        try
        {
            if (!ResourceLoader.Exists(scenePath)) return null;
            if (ResourceLoader.Load<PackedScene>(scenePath)?.Instantiate() is Control control) return control;
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Couldn't load the character select art {scenePath} for a cut-in: {e.Message}");
        }
        return null;
    }

    /// <param name="content">The art, stretched over its holder.</param>
    /// <param name="contentSize">The art's natural size, to cover the window keeping its aspect (zero = the window's).</param>
    /// <param name="facePoint">Where the face is, as a fraction of the art (the close-up centers on it).</param>
    /// <param name="chant">The skill chant's lines, shown during the close-up (none if null).</param>
    /// <param name="extraHold">Extra time on the final frame, in tween time (before the speed scale).</param>
    private static void Show(Control content, Vector2 contentSize, Vector2 facePoint, string title, Palette palette,
        IReadOnlyList<string>? chant = null, float extraHold = 0f)
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
        {
            content.QueueFree();
            return;
        }
        var viewport = tree.Root.GetVisibleRect().Size;

        var layer = new CanvasLayer { Layer = 90 };
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = viewport, Modulate = new Color(1, 1, 1, 0) };
        layer.AddChild(root);
        root.AddChild(GvcUi.Rect(new Color(0, 0, 0, 0.55f), Vector2.Zero, viewport));

        // ── The framed window ─────────────────────────────────────────────
        var margin = new Vector2(viewport.X * 0.025f, viewport.Y * 0.045f);
        var windowSize = viewport - margin * 2f;
        var window = new Control
        {
            Position = margin, Size = windowSize, ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(window);

        var backdrop = GvcUi.Rect(Colors.White, Vector2.Zero, windowSize);
        // Transparent interior: only the coloured grid lines, the battle scene shows through
        backdrop.Material = GvcUi.GridMaterial(new Color(palette.Backdrop, 0f), palette.Grid, 56f, windowSize);
        window.AddChild(backdrop);

        // The art covers the window at rest; the close-up scales it around the face
        if (contentSize == Vector2.Zero) contentSize = windowSize;
        var cover = Math.Max(windowSize.X / contentSize.X, windowSize.Y / contentSize.Y);
        var artSize = contentSize * cover;
        var restPosition = (windowSize - artSize) / 2f;
        var face = facePoint * artSize;
        var art = new Control
        {
            Size = artSize,
            PivotOffset = face,
            Position = windowSize / 2f - face,
            Scale = Vector2.One * (FaceZoom + 0.4f),
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        art.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        content.MouseFilter = Control.MouseFilterEnum.Ignore;
        window.AddChild(art);

        var flash = GvcUi.Rect(new Color(1, 1, 1, 0), Vector2.Zero, windowSize);
        window.AddChild(flash);

        // Gold frame with a dark inner line
        const float border = 14f;
        foreach (var (pos, size) in FrameRects(margin, windowSize, border))
        {
            root.AddChild(GvcUi.Rect(palette.Frame, pos, size));
        }
        foreach (var (pos, size) in FrameRects(margin + Vector2.One * border, windowSize - Vector2.One * border * 2f, 3f))
        {
            root.AddChild(GvcUi.Rect(palette.FrameInner, pos, size));
        }

        // ── The skill name banner ─────────────────────────────────────────
        var bannerHeight = viewport.Y * 0.2f;
        var bannerWidth = viewport.X * 1.3f;
        var banner = new Control
        {
            Size = new Vector2(bannerWidth, bannerHeight),
            PivotOffset = new Vector2(bannerWidth / 2f, bannerHeight / 2f),
            Position = new Vector2(-viewport.X * 0.15f - viewport.X * 1.4f, viewport.Y * 0.7f - bannerHeight / 2f),
            RotationDegrees = -7f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(banner);

        var bannerFill = GvcUi.Rect(Colors.White, Vector2.Zero, banner.Size);
        bannerFill.Material = GvcUi.GridMaterial(palette.BannerFill, new Color(palette.Accent, 0.45f), 34f, banner.Size);
        banner.AddChild(bannerFill);
        // Bright edges, a thin white line and a thicker accent one, like the example's tech stripes
        banner.AddChild(GvcUi.Rect(palette.Accent, new Vector2(0, -10f), new Vector2(bannerWidth, 8f)));
        banner.AddChild(GvcUi.Rect(Colors.White, new Vector2(viewport.X * 0.2f, -18f), new Vector2(bannerWidth * 0.5f, 3f)));
        banner.AddChild(GvcUi.Rect(palette.Accent, new Vector2(0, bannerHeight + 2f), new Vector2(bannerWidth, 8f)));
        banner.AddChild(GvcUi.Rect(Colors.White, new Vector2(viewport.X * 0.05f, bannerHeight + 15f), new Vector2(bannerWidth * 0.6f, 3f)));

        // Long names (Kirin XX's Rite) shrink to fit the screen's width
        var titleFont = GvcUi.SlantedBoldFont();
        var titleText = title.ToUpperInvariant();
        var fontSize = (int)(bannerHeight * 0.72f);
        if (titleFont != null)
        {
            var maxWidth = viewport.X * 0.86f;
            var width = titleFont.GetStringSize(titleText, HorizontalAlignment.Left, -1, fontSize).X;
            if (width > maxWidth) fontSize = Math.Max(12, (int)(fontSize * maxWidth / width));
        }
        var label = GvcUi.MakeLabel(fontSize, Colors.White, titleFont, 22, palette.Accent.Darkened(0.15f));
        label.Text = titleText;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Size = new Vector2(viewport.X, bannerHeight);
        label.Position = new Vector2(viewport.X * 0.15f, 0f);
        label.PivotOffset = label.Size / 2f;
        label.AddThemeConstantOverride("shadow_outline_size", 34);
        label.AddThemeColorOverride("font_shadow_color", new Color(palette.Accent, 0.55f));
        label.AddThemeConstantOverride("shadow_offset_x", 0);
        label.AddThemeConstantOverride("shadow_offset_y", 0);
        banner.AddChild(label);

        tree.Root.AddChild(layer);

        // The chant is laid out once in the tree: a Label only measures its theme's font size there
        var chantLabels = chant != null ? AddChant(root, viewport, chant, palette) : [];
        foreach (var (chantLabel, _, _, _) in chantLabels) root.MoveChild(chantLabel, banner.GetIndex());

        // ── Timeline ──────────────────────────────────────────────────────
        var hasChant = chantLabels.Count > 0;
        var faceHold = FaceHoldFor(hasChant);
        var tween = root.CreateTween().SetSpeedScale(SpeedScale(hasChant));
        tween.TweenProperty(root, "modulate:a", 1f, FadeIn);

        // Close-up: punch in on the face, then a slow zoom in while it holds (and the chant appears)
        tween.Parallel().TweenProperty(art, "scale", Vector2.One * FaceZoom, PunchIn)
            .SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tween.Chain().TweenProperty(art, "scale", Vector2.One * (FaceZoom + FacePush), faceHold - 0.1f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);

        // The chant slides slowly through the close-up (top and bottom from the left, middle from the right)
        foreach (var (chantLabel, restX, fromLeft, delay) in chantLabels)
        {
            var drift = viewport.X * 0.22f;
            chantLabel.Position = new Vector2(restX + (fromLeft ? -drift : drift), chantLabel.Position.Y);
            // The side lines drift a little past their rest; the centred one stops exactly in the middle
            tween.Parallel().TweenProperty(chantLabel, "position:x", restX + (fromLeft ? viewport.X * 0.02f : 0f),
                    PunchIn + faceHold - 0.1f - delay)
                .SetDelay(delay).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(chantLabel, "modulate:a", 1f, 0.18f).SetDelay(delay);
        }

        // Elastic de-zoom to the whole art, with a flash, while the name slams in
        tween.Chain().TweenProperty(flash, "color:a", 0.75f, Flash);
        // The chant bursts away in the cross zoom
        foreach (var (chantLabel, _, _, _) in chantLabels)
        {
            tween.Parallel().TweenProperty(chantLabel, "scale", Vector2.One * 1.35f, 0.2f)
                .SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(chantLabel, "modulate:a", 0f, 0.16f);
        }
        tween.Chain().TweenProperty(flash, "color:a", 0f, 0.25f);
        tween.Parallel().TweenProperty(art, "scale", Vector2.One, ZoomOut)
            .SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(art, "position", restPosition, ZoomOut)
            .SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(banner, "position:x", -viewport.X * 0.15f, 0.28f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        label.Scale = Vector2.One * 1.6f;
        label.Modulate = new Color(1, 1, 1, 0);
        tween.Parallel().TweenProperty(label, "scale", Vector2.One, 0.55f).SetDelay(0.12f)
            .SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(label, "modulate:a", 1f, 0.1f).SetDelay(0.12f);

        tween.Chain().TweenInterval(NameHold + extraHold);
        tween.Chain().TweenProperty(root, "modulate:a", 0f, FadeOut);
        tween.Chain().TweenCallback(Callable.From(layer.QueueFree));
    }

    /// <summary>
    /// The chant's three lines on opaque dark strips edged in the cut-in's colour (white text, thick dark outline): the top line on the upper left,
    /// the middle one centred (sliding in from the right), the bottom one lower centre-left, like the games. Hidden until the timeline brings
    /// them in. Returns each label with its resting x, which side it slides from, and its delay.
    /// </summary>
    private static List<(Label Label, float RestX, bool FromLeft, float Delay)> AddChant(Control root, Vector2 viewport,
        IReadOnlyList<string> lines, Palette palette)
    {
        var result = new List<(Label, float, bool, float)>();
        var font = GvcUi.BoldFont();
        var maxWidth = viewport.X * 0.8f;
        // Top, middle, bottom: (left edge as a fraction of the screen, vertical centre); the middle one is centred
        (float X, float Y)[] slots = [(0.12f, 0.28f), (0.5f, 0.52f), (0.2f, 0.76f)];
        for (var i = 0; i < Math.Min(lines.Count, slots.Length); i++)
        {
            var fromLeft = i != 1;
            var fontSize = (int)(viewport.Y * 0.12f);
            if (font != null)
            {
                var width = font.GetStringSize(lines[i], HorizontalAlignment.Left, -1, fontSize).X;
                if (width > maxWidth) fontSize = Math.Max(12, (int)(fontSize * maxWidth / width));
            }
            // Legibility first, whatever is behind: near-white fill, a thick near-black outline scaled to the size, a
            // hard dark drop shadow, and an opaque dark strip. No soft glow: it bled into the letters and the art.
            var outline = Math.Max(6, (int)(fontSize * 0.13f));
            var label = GvcUi.MakeLabel(fontSize, new Color(1f, 1f, 1f).Lerp(palette.Accent, 0.08f), font, outline,
                new Color(0.02f, 0.02f, 0.04f));
            label.Text = lines[i];
            var backing = new StyleBoxFlat
            {
                BgColor = new Color(palette.BannerFill.Darkened(0.35f), 0.96f),
                BorderColor = palette.Accent,
                BorderWidthTop = 4, BorderWidthBottom = 4,
                ContentMarginLeft = 40, ContentMarginRight = 40, ContentMarginTop = 4, ContentMarginBottom = 8,
                Skew = new Vector2(0.3f, 0f),
                ShadowColor = new Color(0f, 0f, 0f, 0.6f),
                ShadowSize = 18,
            };
            label.AddThemeStyleboxOverride("normal", backing);
            label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.85f));
            label.AddThemeConstantOverride("shadow_outline_size", outline);
            label.AddThemeConstantOverride("shadow_offset_x", Math.Max(3, fontSize / 22));
            label.AddThemeConstantOverride("shadow_offset_y", Math.Max(3, fontSize / 22));
            label.Modulate = new Color(1, 1, 1, 0);
            root.AddChild(label); // In the tree first, or its minimum size ignores the font size override
            label.Size = label.GetMinimumSize();
            // The skewed strip leans out past the label's box on both sides
            var lean = backing.Skew.X * label.Size.Y / 2f + 8f;
            var fit = viewport.X - lean * 2f - viewport.X * 0.04f;
            if (label.Size.X > fit)
            {
                label.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)(fontSize * fit / label.Size.X)));
                label.Size = Vector2.Zero;
                label.Size = label.GetMinimumSize();
            }
            label.PivotOffset = label.Size / 2f;
            // The middle line comes to rest centred on the screen; the others at their left edge, kept on screen
            var restX = fromLeft
                ? Math.Max(lean, Math.Min(viewport.X * slots[i].X, viewport.X * 0.96f - lean - label.Size.X))
                : (viewport.X - label.Size.X) / 2f;
            label.Position = new Vector2(restX, viewport.Y * slots[i].Y - label.Size.Y / 2f);
            result.Add((label, restX, fromLeft, i * 0.3f)); // One after the other, in reading order
        }
        return result;
    }

    /// <summary>The four sides of a rectangular frame of the given thickness, drawn outside the rectangle.</summary>
    private static IEnumerable<(Vector2 Position, Vector2 Size)> FrameRects(Vector2 position, Vector2 size, float thickness)
    {
        yield return (position - Vector2.One * thickness, new Vector2(size.X + thickness * 2f, thickness));
        yield return (new Vector2(position.X - thickness, position.Y + size.Y), new Vector2(size.X + thickness * 2f, thickness));
        yield return (new Vector2(position.X - thickness, position.Y), new Vector2(thickness, size.Y));
        yield return (new Vector2(position.X + size.X, position.Y), new Vector2(thickness, size.Y));
    }
}
