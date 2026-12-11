using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;
using StsGunvoltCopen.StsGunvoltCopenCode.Config;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// A "CONFIG" button on the character select screen, skinned like the Kudos indicator (<see cref="KudosDisplay"/>:
/// slanted glowing text over a slanted pink underline), shown while Copen and Gunvolt are selected. It opens a popup
/// with the mod's settings: BaseLib's own option controls for <see cref="GvcConfig"/> (the same as in the Mod
/// Configuration menu), saved when the popup closes. Visual only.
/// Each setting gets its description written under it (its "(PREFIX)-(SETTING).hover.desc" text, the Mod Configuration
/// menu's hover tip), and the dropdowns' current option label gets its color back (see <see cref="FixDropdownLabels"/>).
/// </summary>
[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
public static class ConfigPopup
{
    private const string ButtonName = "GvcConfigButton";
    private const string PopupName = "GvcConfigPopup";

    private static readonly Color Accent = KudosDisplay.CopenAccent;
    private const float ButtonWidth = 200f;
    private const float PanelWidth = 1000f;
    private const float PanelMaxHeight = 640f;

    [HarmonyPostfix]
    public static void Postfix(NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton)
    {
        // From the button: beta dropped SelectCharacter's characterModel parameter (on live it's the same model)
        var characterModel = charSelectButton.Character;
        try
        {
            var isDuo = characterModel is CopenGunvolt && !charSelectButton.IsLocked && !charSelectButton.IsRandom;
            var button = __instance.GetNodeOrNull<Control>(ButtonName);
            if (button == null)
            {
                if (!isDuo) return;
                button = MakeButton(__instance);
            }
            button.Visible = isDuo;
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Config button failed: {e}");
        }
    }

    // ── The button ───────────────────────────────────────────────────────────

    private static Control MakeButton(NCharacterSelectScreen screen)
    {
        var slanted = GvcUi.SlantedBoldFont();
        var root = new Button
        {
            Name = ButtonName,
            Flat = true,
            FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            CustomMinimumSize = new Vector2(ButtonWidth, 64f),
            Size = new Vector2(ButtonWidth, 64f),
            // Top right corner
            AnchorLeft = 1f,
            AnchorRight = 1f,
            OffsetLeft = -ButtonWidth - 48f,
            OffsetRight = -48f,
            OffsetTop = 36f,
            OffsetBottom = 100f,
        };
        var empty = new StyleBoxEmpty();
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
            root.AddThemeStyleboxOverride(state, empty);

        var tag = GvcUi.MakeLabel(13, Accent, slanted, 5, Accent.Darkened(0.75f));
        tag.Text = "MOD";
        tag.Position = new Vector2(14f, 0f);
        tag.Size = new Vector2(80f, 16f);
        root.AddChild(tag);

        var text = GvcUi.MakeLabel(32, Colors.White, slanted, 8, Accent.Darkened(0.55f));
        text.AddThemeConstantOverride("shadow_outline_size", 18);
        text.AddThemeColorOverride("font_shadow_color", new Color(Accent, 0.55f));
        text.AddThemeConstantOverride("shadow_offset_x", 0);
        text.AddThemeConstantOverride("shadow_offset_y", 0);
        text.Text = "CONFIG";
        text.Size = new Vector2(ButtonWidth, 40f);
        text.Position = new Vector2(0f, 8f);
        text.PivotOffset = text.Size / 2f;
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.VerticalAlignment = VerticalAlignment.Center;
        root.AddChild(text);

        // The Kudos' slanted underline: a thin white stroke over a thicker accent one
        var underline = new Control
        {
            Position = new Vector2(24f, 52f),
            RotationDegrees = -3f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        underline.AddChild(GvcUi.Rect(new Color(Accent, 0.85f), new Vector2(0f, 1f), new Vector2(ButtonWidth - 48f, 4f)));
        underline.AddChild(GvcUi.Rect(new Color(1f, 1f, 1f, 0.9f), new Vector2(14f, -2f), new Vector2(ButtonWidth - 84f, 2f)));
        root.AddChild(underline);

        // Hover: the word punches up and glows brighter, like the Kudos number when it rolls up
        root.MouseEntered += () =>
        {
            text.CreateTween().TweenProperty(text, "scale", Vector2.One * 1.12f, 0.12f)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            text.AddThemeColorOverride("font_shadow_color", new Color(Accent, 0.9f));
        };
        root.MouseExited += () =>
        {
            text.CreateTween().TweenProperty(text, "scale", Vector2.One, 0.12f);
            text.AddThemeColorOverride("font_shadow_color", new Color(Accent, 0.55f));
        };
        root.Pressed += () => Open(screen);

        screen.AddChild(root);
        return root;
    }

    // ── The popup ────────────────────────────────────────────────────────────

    private static void Open(NCharacterSelectScreen screen)
    {
        if (screen.GetNodeOrNull(PopupName) != null) return;
        if (ModConfigRegistry.Get(MainFile.ModId) is not { } config) return;

        var viewport = screen.GetViewportRect().Size;
        var popup = new Control
        {
            Name = PopupName,
            MouseFilter = Control.MouseFilterEnum.Stop,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            ZIndex = 50,
        };

        // Dims the screen; a click outside the panel closes it
        var backdrop = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.6f),
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        popup.AddChild(backdrop);

        var panelHeight = Math.Min(PanelMaxHeight, viewport.Y - 120f);
        var panel = new Panel
        {
            Position = new Vector2((viewport.X - PanelWidth) / 2f, (viewport.Y - panelHeight) / 2f),
            Size = new Vector2(PanelWidth, panelHeight),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.05f, 0.1f, 0.95f),
            BorderColor = new Color(Accent, 0.85f),
            BorderWidthLeft = 3, BorderWidthRight = 3, BorderWidthTop = 3, BorderWidthBottom = 3,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ShadowColor = new Color(Accent, 0.35f),
            ShadowSize = 18,
        });
        popup.AddChild(panel);

        // Header, Kudos style
        var slanted = GvcUi.SlantedBoldFont();
        var tag = GvcUi.MakeLabel(15, Accent, slanted, 5, Accent.Darkened(0.75f));
        tag.Text = "MOD CONFIG";
        tag.Position = new Vector2(28f, 14f);
        panel.AddChild(tag);
        var title = GvcUi.MakeLabel(40, Colors.White, slanted, 9, Accent.Darkened(0.55f));
        title.AddThemeConstantOverride("shadow_outline_size", 20);
        title.AddThemeColorOverride("font_shadow_color", new Color(Accent, 0.55f));
        title.AddThemeConstantOverride("shadow_offset_x", 0);
        title.AddThemeConstantOverride("shadow_offset_y", 0);
        title.Text = "COPEN & GUNVOLT";
        title.Size = new Vector2(PanelWidth, 50f);
        title.Position = new Vector2(0f, 26f);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        panel.AddChild(title);
        var underline = new Control { Position = new Vector2(PanelWidth / 2f - 220f, 82f), RotationDegrees = -1.5f };
        underline.AddChild(GvcUi.Rect(new Color(Accent, 0.85f), new Vector2(0f, 1f), new Vector2(440f, 4f)));
        underline.AddChild(GvcUi.Rect(new Color(1f, 1f, 1f, 0.9f), new Vector2(30f, -2f), new Vector2(380f, 2f)));
        panel.AddChild(underline);

        // Close (top right of the panel)
        var close = GvcUi.MakeLabel(30, Colors.White, slanted, 6, Accent.Darkened(0.55f));
        close.Text = "X";
        close.Position = new Vector2(PanelWidth - 50f, 10f);
        close.Size = new Vector2(36f, 36f);
        close.HorizontalAlignment = HorizontalAlignment.Center;
        close.MouseFilter = Control.MouseFilterEnum.Stop;
        close.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        panel.AddChild(close);

        // The settings themselves: BaseLib's controls, as in the Mod Configuration menu
        const float top = 100f;
        var scroll = new ScrollContainer
        {
            Position = new Vector2(24f, top),
            Size = new Vector2(PanelWidth - 48f, panelHeight - top - 16f),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel.AddChild(scroll);
        var options = new VBoxContainer
        {
            Name = "VBoxContainer",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        scroll.AddChild(options);
        screen.AddChild(popup);
        try
        {
            config.SetupConfigUI(options);
            AddDescriptions(config, options);
            FixDropdownLabels(options);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Config popup failed: {e}");
            popup.QueueFree();
            return;
        }

        var closed = false;
        void Close()
        {
            if (closed) return;
            closed = true;
            Save(config);
            popup.QueueFree();
        }
        backdrop.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Close();
        };
        close.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Close();
        };
        // Leaving the screen with it open still saves
        popup.TreeExiting += () =>
        {
            if (closed) return;
            closed = true;
            Save(config);
        };
    }

    /// <summary>
    /// Writes each setting's description under its row (instead of the Mod Configuration menu's hover tip, which the
    /// popup drops so it doesn't show twice).
    /// </summary>
    private static void AddDescriptions(ModConfig config, Control options)
    {
        foreach (var row in Descendants<NConfigOptionRow>(options).ToList())
        {
            var key = $"{config.ModPrefix}{StringHelper.Slugify(row.Name.ToString())}.hover.desc";
            if (LocString.GetIfExists("settings_ui", key) is not { } desc) continue;
            row.RemoveHoverTip();

            var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            margin.AddThemeConstantOverride("margin_left", 24);
            margin.AddThemeConstantOverride("margin_right", 24);
            margin.AddThemeConstantOverride("margin_bottom", 14);
            var text = new RichTextLabel
            {
                BbcodeEnabled = true,
                FitContent = true,
                ScrollActive = false,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                Text = PlainBbcode(desc.GetFormattedText()),
            };
            text.AddThemeFontSizeOverride("normal_font_size", 20);
            text.AddThemeFontSizeOverride("bold_font_size", 20);
            text.AddThemeColorOverride("default_color", new Color(0.82f, 0.8f, 0.88f));
            margin.AddChild(text);

            var parent = row.GetParent();
            parent.AddChild(margin);
            parent.MoveChild(margin, row.GetIndex() + 1);
        }
    }

    /// <summary>The game's color tags ([gold]...[/gold]) only work in its own labels: plain Godot [color] tags.</summary>
    private static readonly Dictionary<string, string> GameColors = new()
    {
        ["gold"] = "efc851",
        ["blue"] = "87ceeb",
        ["red"] = "ff5555",
        ["green"] = "7fff00",
        ["purple"] = "ee82ee",
        ["orange"] = "ffa518",
        ["pink"] = "ff78a0",
        ["aqua"] = "2aebbe",
    };

    private static string PlainBbcode(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text, @"\[(/?)([a-z]+)\]", m =>
        {
            if (!GameColors.TryGetValue(m.Groups[2].Value, out var hex)) return m.Value;
            return m.Groups[1].Value == "/" ? "[/color]" : $"[color=#{hex}]";
        });

    /// <summary>
    /// The game's dropdown leaves its current option label's color to the theme (it's tinted gold on top): fine in the
    /// settings screen, black under the character select screen's theme. Gives it white, so the tint shows as intended.
    /// </summary>
    private static void FixDropdownLabels(Control options)
    {
        foreach (var dropdown in Descendants<NDropdown>(options))
        {
            dropdown.GetNodeOrNull<Control>("%Label")?.AddThemeColorOverride("font_color", Colors.White);
        }
    }

    private static IEnumerable<T> Descendants<T>(Node node) where T : Node
    {
        foreach (var child in node.GetChildren())
        {
            if (child is T match) yield return match;
            foreach (var deeper in Descendants<T>(child)) yield return deeper;
        }
    }

    private static void Save(ModConfig config)
    {
        try
        {
            config.Save();
            if (config is SimpleModConfig simple) simple.ClearUIEventHandlers();
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Config save failed: {e}");
        }
    }
}
