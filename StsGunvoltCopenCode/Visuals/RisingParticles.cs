using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Glowing particles drifting up around a creature while it has a power (Septimal Surge's blue ones), like Shion's
/// Lurking Intensity. A Node2D drawn from C# (its draw signal), child of the creature's visuals. Visual only.
/// </summary>
public sealed class RisingParticles
{
    private const float SpawnRate = 14f;

    private sealed class Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Time;
        public float Life;
        public float Size;
        public float Wobble;
        public float WobbleSpeed;
    }

    private static readonly Random Rng = new();

    private readonly Node2D _node;
    private readonly Color _color;
    private readonly Rect2 _area;
    private readonly List<Particle> _particles = [];
    private float _accumulator;

    public bool Active { get; set; }

    /// <param name="parent">The creature's visuals.</param>
    /// <param name="area">The creature's bounds, local to <paramref name="parent"/>.</param>
    public RisingParticles(Node parent, Rect2 area, Color color)
    {
        _color = color;
        _area = area.GrowIndividual(area.Size.X * 0.15f, 0f, area.Size.X * 0.15f, 0f);
        _node = new Node2D
        {
            Name = "GvcRisingParticles",
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        };
        parent.AddChild(_node);
        _node.Draw += Draw;
        var tree = _node.GetTree();
        tree.ProcessFrame += Process;
        _node.TreeExiting += () => tree.ProcessFrame -= Process;
    }

    private void Process()
    {
        if (!GodotObject.IsInstanceValid(_node)) return;
        var delta = (float)_node.GetProcessDeltaTime();
        if (Active)
        {
            _accumulator += SpawnRate * delta;
            while (_accumulator >= 1f)
            {
                _accumulator -= 1f;
                Spawn();
            }
        }
        foreach (var p in _particles)
        {
            p.Time += delta;
            p.Position += p.Velocity * delta;
            p.Position.X += MathF.Sin(p.Time * p.WobbleSpeed + p.Wobble) * 20f * delta;
        }
        _particles.RemoveAll(p => p.Time >= p.Life);
        _node.Visible = _particles.Count > 0;
        if (_node.Visible) _node.QueueRedraw();
    }

    private static float Range(float min, float max) => min + (float)Rng.NextDouble() * (max - min);

    private void Spawn()
    {
        // Mostly around the body's lower half, rising past the head
        _particles.Add(new Particle
        {
            Position = new Vector2(Range(_area.Position.X, _area.End.X), Range(_area.Position.Y + _area.Size.Y * 0.3f, _area.End.Y)),
            Velocity = new Vector2(Range(-10f, 10f), -Range(40f, 110f)),
            Life = Range(0.8f, 1.6f),
            Size = Range(2.5f, 6f),
            Wobble = Range(0f, Mathf.Tau),
            WobbleSpeed = Range(2f, 5f),
        });
    }

    private void Draw()
    {
        foreach (var p in _particles)
        {
            var k = p.Time / p.Life;
            var alpha = MathF.Sin(k * Mathf.Pi);
            var size = p.Size * (1f - k * 0.5f);
            // Soft glow, then a bright core
            _node.DrawCircle(p.Position, size * 2.2f, new Color(_color, alpha * 0.25f));
            _node.DrawCircle(p.Position, size, new Color(_color.Lightened(0.35f), alpha));
        }
    }
}
