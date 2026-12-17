using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.sts2.Core.Nodes.TopBar;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The duo's HP outside the combat HUD: on the top bar, the heart icon becomes the Tagged-In character's head, with the
/// partner's head and HP right after the HP in a smaller size, before the Gold. On the character select screen, the
/// partner's head and HP are under the HP instead. In multiplayer, the player
/// list on the left shows the Tagged-In character's head as the big icon, with the partner's head and health bar under
/// each duo's health bar. Visual only.
/// </summary>
public static class DuoHpDisplays
{
    private const string PartnerRowName = "GvcPartnerHp";
    private const string OriginalIconMeta = "gvc_original_icon";
    private const string OriginalMinSizeMeta = "gvc_original_min_size";
    private const string BaseHeightMeta = "gvc_base_height";
    private const float PartnerRowRoom = 20f;

    /// <summary>The heart icon of an HP display: its first TextureRect.</summary>
    private static TextureRect? FindIcon(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is TextureRect rect) return rect;
            if (FindIcon(child) is { } found) return found;
        }
        return null;
    }

    /// <summary>Swaps the heart for <paramref name="active"/>'s head and shows the partner's HP below it.</summary>
    private static void ShowDuo(TextureRect icon, DuoMember active, int partnerHp, int partnerMaxHp)
    {
        if (!icon.HasMeta(OriginalIconMeta)) icon.SetMeta(OriginalIconMeta, icon.Texture);
        icon.Texture = GvcUi.Head(active);
        icon.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;

        var row = icon.GetNodeOrNull<Control>(PartnerRowName);
        if (row == null)
        {
            row = new Control { Name = PartnerRowName, MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddChild(new TextureRect
            {
                Name = "Head",
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            var label = GvcUi.MakeLabel(15, Colors.White, GvcUi.BoldFont(), 4);
            label.Name = "Hp";
            row.AddChild(label);
            icon.AddChild(row);
        }

        // Sized from the icon, so it follows the display's scale
        var size = Math.Max(16f, icon.Size.Y * 0.55f);
        row.Position = new Vector2(0f, icon.Size.Y - 2f);
        var head = row.GetNode<TextureRect>("Head");
        head.Texture = GvcUi.Head(active.Other());
        head.Size = new Vector2(size, size);
        head.Modulate = partnerHp <= 0 ? new Color(0.4f, 0.4f, 0.4f) : Colors.White;
        var hp = row.GetNode<Label>("Hp");
        hp.Text = partnerHp <= 0 ? "KO" : $"{partnerHp}/{partnerMaxHp}";
        hp.AddThemeColorOverride("font_color", partnerHp <= 0 ? new Color("ff4a4a") : new Color("ff8f8f"));
        hp.Position = new Vector2(size + 3f, (size - 22f) / 2f);
        row.Visible = true;
    }

    private static void Restore(TextureRect icon)
    {
        if (icon.HasMeta(OriginalIconMeta))
        {
            icon.Texture = icon.GetMeta(OriginalIconMeta).As<Texture2D>();
            icon.TextureFilter = CanvasItem.TextureFilterEnum.ParentNode;
        }
        if (icon.GetNodeOrNull<Control>(PartnerRowName) is { } row) row.Visible = false;
    }

    // ── Top bar ──────────────────────────────────────────────────────────────

    [HarmonyPatch(typeof(NTopBarHp), nameof(NTopBarHp.Initialize))]
    public static class TopBarPatch
    {
        private const string NodeName = "GvcTopBarPartnerHp";
        private const float HeadSize = 40f;   // The heart is 53x80
        private const int FontSize = 24;      // The HP is 32

        [HarmonyPostfix]
        public static void Postfix(NTopBarHp __instance, Player player)
        {
            if (!DuoSave.IsDuo(player)) return;
            Callable.From(() => Attach(__instance, player)).CallDeferred();
        }

        /// <summary>
        /// The heart becomes the Tagged-In one's head, and the partner's head and HP sit right after the HP, smaller,
        /// before the Gold (like the Shion mod's Rings counter).
        /// </summary>
        private static void Attach(NTopBarHp hpNode, Player player)
        {
            if (!GodotObject.IsInstanceValid(hpNode) || FindIcon(hpNode) is not { } icon ||
                hpNode.GetParent() is not { } parent) return;
            parent.GetNodeOrNull(NodeName)?.QueueFree();

            var box = new HBoxContainer
            {
                Name = NodeName,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                CustomMinimumSize = new Vector2(0f, hpNode.Size.Y),
            };
            box.AddThemeConstantOverride("separation", 4);
            var head = new TextureRect
            {
                CustomMinimumSize = new Vector2(HeadSize, HeadSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            box.AddChild(head);

            // A copy of the HP label, so it matches its look (font, outline, shadow), smaller
            Label label;
            if (hpNode.GetNodeOrNull<Label>("%HpLabel") is { } hpLabel)
            {
                label = (Label)hpLabel.Duplicate();
                label.UniqueNameInOwner = false;
                label.CustomMinimumSize = Vector2.Zero;
                label.AddThemeFontSizeOverride("font_size", FontSize);
                label.AddThemeConstantOverride("outline_size", 10);
            }
            else
            {
                label = GvcUi.MakeLabel(FontSize, Colors.White, GvcUi.BoldFont(), 8);
            }
            label.Name = "Hp";
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            box.AddChild(label);

            parent.AddChild(box);
            if (parent is Container)
            {
                parent.MoveChild(box, hpNode.GetIndex() + 1);
            }
            else
            {
                box.Position = hpNode.Position + new Vector2(hpNode.Size.X + 12f, 0f);
            }

            void Refresh()
            {
                if (!GodotObject.IsInstanceValid(icon) || !GodotObject.IsInstanceValid(box)) return;
                var active = DuoSave.Active(player);
                var partner = active.Other();
                if (!icon.HasMeta(OriginalIconMeta)) icon.SetMeta(OriginalIconMeta, icon.Texture);
                icon.Texture = GvcUi.Head(active);
                icon.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;

                var (hp, max) = DuoSave.GetHp(player, partner);
                head.Texture = GvcUi.Head(partner);
                head.Modulate = hp <= 0 ? new Color(0.4f, 0.4f, 0.4f) : Colors.White;
                label.Text = hp <= 0 ? "KO" : $"{hp}/{max}";
                label.AddThemeColorOverride("font_color", hp <= 0 ? new Color("ff4a4a") : new Color("ff8f8f"));
            }

            // Tag-In and partner HP changes show up within a quarter second
            var timer = new Godot.Timer { WaitTime = 0.25, Autostart = true, Name = "GvcDuoHpRefresh" };
            timer.Timeout += Refresh;
            box.AddChild(timer);
            Refresh();
        }
    }

    // ── Multiplayer player list ──────────────────────────────────────────────

    [HarmonyPatch(typeof(NMultiplayerPlayerState), nameof(NMultiplayerPlayerState._Ready))]
    public static class MultiplayerPlayerStatePatch
    {
        private const float RowTop = 58f;    // The health bar spans y 41-56 in the entry
        private const float RowLeft = 63f;   // Lined up with the health bar
        private const float HeadSize = 20f;
        private const float BarHeight = 14f;

        // Same width rule as the entry's own health bar (175 px at 80 max HP)
        private const float RefMaxHp = 80f;
        private const float RefWidth = 175f;
        private const float MinBarWidth = 40f;

        private static readonly Color BarBack = new(0.08f, 0.05f, 0.06f, 0.85f);
        private static readonly Color BarBorder = new(0f, 0f, 0f, 0.9f);
        private static readonly Color BarFill = new("c8303a");
        private static readonly Color BarFillTop = new("ef5a5f");
        private static readonly Color KoRed = new("ff4a4a");

        [HarmonyPostfix]
        public static void Postfix(NMultiplayerPlayerState __instance)
        {
            var player = __instance.Player;
            if (!DuoSave.IsDuo(player)) return;

            var row = new Control
            {
                Name = PartnerRowName,
                Position = new Vector2(RowLeft, RowTop),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            var head = new TextureRect
            {
                Size = new Vector2(HeadSize, HeadSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            row.AddChild(head);

            // The partner's health bar, after their head: a smaller take on the entry's own
            var bar = new Panel
            {
                Name = "Bar",
                Position = new Vector2(HeadSize + 4f, (HeadSize - BarHeight) / 2f),
                Size = new Vector2(RefWidth, BarHeight),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            bar.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = BarBack,
                BorderColor = BarBorder,
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3,
            });
            var fill = new ColorRect
            {
                Name = "Fill",
                Color = BarFill,
                Position = new Vector2(2f, 2f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            bar.AddChild(fill);
            var shine = new ColorRect
            {
                Name = "Shine",
                Color = BarFillTop,
                Position = Vector2.Zero,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            fill.AddChild(shine);
            var hp = GvcUi.MakeLabel(13, Colors.White, GvcUi.BoldFont(), 4);
            hp.HorizontalAlignment = HorizontalAlignment.Center;
            hp.VerticalAlignment = VerticalAlignment.Center;
            hp.MouseFilter = Control.MouseFilterEnum.Ignore;
            bar.AddChild(hp);
            row.AddChild(bar);
            __instance.AddChild(row);

            // The big icon shows whoever is Tagged-In instead of the duo's icon
            var icon = __instance.GetNodeOrNull<TextureRect>("%CharacterIcon");
            if (icon != null)
            {
                icon.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
                icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            }

            // Beta only (null on live): the outline behind the icon follows the head too
            var outline = __instance.GetNodeOrNull<TextureRect>("%CharacterOutline");
            if (outline != null)
            {
                outline.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                outline.AnchorLeft = outline.AnchorTop = -GvcUi.HeadOutlineMargin;
                outline.AnchorRight = outline.AnchorBottom = 1f + GvcUi.HeadOutlineMargin;
                outline.OffsetLeft = outline.OffsetTop = outline.OffsetRight = outline.OffsetBottom = 0f;
            }

            // The list is a VBoxContainer: a taller entry pushes the next players down
            __instance.CustomMinimumSize += new Vector2(0f, HeadSize + 2f);

            void Refresh()
            {
                if (!GodotObject.IsInstanceValid(row)) return;
                var active = DuoSave.Active(player);
                var partner = active.Other();
                if (icon != null && GodotObject.IsInstanceValid(icon) && GvcUi.Head(active) is { } activeHead)
                    icon.Texture = activeHead;
                if (outline != null && GodotObject.IsInstanceValid(outline) && GvcUi.HeadOutline(active) is { } activeOutline)
                    outline.Texture = activeOutline;
                var (partnerHp, partnerMax) = DuoSave.GetHp(player, partner);
                head.Texture = GvcUi.Head(partner);
                head.Modulate = partnerHp <= 0 ? new Color(0.4f, 0.4f, 0.4f) : Colors.White;

                var width = Math.Max(MinBarWidth, partnerMax / RefMaxHp * RefWidth);
                bar.Size = new Vector2(width, BarHeight);
                var inner = new Vector2(width - 4f, BarHeight - 4f);
                var ratio = partnerMax <= 0 ? 0f : Math.Clamp((float)partnerHp / partnerMax, 0f, 1f);
                fill.Size = new Vector2(inner.X * ratio, inner.Y);
                shine.Size = new Vector2(fill.Size.X, Math.Max(1f, inner.Y * 0.35f));
                fill.Visible = partnerHp > 0;
                hp.Size = bar.Size;
                hp.Position = new Vector2(0f, -1f);
                hp.Text = partnerHp <= 0 ? "KO" : $"{partnerHp}/{partnerMax}";
                hp.AddThemeColorOverride("font_color", partnerHp <= 0 ? KoRed : Colors.White);
            }

            // Tag-In and partner HP changes (also the remote players') show up within a quarter second
            var timer = new Godot.Timer { WaitTime = 0.25, Autostart = true, Name = "GvcDuoHpRefresh" };
            timer.Timeout += Refresh;
            row.AddChild(timer);
            Refresh();
        }
    }

    // ── Character select ─────────────────────────────────────────────────────

    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
    public static class CharacterSelectPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton)
        {
            // From the button: beta dropped SelectCharacter's characterModel parameter (on live it's the same model)
            var characterModel = charSelectButton.Character;
            var isDuo = characterModel is CopenGunvolt && !charSelectButton.IsLocked && !charSelectButton.IsRandom;

            if (__instance.GetNodeOrNull("InfoPanel/VBoxContainer/HpGoldSpacer/HpGold/Hp") is { } hpNode &&
                FindIcon(hpNode) is { } icon)
            {
                if (isDuo) ShowDuo(icon, DuoMember.Copen, CopenGunvolt.GunvoltStartingHp, CopenGunvolt.GunvoltStartingHp);
                else Restore(icon);
                // The HP line sits in a spacer row: growing that row is what pushes the description down
                MakeRoomForPartnerRow(__instance.GetNodeOrNull<Control>("InfoPanel/VBoxContainer/HpGoldSpacer"), isDuo);
            }

        }

        /// <summary>Grows the HP line so the partner's row under it doesn't overlap the description.</summary>
        private static void MakeRoomForPartnerRow(Control? hp, bool isDuo)
        {
            if (hp == null) return;
            if (!hp.HasMeta(OriginalMinSizeMeta))
            {
                hp.SetMeta(OriginalMinSizeMeta, hp.CustomMinimumSize);
                hp.SetMeta(BaseHeightMeta, Math.Max(hp.CustomMinimumSize.Y, hp.Size.Y)); // Before any growth
            }
            var original = hp.GetMeta(OriginalMinSizeMeta).AsVector2();
            var baseHeight = hp.GetMeta(BaseHeightMeta).AsSingle();
            hp.CustomMinimumSize = isDuo ? new Vector2(original.X, baseHeight + PartnerRowRoom) : original;
        }
    }
}
