using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.sts2.Core.Nodes.TopBar;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The duo's HP outside the combat HUD: on the top bar and the character select screen, the heart icon becomes the
/// Tagged-In character's head, with the partner's head and HP underneath in a smaller size. Visual only.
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
        [HarmonyPostfix]
        public static void Postfix(NTopBarHp __instance, Player player)
        {
            if (!DuoSave.IsDuo(player) || FindIcon(__instance) is not { } icon) return;

            void Refresh()
            {
                if (!GodotObject.IsInstanceValid(icon)) return;
                var active = DuoSave.Active(player);
                var (hp, max) = DuoSave.GetHp(player, active.Other());
                ShowDuo(icon, active, hp, max);
            }

            // Tag-In, partner HP and layout changes all show up within a quarter second
            var timer = new Godot.Timer { WaitTime = 0.25, Autostart = true, Name = "GvcDuoHpRefresh" };
            timer.Timeout += Refresh;
            __instance.AddChild(timer);
            Callable.From(Refresh).CallDeferred();
        }
    }

    // ── Character select ─────────────────────────────────────────────────────

    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
    public static class CharacterSelectPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton,
            CharacterModel characterModel)
        {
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
