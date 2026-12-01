using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The button at the duo's bottom left (Buffer's icon, tinted blue) that opens the <see cref="ImagePulsePile"/>, like
/// the Draw/Discard Pile buttons. Shows how many cards are in it, dimmed while it's empty. Played Image Pulses fly
/// into it (<see cref="ImagePulsePile.GetTargetPosition"/>).
/// </summary>
public sealed class ImagePulsePileButton
{
    private static readonly Color Tint = new("3aa0ff");
    private const float Size = 44f;
    private const float EmptyAlpha = 0.45f;
    private const float HoverScale = 1.15f;

    /// <summary>The button of each player on screen.</summary>
    private static readonly Dictionary<Player, ImagePulsePileButton> Live = new();

    public Control Root { get; }

    private readonly Player _player;
    private readonly TextureRect _icon;
    private readonly Label _count;
    private CardPile? _pile;
    private Tween? _bump;

    public ImagePulsePileButton(Player player, Vector2 position)
    {
        _player = player;
        Root = new Control
        {
            Name = "GvcIpPileButton",
            Position = position,
            Size = new Vector2(Size, Size),
            PivotOffset = new Vector2(Size, Size) / 2f,
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };

        _icon = new TextureRect
        {
            Texture = ModelDb.Power<BufferPower>().Icon,
            Size = Root.Size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SelfModulate = Tint,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Root.AddChild(_icon);

        _count = GvcUi.MakeLabel(18, Colors.White, GvcUi.BoldFont(), 6, Colors.Black);
        _count.Size = new Vector2(30f, 22f);
        _count.Position = new Vector2(Size - 20f, Size - 18f);
        _count.HorizontalAlignment = HorizontalAlignment.Center;
        _count.MouseFilter = Control.MouseFilterEnum.Ignore;
        Root.AddChild(_count);

        DuoVisuals.HookHoverTip(Root, Tip);
        Root.MouseEntered += () => Bump(HoverScale);
        Root.MouseExited += () => Bump(1f);
        Root.GuiInput += OnGuiInput;

        Live[player] = this;
        Root.TreeExiting += () =>
        {
            if (Live.GetValueOrDefault(player) == this) Live.Remove(player);
            Unbind();
        };

        Bind();
    }

    /// <summary>Where cards fly to: the button's centre on screen (null when it isn't shown).</summary>
    public static Vector2? ScreenCenter(Player player)
    {
        if (!Live.TryGetValue(player, out var button) || !GodotObject.IsInstanceValid(button.Root)
            || !button.Root.IsVisibleInTree()) return null;
        return button.Root.GetGlobalTransformWithCanvas() * (button.Root.Size / 2f);
    }

    /// <summary>Follows the current combat's pile (each combat has its own). Call when the combat state changes.</summary>
    public void Bind()
    {
        var pile = ImagePulsePile.For(_player);
        if (pile != _pile)
        {
            Unbind();
            _pile = pile;
            if (_pile != null) _pile.ContentsChanged += Refresh;
        }
        Refresh();
    }

    private void Unbind()
    {
        if (_pile != null) _pile.ContentsChanged -= Refresh;
        _pile = null;
    }

    private void Refresh()
    {
        if (!GodotObject.IsInstanceValid(Root)) return;
        var count = _pile?.Cards.Count ?? 0;
        _count.Text = count.ToString();
        Root.Modulate = new Color(1f, 1f, 1f, count > 0 ? 1f : EmptyAlpha);
    }

    private void Bump(float scale)
    {
        _bump?.Kill();
        _bump = Root.CreateTween();
        _bump.TweenProperty(Root, "scale", Vector2.One * scale, 0.08f);
    }

    private void OnGuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) return;
        Root.AcceptEvent();
        try
        {
            Open();
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Image Pulse pile button failed: {e}");
        }
    }

    /// <summary>Opens (or closes) the pile's screen, like the Draw/Discard Pile buttons.</summary>
    private void Open()
    {
        Bind();
        if (_pile == null || !CombatManager.Instance.IsInProgress) return;
        if (NTargetManager.Instance.IsInSelection) NTargetManager.Instance.CancelTargeting();

        if (_pile.IsEmpty)
        {
            if (NCapstoneContainer.Instance is { InUse: true } container) container.Close();
            var text = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-IP_PILE.empty").GetFormattedText();
            if (NThoughtBubbleVfx.Create(text, _player.Creature, 2.0) is { } bubble)
                NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(bubble);
            return;
        }

        if (NCapstoneContainer.Instance?.CurrentCapstoneScreen is NCardPileScreen screen && screen.Pile == _pile)
            NCapstoneContainer.Instance.Close();
        else
            NCardPileScreen.ShowScreen(_pile, []);
    }

    private IHoverTip Tip()
    {
        var description = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-IP_PILE.description");
        description.Add("Count", _pile?.Cards.Count ?? 0);
        return new HoverTip(new LocString("static_hover_tips", "STSGUNVOLTCOPEN-IP_PILE.title"), description);
    }
}
