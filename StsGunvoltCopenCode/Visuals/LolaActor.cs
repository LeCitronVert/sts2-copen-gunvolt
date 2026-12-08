using Godot;
using MegaCrit.Sts2.Core.Commands;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Lola acting in a card's animation (<see cref="LolaFx"/>): a sprite on the combat VFX layer that moves around, turns,
/// changes form and teleports. Visual only.
/// </summary>
public sealed class LolaActor
{
    /// <summary>Art, cell size, frame count, fps, whether the art faces left (flipped to face the enemies), scale.</summary>
    private sealed record Look(string File, int Width, int Height, int Frames, float Fps, bool FacesLeft, float Scale);

    private static readonly Dictionary<LolaForm, Look> Looks = new()
    {
        [LolaForm.Normal] = new("lola_idle.png", 19, 19, 1, 1f, true, 3f),
        [LolaForm.Idol] = new("lola_idol_idle.png", 34, 62, 5, 8f, false, 2.5f),
        [LolaForm.Darkness] = new("lola_darkness_idle.png", 65, 76, 6, 8f, false, 2.2f),
        [LolaForm.Bot] = new("ip_lola_bot_idle.png", 251, 212, 1, 1f, true, 1.05f),
    };

    private static readonly Color DarknessFlash = new(0.75f, 0.35f, 1f);

    /// <summary>What moves (the sprite bobs inside it).</summary>
    public Node2D Holder { get; }

    private readonly AnimatedSprite2D _sprite;

    /// <summary>The creature visuals' scale (she's drawn at the same size as the HUD's Lola).</summary>
    private readonly float _size;

    private Tween? _move;
    private Tween? _bob;
    private bool _facingRight = true;

    public LolaForm Form { get; private set; }

    /// <summary>Where she waits between moves: her place, or where Optic Barrier put her.</summary>
    public Vector2 RestPosition { get; set; }

    /// <summary>Her place by the character: where she came from, and goes back to at the end.</summary>
    public Vector2 HomePosition { get; set; }

    // Bookkeeping for LolaFx
    internal int Uses;
    internal CanvasItem? Resident;
    internal LolaForm ResidentForm;
    /// <summary>The form of her first use (Optic Barrier's), back after nested uses.</summary>
    internal LolaForm BaseForm;
    internal bool Leaving;

    public LolaActor(Node container, LolaForm form, Vector2 home, float size)
    {
        _size = size;
        HomePosition = home;
        RestPosition = home;
        Holder = new Node2D { Name = "GvcLolaActor", ZIndex = 11 };
        _sprite = new AnimatedSprite2D { Name = "Sprite", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        Holder.AddChild(_sprite);
        container.AddChild(Holder);
        Holder.GlobalPosition = home;
        ApplyForm(form);
        Bob();
    }

    public bool IsValid => GodotObject.IsInstanceValid(Holder) && Holder.IsInsideTree();

    public Vector2 Position => IsValid ? Holder.GlobalPosition : HomePosition;

    /// <summary>The sprite (afterimages, recoil).</summary>
    public AnimatedSprite2D Sprite => _sprite;

    /// <summary>Half her drawn height (to put her feet on a ground line).</summary>
    public float HalfHeight => Looks[Form].Height * Looks[Form].Scale * _size / 2f;

    public float HalfWidth => Looks[Form].Width * Looks[Form].Scale * _size / 2f;

    private Vector2 FullScale => Vector2.One * Looks[Form].Scale * _size;

    private void ApplyForm(LolaForm form)
    {
        Form = form;
        var look = Looks[form];
        _sprite.SpriteFrames = DuoVisuals.MakeStripFrames(GvcUi.Image("sprites", look.File), look.Width, look.Height,
            look.Frames, look.Fps);
        _sprite.Scale = FullScale;
        _sprite.Play("idle");
        Face(_facingRight);
    }

    /// <summary>Changes form, with a flash (purple for Darkness Trigger) when <paramref name="flash"/>.</summary>
    public void SetForm(LolaForm form, bool flash)
    {
        if (!IsValid || form == Form) return;
        ApplyForm(form);
        if (!flash) return;
        var color = form == LolaForm.Darkness ? DarknessFlash : Colors.White;
        _sprite.Modulate = new Color(color.R * 4f, color.G * 4f, color.B * 4f);
        _sprite.Scale = FullScale * 1.3f;
        var tween = _sprite.CreateTween().SetParallel();
        tween.TweenProperty(_sprite, "modulate", Colors.White, 0.35f);
        tween.TweenProperty(_sprite, "scale", FullScale, 0.25f).SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
        if (form == LolaForm.Darkness) SkillFx.Glow(Holder.GlobalPosition, DarknessFlash, HalfHeight * 4f, 0.5f);
    }

    /// <summary>Turns towards the enemies (right) or away from them.</summary>
    public void Face(bool right)
    {
        _facingRight = right;
        if (GodotObject.IsInstanceValid(_sprite)) _sprite.FlipH = Looks[Form].FacesLeft == right;
    }

    /// <summary>A gentle float up and down (stopped while she moves).</summary>
    private void Bob()
    {
        _bob?.Kill();
        if (!GodotObject.IsInstanceValid(_sprite)) return;
        _sprite.Position = Vector2.Zero;
        _bob = _sprite.CreateTween().SetLoops();
        _bob.TweenProperty(_sprite, "position:y", -8f, 0.7f).SetTrans(Tween.TransitionType.Sine);
        _bob.TweenProperty(_sprite, "position:y", 0f, 0.7f).SetTrans(Tween.TransitionType.Sine);
    }

    /// <summary>Moves her (real time), and waits for it.</summary>
    public async Task MoveTo(Vector2 to, float seconds,
        Tween.TransitionType trans = Tween.TransitionType.Quad, Tween.EaseType ease = Tween.EaseType.InOut)
    {
        Glide(to, seconds, trans, ease);
        await Cmd.Wait(seconds);
    }

    /// <summary>Moves her without waiting.</summary>
    public void Glide(Vector2 to, float seconds,
        Tween.TransitionType trans = Tween.TransitionType.Quad, Tween.EaseType ease = Tween.EaseType.InOut,
        Action? then = null)
    {
        if (!IsValid) return;
        _move?.Kill();
        _move = Holder.CreateTween();
        _move.TweenProperty(Holder, "global_position", to, seconds).SetTrans(trans).SetEase(ease);
        if (then != null) _move.TweenCallback(Callable.From(then));
    }

    public void StopMoving() => _move?.Kill();

    /// <summary>A short push back (a shot's recoil): towards the left while facing the enemies.</summary>
    public void Recoil(float distance = 12f, float seconds = 0.07f)
    {
        if (!GodotObject.IsInstanceValid(_sprite)) return;
        var back = _facingRight ? -distance : distance;
        var tween = _sprite.CreateTween();
        tween.TweenProperty(_sprite, "position:x", back, seconds * 0.3f).SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(_sprite, "position:x", 0f, seconds * 0.7f).SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.In);
    }

    /// <summary>Instant transmission, like the Valkyrs: a beam, the sprite snapping in (or out) of a thin line.</summary>
    public void Teleport(bool appearing, Action? then = null)
    {
        if (!IsValid) return;
        var full = FullScale;
        var line = new Vector2(full.X * 0.06f, full.Y * 2.4f);
        var beamHeight = Math.Max(300f, HalfHeight * 6f);
        var beam = new ColorRect
        {
            Color = new Color(0.45f, 0.75f, 1f, 0.9f),
            Size = new Vector2(10f, beamHeight),
            Position = new Vector2(-5f, -beamHeight * 0.5f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Holder.AddChild(beam);
        var beamTween = beam.CreateTween().SetParallel();
        beamTween.TweenProperty(beam, "size:x", 0f, 0.22);
        beamTween.TweenProperty(beam, "position:x", 0f, 0.22);
        beamTween.TweenProperty(beam, "modulate:a", 0f, 0.22);
        beamTween.Chain().TweenCallback(Callable.From(beam.QueueFree));

        var tween = _sprite.CreateTween().SetParallel();
        if (appearing)
        {
            _sprite.Scale = line;
            _sprite.Modulate = new Color(4f, 4f, 4f);
            tween.TweenProperty(_sprite, "scale", full, 0.14).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(_sprite, "modulate", Colors.White, 0.25);
        }
        else
        {
            tween.TweenProperty(_sprite, "scale", line, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(_sprite, "modulate", new Color(4f, 4f, 4f, 0f), 0.12);
            tween.Chain().TweenInterval(0.15);
        }
        if (then != null) tween.Chain().TweenCallback(Callable.From(then));
    }

    public void Free()
    {
        _move?.Kill();
        _bob?.Kill();
        if (GodotObject.IsInstanceValid(Holder)) Holder.QueueFree();
    }
}
