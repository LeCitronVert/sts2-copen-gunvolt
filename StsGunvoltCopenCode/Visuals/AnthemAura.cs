using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Anthem's aura, like the Shion mod's Super Form one but in rainbow colours that keep cycling:
/// <list type="bullet">
/// <item>The game's power-up flames, cut down to their base around the feet (<see cref="RainbowFlames"/>).</item>
/// <item>A soft halo behind the body and a light on it (<see cref="RainbowGlow"/>).</item>
/// <item>Rising particles and rare sparks (scenes/anthem_particles.tscn).</item>
/// </list>
/// On while the creature has <see cref="AnthemPower"/> or <see cref="FatefulReincarnationPower"/>. Visual only.
/// </summary>
public sealed class AnthemAuraFx
{
    private const float PollInterval = 0.2f;

    /// <summary>Rainbow cycles per second.</summary>
    public const float HueSpeed = 0.35f;

    private static readonly string ParticlesScene = Path.Join(MainFile.ResPath, "scenes", "anthem_particles.tscn");

    private readonly NCreature _node;
    private readonly Creature _creature;
    private readonly Rect2 _bounds;
    private readonly RainbowFlames _flames;
    private RainbowGlow? _glow;
    private Node2D? _particles;
    private bool? _last;

    /// <summary>The rainbow's current hue, shifted by <paramref name="offset"/> (0-1).</summary>
    public static Color Rainbow(float offset, float saturation = 0.8f, float value = 1f)
    {
        var hue = (float)(Time.GetTicksMsec() / 1000.0 * HueSpeed + offset) % 1f;
        return Color.FromHsv(hue, saturation, value);
    }

    private AnthemAuraFx(NCreature node)
    {
        _node = node;
        _creature = node.Entity;
        _bounds = new Rect2(node.Visuals.Bounds.Position, node.Visuals.Bounds.Size);
        _flames = new RainbowFlames(node, _bounds);
    }

    public static void Attach(NCreature node)
    {
        var fx = new AnthemAuraFx(node);
        var timer = new Godot.Timer { WaitTime = PollInterval, Autostart = true };
        timer.Timeout += fx.Poll;
        node.AddChild(timer);
        node.TreeExiting += () => fx._flames.SetActive(false, instant: true);
        fx.Poll();
    }

    private void Poll()
    {
        if (!GodotObject.IsInstanceValid(_node)) return;
        var active = _creature.IsAlive
                     && (_creature.HasPower<AnthemPower>() || _creature.HasPower<FatefulReincarnationPower>())
                     && !DuoKoFx.IsPlaying(_creature);

        // Every poll: the game refuses to spawn the flames while the creature isn't interactable, so it retries
        _flames.SetActive(active);

        if (_last == active) return;
        _last = active;
        SetGlow(active);
        SetParticles(active);
    }

    private void SetGlow(bool on)
    {
        if (_glow == null)
        {
            if (!on || !GodotObject.IsInstanceValid(_node.Visuals)) return;
            _glow = RainbowGlow.Create(_node.Visuals, _bounds, _node.GetCanvasLayerNode()?.Layer ?? 0);
        }
        _glow.SetActive(on);
    }

    private void SetParticles(bool on)
    {
        if (_particles == null)
        {
            if (!on || !GodotObject.IsInstanceValid(_node.Visuals) || !ResourceLoader.Exists(ParticlesScene)) return;
            _particles = GD.Load<PackedScene>(ParticlesScene).Instantiate<Node2D>();
            _node.Visuals.AddChild(_particles);
            _particles.Call("set_area", _bounds);
        }
        if (GodotObject.IsInstanceValid(_particles)) _particles.Call("set_active", on);
    }
}

/// <summary>
/// The game's power-up VFX (NPowerUpVfx), spawned once and kept alive: the sparkles in front (its thin front beams hidden),
/// and the flame columns behind the body cut down to their base around the feet, recoloured every frame through the
/// rainbow. Its own script fades and frees it after 1 s, so its processing is turned off; we fade it in / out ourselves
/// and keep it on the creature if they move.
/// Fragile on purpose: it depends on how that base game scene is built (vfx_power_up.tscn).
/// </summary>
public sealed class RainbowFlames(NCreature node, Rect2 bounds)
{
    private const float FadeTime = 0.3f;
    private const int ViewportSize = 540;

    // Fractions of the body's height above the feet: flames fully visible below the first, gone above the second
    private const float FlameFullHeight = 0.08f;
    private const float FlameCutHeight = 0.38f;

    private static readonly AccessTools.FieldRef<NPowerUpVfx, Sprite2D> BackVfxRef =
        AccessTools.FieldRefAccess<NPowerUpVfx, Sprite2D>("_backVfx");

    private static Shader? _baseShader;

    /// <summary>Additive like the game's, with the sprite faded out above <c>cut</c> (UV y).</summary>
    private static Shader BaseShader => _baseShader ??= new Shader
    {
        Code = """
            shader_type canvas_item;
            render_mode blend_add;
            uniform float cut = 0.0;
            uniform float full = 1.0;
            void fragment() {
                COLOR.a *= smoothstep(cut, full, UV.y);
            }
            """,
    };

    private NPowerUpVfx? _vfx;
    private Sprite2D? _back;
    private Vector2 _backOffset;
    private Tween? _tween;
    private bool _following;
    private bool _on;
    private readonly List<ShaderMaterial> _materials = [];

    public void SetActive(bool on, bool instant = false)
    {
        if (on && !IsAlive()) _on = false;
        if (on == _on) return;
        if (on && !Spawn()) return;
        _on = on;

        if (on) Fade(1f, null);
        else if (instant) Free();
        else Fade(0f, Free);
    }

    private bool IsAlive() => _vfx != null && GodotObject.IsInstanceValid(_vfx) && _back != null && GodotObject.IsInstanceValid(_back);

    private bool Spawn()
    {
        if (IsAlive()) return true;
        Free();
        if (!GodotObject.IsInstanceValid(node)) return false;
        try
        {
            if (NPowerUpVfx.CreateNormal(node.Entity) is not { } vfx) return false;
            // _Ready already ran (it's added right away) and moved its back sprite to the back VFX layer
            if (BackVfxRef(vfx) is not { } back || !GodotObject.IsInstanceValid(back))
            {
                vfx.QueueFree();
                return false;
            }
            vfx.SetProcess(false);
            // No thin vertical light beams in front of the body
            if (vfx.GetNodeOrNull<CanvasItem>("FrontVfx/beams_front") is { } beams) beams.Visible = false;
            _vfx = vfx;
            _back = back;
            _backOffset = back.GlobalPosition - vfx.GlobalPosition;
            CutToBase(back);
            SetAlpha(0f);
            CopyMaterials(vfx);
            Recolor();

            if (!_following)
            {
                _following = true;
                node.GetTree().ProcessFrame += Follow;
            }
            return true;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Anthem aura: {ex}");
            Free();
            return false;
        }
    }

    /// <summary>Only the base of the flame columns, around the feet. Relative to the sprite, so it holds when moving.</summary>
    private void CutToBase(Sprite2D back)
    {
        var visuals = node.Visuals.GetGlobalTransform();
        var feetY = (visuals * bounds.End).Y;
        var bodyHeight = bounds.Size.Y * visuals.Scale.Y;
        var height = ViewportSize * back.GlobalScale.Y;
        var top = back.GlobalPosition.Y - height / 2f;
        float ToUv(float y) => (y - top) / height;

        var material = new ShaderMaterial { Shader = BaseShader };
        material.SetShaderParameter("cut", ToUv(feetY - bodyHeight * FlameCutHeight));
        material.SetShaderParameter("full", ToUv(feetY - bodyHeight * FlameFullHeight));
        back.Material = material;
    }

    /// <summary>Our own copies of the flames' material (the base game's is shared with every power-up).</summary>
    private void CopyMaterials(Node root)
    {
        if (root is MeshInstance3D { MaterialOverride: ShaderMaterial material } mesh)
        {
            var copy = (ShaderMaterial)material.Duplicate();
            mesh.MaterialOverride = copy;
            _materials.Add(copy);
        }
        foreach (var child in root.GetChildren()) CopyMaterials(child);
    }

    private void Recolor()
    {
        var flame = AnthemAuraFx.Rainbow(0f, 0.85f);
        var core = AnthemAuraFx.Rainbow(0.08f, 0.45f);
        foreach (var material in _materials)
        {
            material.SetShaderParameter("ColorParameter", flame);
            material.SetShaderParameter("ColorParameter2", core);
        }
    }

    /// <summary>Every frame: rainbow colours, and stays on the creature (Frontliner, Full Nelson...).</summary>
    private void Follow()
    {
        if (!IsAlive() || !GodotObject.IsInstanceValid(node))
        {
            StopFollowing();
            return;
        }
        Recolor();
        var position = node.VfxSpawnPosition;
        if (_vfx!.GlobalPosition == position) return;
        _vfx.GlobalPosition = position;
        _back!.GlobalPosition = position + _backOffset;
    }

    private void StopFollowing()
    {
        if (!_following) return;
        _following = false;
        if (GodotObject.IsInstanceValid(node) && node.IsInsideTree()) node.GetTree().ProcessFrame -= Follow;
    }

    private void Fade(float alpha, Action? then)
    {
        _tween?.Kill();
        if (!IsAlive()) return;
        _tween = _vfx!.CreateTween();
        _tween.TweenMethod(Callable.From<float>(SetAlpha), _vfx.Modulate.A, alpha, FadeTime);
        if (then != null) _tween.TweenCallback(Callable.From(then));
    }

    private void SetAlpha(float alpha)
    {
        if (!IsAlive()) return;
        _vfx!.Modulate = new Color(1f, 1f, 1f, alpha);
        _back!.Modulate = new Color(1f, 1f, 1f, alpha);
    }

    private void Free()
    {
        _tween?.Kill();
        _tween = null;
        StopFollowing();
        if (_vfx != null && GodotObject.IsInstanceValid(_vfx)) _vfx.QueueFree();
        if (_back != null && GodotObject.IsInstanceValid(_back)) _back.QueueFree();
        _vfx = null;
        _back = null;
        _materials.Clear();
        _on = false;
    }
}

/// <summary>
/// A soft additive halo behind the body plus a PointLight2D on the character, both cycling through the rainbow.
/// Child of the creature's visuals, so it follows them.
/// </summary>
public sealed class RainbowGlow
{
    private const float FadeTime = 0.3f;
    private const int TextureSize = 256;
    private const float LightEnergy = 0.55f;

    private readonly Node2D _root;
    private readonly Sprite2D _halo;
    private readonly PointLight2D _light;
    private Tween? _tween;
    private bool _on;

    private RainbowGlow(Node2D root, Sprite2D halo, PointLight2D light)
    {
        _root = root;
        _halo = halo;
        _light = light;
        root.GetTree().ProcessFrame += Recolor;
        root.TreeExiting += () => root.GetTree().ProcessFrame -= Recolor;
    }

    public static RainbowGlow Create(Node visuals, Rect2 bounds, int canvasLayer)
    {
        var center = bounds.GetCenter() + new Vector2(0f, bounds.Size.Y * 0.05f);
        var root = new Node2D { Name = "AnthemGlow", Visible = false, Modulate = new Color(1f, 1f, 1f, 0f) };

        var halo = new Sprite2D
        {
            Texture = Radial([0.55f, 0.3f, 0.1f, 0f]),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Position = center,
            Scale = new Vector2(bounds.Size.X * 1.7f, bounds.Size.Y * 1.35f) / TextureSize,
        };
        root.AddChild(halo);

        var light = new PointLight2D
        {
            Texture = Radial([1f, 0.6f, 0.2f, 0f]),
            Energy = 0f,
            BlendMode = Light2D.BlendModeEnum.Add,
            Position = center,
            TextureScale = Math.Max(bounds.Size.X, bounds.Size.Y) * 2f / TextureSize,
            RangeLayerMin = canvasLayer,
            RangeLayerMax = canvasLayer,
        };
        root.AddChild(light);

        visuals.AddChild(root);
        // Behind the body
        visuals.MoveChild(root, 0);
        return new RainbowGlow(root, halo, light);
    }

    /// <summary>White radial falloff (tinted by modulate / light colour): alphas at 0, 35%, 70% and 100% of the radius.</summary>
    private static GradientTexture2D Radial(float[] alphas) => new()
    {
        Width = TextureSize,
        Height = TextureSize,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(0.5f, 0f),
        Gradient = new Gradient
        {
            Offsets = [0f, 0.35f, 0.7f, 1f],
            Colors = alphas.Select(a => new Color(Colors.White, a)).ToArray(),
        },
    };

    private void Recolor()
    {
        if (!_on || !GodotObject.IsInstanceValid(_root)) return;
        _halo.Modulate = AnthemAuraFx.Rainbow(0f, 0.75f);
        _light.Color = AnthemAuraFx.Rainbow(0.5f, 0.55f);
    }

    public void SetActive(bool on)
    {
        if (!GodotObject.IsInstanceValid(_root)) return;
        _tween?.Kill();
        if (on)
        {
            _on = true;
            _root.Visible = true;
        }
        _tween = _root.CreateTween().SetParallel();
        _tween.TweenProperty(_root, "modulate:a", on ? 1f : 0f, FadeTime);
        _tween.TweenProperty(_light, "energy", on ? LightEnergy : 0f, FadeTime);
        if (!on)
        {
            _tween.Chain().TweenCallback(Callable.From(() =>
            {
                _on = false;
                _root.Visible = false;
            }));
        }
    }
}
