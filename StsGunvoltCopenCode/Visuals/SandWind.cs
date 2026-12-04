using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Spiral Dune on an enemy: sand grains and wind streaks whirling around it, and its body shaking a little from left
/// to right, while it has the power. A Node2D drawn from C# (its draw signal), child of the creature's visuals.
/// Visual only: the body is put back where it was.
/// </summary>
public sealed class SandWind
{
    private const float GrainRate = 40f;
    private const float StreakRate = 6f;
    private const float ShakeAmplitude = 4f;
    private const float ShakeSpeed = 38f;

    private static readonly Color[] SandColors = [new("d9b26f"), new("c49352"), new("ecd29b"), new("a8763d")];
    private static readonly Color WindColor = new(1f, 0.96f, 0.85f, 0.55f);

    private sealed class Mote
    {
        public float Angle;
        public float AngularSpeed;
        public float Radius;
        public float Height;
        public float Rise;
        public float Time;
        public float Life;
        public float Size;
        public Color Color;
        public bool Streak;
    }

    private static readonly Random Rng = new();

    private readonly Node2D _node;
    private readonly Node2D? _body;
    private readonly Vector2 _bodyHome;
    private readonly Rect2 _area;
    private readonly List<Mote> _motes = [];
    private float _grains;
    private float _streaks;
    private float _time;
    private bool _active;

    /// <param name="visuals">The creature's visuals.</param>
    /// <param name="area">The creature's bounds, local to <paramref name="visuals"/>.</param>
    /// <param name="body">What shakes (the creature's body).</param>
    public SandWind(Node visuals, Rect2 area, Node2D? body)
    {
        _area = area;
        _body = body;
        _bodyHome = body?.Position ?? Vector2.Zero;
        _node = new Node2D { Name = "GvcSandWind", ZIndex = 3 };
        visuals.AddChild(_node);
        _node.Draw += Draw;
        var tree = _node.GetTree();
        tree.ProcessFrame += Process;
        _node.TreeExiting += () => tree.ProcessFrame -= Process;
    }

    public bool IsValid => GodotObject.IsInstanceValid(_node);

    public void SetActive(bool active)
    {
        if (active == _active) return;
        _active = active;
        if (!active && _body != null && GodotObject.IsInstanceValid(_body)) _body.Position = _bodyHome;
    }

    private static float Range(float min, float max) => min + (float)Rng.NextDouble() * (max - min);

    private void Process()
    {
        if (!IsValid) return;
        var delta = (float)_node.GetProcessDeltaTime();
        _time += delta;
        if (_active)
        {
            _grains += GrainRate * delta;
            _streaks += StreakRate * delta;
            while (_grains >= 1f)
            {
                _grains -= 1f;
                Spawn(streak: false);
            }
            while (_streaks >= 1f)
            {
                _streaks -= 1f;
                Spawn(streak: true);
            }
            // A little shake from left to right
            if (_body != null && GodotObject.IsInstanceValid(_body))
                _body.Position = _bodyHome + new Vector2(MathF.Sin(_time * ShakeSpeed) * ShakeAmplitude, 0f);
        }
        foreach (var mote in _motes)
        {
            mote.Time += delta;
            mote.Angle += mote.AngularSpeed * delta;
            mote.Height -= mote.Rise * delta;
        }
        _motes.RemoveAll(m => m.Time >= m.Life);
        _node.Visible = _motes.Count > 0;
        if (_node.Visible) _node.QueueRedraw();
    }

    private void Spawn(bool streak)
    {
        _motes.Add(new Mote
        {
            Angle = Range(0f, Mathf.Tau),
            AngularSpeed = Range(3f, 6f) * (streak ? 1.3f : 1f),
            Radius = _area.Size.X * Range(0.45f, 0.8f),
            Height = Range(_area.Position.Y + _area.Size.Y * 0.2f, _area.End.Y),
            Rise = Range(10f, 45f),
            Life = streak ? Range(0.35f, 0.6f) : Range(0.7f, 1.4f),
            Size = streak ? Range(30f, 70f) : Range(1.5f, 3.5f),
            Color = SandColors[Rng.Next(SandColors.Length)],
            Streak = streak,
        });
    }

    /// <summary>A point on the whirl: an ellipse around the body, flattened (seen from the side).</summary>
    private Vector2 Whirl(float angle, float radius, float height) =>
        new(_area.GetCenter().X + MathF.Cos(angle) * radius, height + MathF.Sin(angle) * radius * 0.18f);

    private void Draw()
    {
        foreach (var mote in _motes)
        {
            var k = mote.Time / mote.Life;
            var alpha = MathF.Sin(k * Mathf.Pi);
            if (mote.Streak)
            {
                // A short arc along the whirl
                const int steps = 6;
                var span = mote.Size / Math.Max(1f, mote.Radius);
                var points = new Vector2[steps];
                for (var i = 0; i < steps; i++)
                {
                    points[i] = Whirl(mote.Angle - span * i / (steps - 1), mote.Radius, mote.Height);
                }
                _node.DrawPolyline(points, WindColor with { A = WindColor.A * alpha }, 2f, true);
            }
            else
            {
                _node.DrawCircle(Whirl(mote.Angle, mote.Radius, mote.Height), mote.Size, mote.Color with { A = alpha });
            }
        }
    }
}
