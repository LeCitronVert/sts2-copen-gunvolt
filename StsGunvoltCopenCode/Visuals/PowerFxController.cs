using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Keeps a creature's power effects in sync with its powers (attached to every creature node by
/// <see cref="DuoVisualsPatch"/>):
/// <list type="bullet">
/// <item>Septimal Surge: blue particles rising around Gunvolt (<see cref="RisingParticles"/>).</item>
/// <item>Septimal Burst: an azure aura around Gunvolt, like Shion's Super Form one (<see cref="PowerUpAura"/>,
/// <see cref="AuraGlow"/>).</item>
/// <item>Infinite Surge: a round honeycomb barrier around the duo (<see cref="HexBarrier"/>).</item>
/// <item>Optic Barrier: Lola stays right in front of Copen, a honeycomb barrier on her (<see cref="LolaFx"/>).</item>
/// <item>Spiral Dune (enemies): sand and wind whirling around them while they shake (<see cref="SandWind"/>).</item>
/// <item>Lola's songs on other characters (Darkness Trigger, Indigo Duet, Cychronicle): a Lola is summoned by them
/// while the song lasts, in the right form (the duo has its own HUD Lola).</item>
/// </list>
/// On the duo, Gunvolt's effects only show while he's Tagged-In. Visual only.
/// </summary>
public sealed class PowerFxController
{
    private static readonly Color SurgeBlue = new(0.3f, 0.6f, 1f);
    private static readonly Color AzureFlame = new(0.1f, 0.6f, 1f);
    private static readonly Color AzureCore = new(0.65f, 0.95f, 1f);
    private static readonly Color AzureHalo = new(0.25f, 0.7f, 1f);
    private static readonly Color AzureLight = new(0.45f, 0.8f, 1f);
    private static readonly Color InfiniteSurgeColor = new(0.45f, 0.85f, 1f);
    private static readonly Color OpticBarrierColor = new(0.88f, 0.85f, 1f);

    private readonly NCreature _node;
    private readonly Creature _creature;
    private readonly Rect2 _bounds;

    private RisingParticles? _surgeParticles;
    private PowerUpAura? _burstAura;
    private AuraGlow? _burstGlow;
    private bool _burstShown;
    private HexBarrier? _infiniteBarrier;
    private SandWind? _sand;

    private LolaActor? _guard;
    private HexBarrier? _guardShell;

    private AnimatedSprite2D? _songLola;
    private LolaForm? _songForm;

    private PowerFxController(NCreature node)
    {
        _node = node;
        _creature = node.Entity;
        _bounds = node.Visuals.Bounds.GetRect();
    }

    public static void Attach(NCreature node)
    {
        var controller = new PowerFxController(node);
        void OnCombatStateChanged(CombatState _) => controller.Refresh();
        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        node.TreeExiting += () =>
        {
            CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
            controller.Clear();
        };
        controller.Refresh();
    }

    private bool IsDuo => _creature.Player is { } player && DuoSave.IsDuo(player);

    /// <summary>Gunvolt is the one on screen (or it isn't the duo).</summary>
    private bool GunvoltShown => _creature.Player is not { } player || !DuoSave.IsDuo(player)
                                 || DuoSave.Active(player) == DuoMember.Gunvolt;

    private void Refresh()
    {
        try
        {
            if (!GodotObject.IsInstanceValid(_node) || !GodotObject.IsInstanceValid(_node.Visuals)) return;
            var alive = _creature.IsAlive;
            var visuals = _node.Visuals;

            // Septimal Surge
            var surge = alive && GunvoltShown && _creature.HasPower<SeptimalSurgePower>();
            if (surge && _surgeParticles == null) _surgeParticles = new RisingParticles(visuals, _bounds, SurgeBlue);
            if (_surgeParticles != null) _surgeParticles.Active = surge;

            // Septimal Burst
            var burst = alive && GunvoltShown && _creature.HasPower<SeptimalBurstPower>();
            if (burst != _burstShown)
            {
                _burstShown = burst;
                _burstAura ??= new PowerUpAura(_node, _bounds, AzureFlame, AzureCore);
                _burstGlow ??= AuraGlow.Create(visuals, _bounds, visuals.GetCanvasLayerNode()?.Layer ?? 0, AzureHalo, AzureLight);
                _burstAura.SetActive(burst);
                _burstGlow.SetActive(burst);
            }

            // Infinite Surge
            var infinite = alive && _creature.HasPower<InfiniteSurgePower>();
            if (infinite && (_infiniteBarrier == null || !_infiniteBarrier.IsValid))
                _infiniteBarrier = new HexBarrier(visuals, _bounds, HexBarrierShape.Round, InfiniteSurgeColor, 2f);
            _infiniteBarrier?.SetActive(infinite);

            // Spiral Dune
            var dune = alive && _creature.HasPower<SpiralDunePower>();
            if (dune && (_sand == null || !_sand.IsValid))
                _sand = new SandWind(visuals, _bounds, visuals.GetCurrentBody() as Node2D);
            _sand?.SetActive(dune);

            SetGuard(alive && _creature.HasPower<OpticBarrierPower>());
            SetSongLola(alive && !IsDuo && _creature.IsPlayer ? SongForm() : null);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Power visuals failed: {e}");
        }
    }

    // ── Optic Barrier ────────────────────────────────────────────────────────

    /// <summary>Lola in front of Copen with her barrier on, or back to her place.</summary>
    private void SetGuard(bool on)
    {
        if (on == (_guard != null)) return;
        if (on)
        {
            if (LolaFx.Acquire(_creature, LolaForm.Normal) is not { } lola) return;
            _guard = lola;
            var own = _node.Visuals.Bounds.GetGlobalRect().Abs();
            var spot = new Vector2(own.End.X + 50f + lola.HalfWidth, own.Position.Y + own.Size.Y * 0.4f);
            lola.RestPosition = spot;
            lola.Glide(spot, 0.3f);
            var size = new Vector2(lola.HalfWidth * 2f, Math.Max(lola.HalfHeight * 2f, own.Size.Y * 0.7f));
            _guardShell = new HexBarrier(lola.Holder, new Rect2(-size / 2f, size), HexBarrierShape.Front, OpticBarrierColor);
            _guardShell.SetActive(true);
            return;
        }
        _guardShell?.Dismiss();
        _guardShell = null;
        LolaFx.Release(_creature, _guard);
        _guard = null;
    }

    // ── Lola's songs on other characters ─────────────────────────────────────

    private LolaForm? SongForm() =>
        _creature.HasPower<DarknessTriggerPower>() ? LolaForm.Darkness
        : _creature.HasPower<IndigoDuetPower>() || _creature.HasPower<CychroniclePower>() ? LolaForm.Idol
        : null;

    /// <summary>A Lola floating by the character while she sings for them, appearing and leaving like the Valkyrs.</summary>
    private void SetSongLola(LolaForm? form)
    {
        if (form == _songForm && (form == null || (_songLola != null && GodotObject.IsInstanceValid(_songLola)))) return;
        if (_songLola != null && GodotObject.IsInstanceValid(_songLola)) Teleport(_songLola, appearing: false);
        _songLola = null;
        _songForm = form;
        if (form is not { } f) return;

        var (file, width, height, frames, scale) = f == LolaForm.Darkness
            ? ("lola_darkness_idle.png", 65, 76, 6, 2.2f)
            : ("lola_idol_idle.png", 34, 62, 5, 2.5f);
        var bounds = _bounds;
        _songLola = new AnimatedSprite2D
        {
            Name = LolaFx.ResidentNames[f],
            SpriteFrames = DuoVisuals.MakeStripFrames(GvcUi.Image("sprites", file), width, height, frames, 8f),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest, // Both forms already face the enemies
            Scale = Vector2.One * scale,
            Position = new Vector2(bounds.Position.X - 50f, bounds.Position.Y + 60f),
            ZIndex = 5,
        };
        _node.Visuals.AddChild(_songLola);
        _songLola.Play("idle");
        // The Lola already out for them (Optic Barrier) sings: no second one
        if (LolaFx.SyncResident(_creature, _node.Visuals)) Bob(_songLola);
        else Teleport(_songLola, appearing: true);
    }

    private static void Bob(AnimatedSprite2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite)) return;
        var bob = sprite.CreateTween().SetLoops();
        bob.TweenProperty(sprite, "position:y", sprite.Position.Y - 8f, 0.7f).SetTrans(Tween.TransitionType.Sine);
        bob.TweenProperty(sprite, "position:y", sprite.Position.Y, 0.7f).SetTrans(Tween.TransitionType.Sine);
    }

    private static void Teleport(AnimatedSprite2D sprite, bool appearing)
    {
        var full = sprite.Scale.X > 0.5f ? sprite.Scale : Vector2.One * 2.5f;
        var line = new Vector2(full.X * 0.06f, full.Y * 2.4f);
        var tween = sprite.CreateTween().SetParallel();
        if (appearing)
        {
            sprite.Scale = line;
            sprite.Modulate = new Color(4f, 4f, 4f);
            tween.TweenProperty(sprite, "scale", full, 0.14).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(sprite, "modulate", Colors.White, 0.25);
            tween.Chain().TweenCallback(Callable.From(() => Bob(sprite)));
        }
        else
        {
            tween.TweenProperty(sprite, "scale", line, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(sprite, "modulate", new Color(4f, 4f, 4f, 0f), 0.12);
            tween.Chain().TweenCallback(Callable.From(sprite.QueueFree));
        }
    }

    private void Clear()
    {
        if (_guard != null) LolaFx.Release(_creature, _guard);
        _guard = null;
        _burstAura?.SetActive(false, instant: true);
    }
}
