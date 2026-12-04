using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// A honeycomb barrier, like Shion's Defensive: either a panel in front of a creature wrapped around a vertical
/// cylinder (<see cref="HexBarrierShape.Front"/>), or a whole bubble around it with the cells squashed towards its rim
/// (<see cref="HexBarrierShape.Round"/>). Cells pop in from the centre outwards, shimmer while active and scatter
/// outwards when it goes away. A Node2D drawn from C# (its draw signal). Visual only.
/// </summary>
public sealed class HexBarrier
{
    private const float AppearTime = 0.35f;
    private const float DisappearTime = 0.35f;

    private sealed class Cell
    {
        public float U;
        public float V;
        public float Distance;
        public float Phase;
        public Vector2 Scatter;
    }

    private static readonly Random Rng = new();

    private readonly Node2D _node;
    private readonly HexBarrierShape _shape;
    private readonly Color _color;
    private readonly float _thickness;
    private readonly float _cellRadius;
    private readonly Vector2 _center;
    private readonly float _halfWidth;
    private readonly float _halfHeight;
    private readonly List<Cell> _cells = [];

    private bool _active;
    private float _visibility;
    private float _time;

    /// <param name="parent">What it follows (a creature's visuals, Lola's holder).</param>
    /// <param name="area">The area to cover, local to <paramref name="parent"/>.</param>
    public HexBarrier(Node parent, Rect2 area, HexBarrierShape shape, Color color, float thickness = 2.5f)
    {
        _shape = shape;
        _color = color;
        _thickness = thickness;
        if (shape == HexBarrierShape.Round)
        {
            var radius = Math.Max(area.Size.X, area.Size.Y) * 0.62f;
            _center = area.GetCenter();
            _halfWidth = radius;
            _halfHeight = radius;
            _cellRadius = Math.Max(14f, radius / 7f);
        }
        else
        {
            _halfHeight = area.Size.Y * 0.55f;
            _halfWidth = _halfHeight * 0.4f;
            _center = new Vector2(area.End.X - area.Size.X * 0.1f, area.GetCenter().Y);
            _cellRadius = Math.Max(10f, _halfHeight / 8f);
        }
        BuildCells();

        _node = new Node2D
        {
            Name = "GvcHexBarrier",
            Visible = false,
            ZIndex = 2,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        };
        parent.AddChild(_node);
        _node.Draw += Draw;
        var tree = _node.GetTree();
        tree.ProcessFrame += Process;
        _node.TreeExiting += () => tree.ProcessFrame -= Process;
    }

    public bool IsValid => GodotObject.IsInstanceValid(_node);

    public void SetActive(bool active)
    {
        if (active == _active || !IsValid) return;
        _active = active;
        if (active) _node.Visible = true;
    }

    /// <summary>Scatters away, then frees itself.</summary>
    public void Dismiss()
    {
        SetActive(false);
        _freeWhenGone = true;
    }

    private bool _freeWhenGone;

    private void BuildCells()
    {
        var rowHeight = _cellRadius * 1.5f;
        var columnWidth = _cellRadius * MathF.Sqrt(3f);
        // Panel coordinates, both in [-_halfHeight, _halfHeight]
        var rows = (int)MathF.Ceiling(_halfHeight / rowHeight);
        var columns = (int)MathF.Ceiling(_halfHeight / columnWidth) + 1;
        for (var r = -rows; r <= rows; r++)
        {
            for (var c = -columns; c <= columns; c++)
            {
                var u = c * columnWidth + (Math.Abs(r) % 2 == 1 ? columnWidth * 0.5f : 0f);
                var v = r * rowHeight;
                var ex = u / (_halfHeight * (_shape == HexBarrierShape.Round ? 1f : 0.85f));
                var ey = v / _halfHeight;
                var distance = MathF.Sqrt(ex * ex + ey * ey);
                if (distance > 1f) continue;
                _cells.Add(new Cell
                {
                    U = u,
                    V = v,
                    Distance = distance,
                    Phase = (float)Rng.NextDouble() * Mathf.Tau,
                    Scatter = Vector2.FromAngle(MathF.Atan2(v, u) + ((float)Rng.NextDouble() - 0.5f) * 0.8f)
                              * (40f + (float)Rng.NextDouble() * 70f),
                });
            }
        }
    }

    /// <summary>Panel point -> local position: wrapped around a cylinder (front) or a sphere (round).</summary>
    private Vector2 Project(float u, float v)
    {
        if (_shape == HexBarrierShape.Round)
        {
            var p = new Vector2(u, v);
            var r = p.Length() / _halfHeight;
            if (r < 0.0001f) return _center;
            // Fisheye: cells squash towards the rim, like on a ball
            var projected = MathF.Sin(Math.Min(r, 1f) * Mathf.Pi * 0.5f);
            return _center + p / r * projected * _halfHeight;
        }
        var angle = Math.Clamp(u / (_halfHeight * 0.85f), -1f, 1f) * Mathf.Pi * 0.45f;
        return _center + new Vector2(MathF.Sin(angle) * _halfWidth, v);
    }

    private void Process()
    {
        if (!IsValid || !_node.Visible) return;
        var delta = (float)_node.GetProcessDeltaTime();
        _time += delta;
        if (_active)
        {
            _visibility = Math.Min(_visibility + delta / AppearTime, 1f);
        }
        else
        {
            _visibility = Math.Max(_visibility - delta / DisappearTime, 0f);
            if (_visibility <= 0f)
            {
                _node.Visible = false;
                if (_freeWhenGone) _node.QueueFree();
                return;
            }
        }
        _node.QueueRedraw();
    }

    private void Draw()
    {
        foreach (var cell in _cells)
        {
            var reveal = _active ? Math.Clamp((_visibility * 1.6f - cell.Distance) / 0.6f, 0f, 1f) : _visibility;
            if (reveal <= 0f) continue;
            var offset = _active ? Vector2.Zero : cell.Scatter * (1f - _visibility);
            var shimmer = 0.65f + 0.35f * MathF.Sin(_time * 3f + cell.Phase);
            var rim = 0.5f + 0.5f * cell.Distance; // Brighter towards the edges, like a bubble
            DrawCell(cell.U, cell.V, reveal, shimmer * rim, offset);
        }
    }

    private void DrawCell(float u, float v, float reveal, float brightness, Vector2 offset)
    {
        var points = new Vector2[7];
        var r = _cellRadius * 0.92f * reveal;
        for (var i = 0; i < 6; i++)
        {
            var a = Mathf.Pi / 6f + i * Mathf.Pi / 3f;
            points[i] = Project(u + MathF.Cos(a) * r, v + MathF.Sin(a) * r) + offset;
        }
        points[6] = points[0];
        _node.DrawColoredPolygon(points[..6], new Color(_color, 0.12f * brightness * reveal));
        _node.DrawPolyline(points, new Color(_color, 0.85f * brightness * reveal), _thickness, true);
    }
}
