using Godot;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Copen's Kudos above the duo, Gunvolt style: a big slanted glowing number that rolls up as Kudos are earned, a
/// slanted underline with the 3 hit squares, and credit notifications ("CERBERUS STRIKE + 60") sliding in under it for
/// everything that earns Kudos. Losing them (3rd hit) crashes the number to 0 in red.
/// Gunvolt's own Kudos (Sprinting Through Darkness) show as a small blue "+N" next to the number, and his credits are
/// blue. Other characters with Kudos get one in their own colour (<see cref="OtherKudosVisuals"/>). Visual only.
/// </summary>
public sealed class KudosDisplay
{
    /// <summary>Copen's pink.</summary>
    public static readonly Color CopenAccent = new("ff8ad1");
    /// <summary>Gunvolt's blue.</summary>
    public static readonly Color GunvoltAccent = new("3ec8ff");
    private static readonly Color LossRed = new(1f, 0.18f, 0.22f);
    private static readonly Color Empty = new(0.1f, 0.1f, 0.15f, 0.8f);
    private static readonly Color SquareMid = new("ffd84a");
    private static readonly Color SquareLow = new("ff4a4a");

    private const float Width = 240f;
    private const float CreditTop = 76f;
    private const float CreditHeight = 22f;
    private const float CreditSpacing = 25f;
    private const int MaxCredits = 4;
    private const float CreditHold = 1.6f;
    /// <summary>How long the number takes to fall to 0 when Kudos are lost.</summary>
    private const float DrainTime = 0.45f;

    public Control Root { get; }

    private readonly Label _number;
    private readonly Label _gathered;
    private readonly Label _max;
    private readonly Font? _numberFont;
    private readonly ColorRect[] _squares = new ColorRect[EpKudos.KudosHitsAllowed];
    private readonly Control _credits;
    private readonly List<Control> _creditEntries = new();

    private float _shown;
    private int _target;
    private Tween? _numberTween;
    private Tween? _gatheredTween;

    /// <summary>Its colour: Copen's pink, or another character's own.</summary>
    private readonly Color _accent;

    /// <param name="accent">Its colour (default: Copen's pink).</param>
    public KudosDisplay(Vector2 position, Color? accent = null)
    {
        _accent = accent ?? CopenAccent;
        Root = new Control
        {
            Name = "GvcKudos",
            Position = position,
            Size = new Vector2(Width, 70f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };

        var slanted = GvcUi.SlantedBoldFont();

        var tag = GvcUi.MakeLabel(15, _accent, slanted, 5, _accent.Darkened(0.75f));
        tag.Text = "KUDOS";
        tag.Position = new Vector2(14f, 0f);
        tag.Size = new Vector2(80f, 18f);
        Root.AddChild(tag);

        _number = GvcUi.MakeLabel(44, Colors.White, slanted, 9, _accent.Darkened(0.55f));
        _number.AddThemeConstantOverride("shadow_outline_size", 22);
        _number.AddThemeColorOverride("font_shadow_color", new Color(_accent, 0.55f));
        _number.AddThemeConstantOverride("shadow_offset_x", 0);
        _number.AddThemeConstantOverride("shadow_offset_y", 0);
        _number.Text = "0";
        _number.Size = new Vector2(Width, 52f);
        _number.Position = new Vector2(0f, 4f);
        _number.PivotOffset = _number.Size / 2f;
        _number.HorizontalAlignment = HorizontalAlignment.Center;
        _number.VerticalAlignment = VerticalAlignment.Center;
        Root.AddChild(_number);
        _numberFont = slanted;

        // "/max" in small, right after the number (follows its width as it rolls)
        _max = GvcUi.MakeLabel(16, new Color(1f, 1f, 1f, 0.75f), slanted, 4, _accent.Darkened(0.7f));
        _max.Size = new Vector2(70f, 20f);
        _max.Position = new Vector2(Width / 2f, 32f);
        _max.VerticalAlignment = VerticalAlignment.Center;
        Root.AddChild(_max);
        PlaceMax();

        _gathered = GvcUi.MakeLabel(18, GunvoltAccent, slanted, 5, GunvoltAccent.Darkened(0.7f));
        _gathered.Size = new Vector2(70f, 22f);
        _gathered.Position = new Vector2(Width - 66f, 2f);
        _gathered.HorizontalAlignment = HorizontalAlignment.Right;
        _gathered.Visible = false;
        Root.AddChild(_gathered);

        // The slanted underline: a thin white stroke over a thicker accent one
        var underline = new Control { Position = new Vector2(36f, 58f), RotationDegrees = -3f, MouseFilter = Control.MouseFilterEnum.Ignore };
        underline.AddChild(GvcUi.Rect(new Color(_accent, 0.85f), new Vector2(0f, 1f), new Vector2(Width - 72f, 4f)));
        underline.AddChild(GvcUi.Rect(new Color(1f, 1f, 1f, 0.9f), new Vector2(18f, -2f), new Vector2(Width - 120f, 2f)));
        Root.AddChild(underline);

        // Hits left before the Kudos are lost, at the end of the underline
        for (var i = 0; i < _squares.Length; i++)
        {
            _squares[i] = GvcUi.Rect(Empty, new Vector2(Width / 2f - 26f + i * 18f, 64f), new Vector2(14f, 7f));
            Root.AddChild(_squares[i]);
        }

        _credits = new Control { Position = new Vector2(24f, CreditTop), MouseFilter = Control.MouseFilterEnum.Ignore };
        Root.AddChild(_credits);
    }

    /// <summary>Shows the current values (the number rolls to <paramref name="kudos"/>).</summary>
    public void Refresh(int kudos, int maxKudos, int gunvoltKudos, bool gathering, int hitsLeft, float alpha)
    {
        _max.Text = $"/{maxKudos}";
        SetTarget(kudos);

        _gathered.Visible = gathering;
        if (gathering) _gathered.Text = $"+{gunvoltKudos}";

        var squareColor = hitsLeft switch { >= 3 => _accent, 2 => SquareMid, _ => SquareLow };
        for (var i = 0; i < _squares.Length; i++) _squares[i].Color = i < hitsLeft ? squareColor : Empty;

        Root.Modulate = new Color(1f, 1f, 1f, alpha);
    }

    /// <summary>Rolls the number to <paramref name="value"/>: up with a punch, down quickly.</summary>
    private void SetTarget(int value)
    {
        if (value == _target) return;
        var gain = value > _target;
        _target = value;
        _numberTween?.Kill();
        _numberTween = _number.CreateTween().SetParallel();
        _numberTween.TweenMethod(Callable.From<float>(SetShown), _shown, (float)value, gain ? 0.35f : 0.25f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        if (!gain) return;
        _number.Scale = Vector2.One * 1.25f;
        _number.Modulate = new Color(1.6f, 1.3f, 1.5f);
        _numberTween.TweenProperty(_number, "scale", Vector2.One, 0.4f)
            .SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        _numberTween.TweenProperty(_number, "modulate", Colors.White, 0.3f);
    }

    private void SetShown(float value)
    {
        _shown = value;
        if (!GodotObject.IsInstanceValid(_number)) return;
        _number.Text = ((int)Math.Round(value)).ToString();
        PlaceMax();
    }

    /// <summary>Keeps the "/max" just right of the (centered) number.</summary>
    private void PlaceMax()
    {
        if (!GodotObject.IsInstanceValid(_max)) return;
        var text = _number.Text;
        var width = _numberFont?.GetStringSize(text, HorizontalAlignment.Left, -1, 44).X ?? text.Length * 26f;
        _max.Position = new Vector2(Width / 2f + width / 2f + 4f, _max.Position.Y);
    }

    /// <summary>Kudos lost: the number turns red, shakes, and falls to 0 fast (Gunvolt's "+N" flashes red).</summary>
    public void PlayLoss(bool gunvoltPool)
    {
        if (gunvoltPool)
        {
            _gatheredTween?.Kill();
            _gathered.Modulate = LossRed * 1.4f;
            _gatheredTween = _gathered.CreateTween();
            _gatheredTween.TweenProperty(_gathered, "modulate", Colors.White, 0.6f).SetDelay(0.4f);
            return;
        }

        _target = 0;
        _numberTween?.Kill();
        if (_shown > 0f) ModSfx.PlayFor(ModSfx.KudosTickDown, DrainTime);
        _number.Scale = Vector2.One * 1.15f;
        _number.Modulate = LossRed;
        var restX = _number.Position.X;
        _numberTween = _number.CreateTween().SetParallel();
        _numberTween.TweenMethod(Callable.From<float>(SetShown), _shown, 0f, DrainTime)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _numberTween.TweenProperty(_number, "scale", Vector2.One, 0.45f);
        // A short shake while it drains
        for (var i = 0; i < 6; i++)
        {
            _numberTween.TweenProperty(_number, "position:x", restX + (i % 2 == 0 ? 6f : -6f) * (1f - i / 6f), 0.04f)
                .SetDelay(i * 0.045f);
        }
        _numberTween.TweenProperty(_number, "position:x", restX, 0.04f).SetDelay(0.28f);
        // Stays red a moment on 0, then back to white
        _numberTween.Chain().TweenProperty(_number, "modulate", Colors.White, 0.5f).SetDelay(0.45f);
    }

    /// <summary>A credit notification under the number: "(CREDIT) + (amount)", slides in, holds, fades out.</summary>
    public void AddCredit(string credit, int amount, bool gunvoltPool)
    {
        ModSfx.Play(ModSfx.KudosGain);
        var accent = gunvoltPool ? GunvoltAccent : _accent;
        var font = GvcUi.SlantedBoldFont();
        var text = $"{credit.ToUpperInvariant()}  + {amount}";
        const int fontSize = 15;
        var textWidth = font?.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X ?? text.Length * 9f;
        var width = textWidth + 34f;

        var entry = new Control { Size = new Vector2(width, CreditHeight), MouseFilter = Control.MouseFilterEnum.Ignore };
        var inner = new Control { Size = entry.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        entry.AddChild(inner);
        // A dark slanted tag with an accent edge and a thin accent line under it
        inner.AddChild(new Polygon2D
        {
            Polygon = [new Vector2(8f, 0f), new Vector2(width, 0f), new Vector2(width - 8f, CreditHeight), new Vector2(0f, CreditHeight)],
            Color = new Color(0.03f, 0.04f, 0.1f, 0.88f),
        });
        inner.AddChild(new Polygon2D
        {
            Polygon = [new Vector2(8f, 0f), new Vector2(14f, 0f), new Vector2(6f, CreditHeight), new Vector2(0f, CreditHeight)],
            Color = accent,
        });
        inner.AddChild(GvcUi.Rect(new Color(accent, 0.8f), new Vector2(4f, CreditHeight + 1f), new Vector2(width - 12f, 2f)));
        var label = GvcUi.MakeLabel(fontSize, Colors.White, font, 4);
        label.Text = text;
        label.Position = new Vector2(20f, 0f);
        label.Size = new Vector2(textWidth + 8f, CreditHeight);
        label.VerticalAlignment = VerticalAlignment.Center;
        inner.AddChild(label);

        // The newest on top: the others move down, the oldest beyond the limit go
        foreach (var older in _creditEntries)
        {
            older.CreateTween().TweenProperty(older, "position:y", older.Position.Y + CreditSpacing, 0.12f)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        }
        _creditEntries.Insert(0, entry);
        while (_creditEntries.Count > MaxCredits)
        {
            var oldest = _creditEntries[^1];
            _creditEntries.RemoveAt(_creditEntries.Count - 1);
            RemoveCredit(oldest, 0.1f);
        }
        _credits.AddChild(entry);

        inner.Position = new Vector2(-40f, 0f);
        inner.Modulate = new Color(1.8f, 1.8f, 1.8f, 0f);
        var tween = entry.CreateTween().SetParallel();
        tween.TweenProperty(inner, "position:x", 0f, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(inner, "modulate", Colors.White, 0.25f);
        tween.Chain().TweenInterval(CreditHold);
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            if (_creditEntries.Remove(entry)) RemoveCredit(entry, 0.35f);
        }));
    }

    private static void RemoveCredit(Control entry, float fade)
    {
        if (!GodotObject.IsInstanceValid(entry)) return;
        var tween = entry.CreateTween().SetParallel();
        tween.TweenProperty(entry, "modulate:a", 0f, fade);
        tween.TweenProperty(entry, "position:x", entry.Position.X + 20f, fade);
        tween.Chain().TweenCallback(Callable.From(entry.QueueFree));
    }
}
