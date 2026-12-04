using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The base game's power-up flames, only their base around the feet, recoloured and kept on the creature (ported from
/// Shion's Super Form aura): Septimal Burst's azure aura. Visual only.
/// </summary>
public sealed class PowerUpAura(NCreature node, Rect2 bounds, Color? flameColor = null, Color? flameCoreColor = null)
{
    private const float FadeTime = 0.3f;
    private const int ViewportSize = 540;

    // Fractions of the body's height above the feet: flames fully visible below the first, gone above the second
    private const float FlameFullHeight = 0.08f;
    private const float FlameCutHeight = 0.38f;

    // The base game's flames are Color(1, 0.28, 0) / Color(1, 0.71, 0)
    private static readonly Color FlameColor = new(1f, 0.68f, 0.05f);
    private static readonly Color FlameCoreColor = new(1f, 0.93f, 0.45f);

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
            Recolor(vfx, flameColor ?? FlameColor, flameCoreColor ?? FlameCoreColor);

            if (!_following)
            {
                _following = true;
                node.GetTree().ProcessFrame += Follow;
            }
            return true;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Power-up aura: {ex}");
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

    /// <summary>Gold flames (or the given colors), on a copy of the material (the base game's is shared with every power-up).</summary>
    private static void Recolor(Node root, Color flame, Color core)
    {
        if (root is MeshInstance3D { MaterialOverride: ShaderMaterial material } mesh)
        {
            var recolored = (ShaderMaterial)material.Duplicate();
            recolored.SetShaderParameter("ColorParameter", flame);
            recolored.SetShaderParameter("ColorParameter2", core);
            mesh.MaterialOverride = recolored;
        }
        foreach (var child in root.GetChildren()) Recolor(child, flame, core);
    }

    /// <summary>Stays on the creature (Frontliner, Full Nelson...).</summary>
    private void Follow()
    {
        if (!IsAlive() || !GodotObject.IsInstanceValid(node))
        {
            StopFollowing();
            return;
        }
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
        _on = false;
    }
}
