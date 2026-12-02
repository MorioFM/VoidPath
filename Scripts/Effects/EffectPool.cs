using Godot;
using VoidPath.Core;

namespace VoidPath.Effects;

/// <summary>
/// Пул частиц и ударных колец без узлов и аллокаций: рисует всё за 1 draw call в _Draw().
/// </summary>
public partial class EffectPool : Node2D, IOriginShiftable
{
    private struct Spark
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Color;
    }

    private struct ShockRing
    {
        public Vector2 Position;
        public float Life;
        public float MaxLife;
        public float MaxRadius;
        public Color Color;
    }

    private const int MaxSparks = 256;
    private const int MaxRings = 32;

    private readonly Spark[] _sparks = new Spark[MaxSparks];
    private readonly ShockRing[] _rings = new ShockRing[MaxRings];
    private readonly RandomNumberGenerator _rng = new();

    private int _activeSparks;
    private int _activeRings;

    public override void _Ready()
    {
        _rng.Seed = 4242UL;
    }

    public void SpawnHitSpark(Vector2 position, Color color)
    {
        for (int i = 0; i < 3; i++)
        {
            if (_activeSparks >= MaxSparks)
            {
                break;
            }

            float angle = _rng.RandfRange(0f, Mathf.Tau);
            float speed = _rng.RandfRange(90f, 220f);
            _sparks[_activeSparks++] = new Spark
            {
                Position = position,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Life = 0.22f,
                MaxLife = 0.22f,
                Size = 3.2f,
                Color = color
            };
        }

        QueueRedraw();
    }

    public void SpawnDeathBurst(Vector2 position, Color color, float scale = 1f)
    {
        if (_activeRings < MaxRings)
        {
            _rings[_activeRings++] = new ShockRing
            {
                Position = position,
                Life = 0.28f,
                MaxLife = 0.28f,
                MaxRadius = 42f * scale,
                Color = color
            };
        }

        int sparkCount = Mathf.Clamp((int)(7 * scale), 5, 14);
        for (int i = 0; i < sparkCount; i++)
        {
            if (_activeSparks >= MaxSparks)
            {
                break;
            }

            float angle = _rng.RandfRange(0f, Mathf.Tau);
            float speed = _rng.RandfRange(120f, 300f) * scale;
            _sparks[_activeSparks++] = new Spark
            {
                Position = position,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Life = 0.34f,
                MaxLife = 0.34f,
                Size = 4.2f * Mathf.Min(1.5f, scale),
                Color = color
            };
        }

        QueueRedraw();
    }

    public void ResetPool()
    {
        _activeSparks = 0;
        _activeRings = 0;
        QueueRedraw();
    }

    public void ApplyOriginShift(Vector2 shift)
    {
        for (int i = 0; i < _activeSparks; i++)
        {
            _sparks[i].Position -= shift;
        }

        for (int i = 0; i < _activeRings; i++)
        {
            _rings[i].Position -= shift;
        }
    }

    public override void _Process(double delta)
    {
        if (_activeSparks == 0 && _activeRings == 0)
        {
            return;
        }

        float dt = (float)delta;

        for (int i = _activeSparks - 1; i >= 0; i--)
        {
            _sparks[i].Life -= dt;
            if (_sparks[i].Life <= 0f)
            {
                _sparks[i] = _sparks[_activeSparks - 1];
                _activeSparks--;
                continue;
            }

            _sparks[i].Position += _sparks[i].Velocity * dt;
            _sparks[i].Velocity *= 1f - Mathf.Min(1f, 4.5f * dt);
        }

        for (int i = _activeRings - 1; i >= 0; i--)
        {
            _rings[i].Life -= dt;
            if (_rings[i].Life <= 0f)
            {
                _rings[i] = _rings[_activeRings - 1];
                _activeRings--;
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        for (int i = 0; i < _activeRings; i++)
        {
            ref readonly ShockRing r = ref _rings[i];
            float t = 1f - (r.Life / r.MaxLife);
            float radius = Mathf.Lerp(8f, r.MaxRadius, t);
            Color c = new(r.Color.R, r.Color.G, r.Color.B, (1f - t) * 0.85f);
            DrawArc(r.Position, radius, 0f, Mathf.Tau, 24, c, 2.5f, true);
        }

        for (int i = 0; i < _activeSparks; i++)
        {
            ref readonly Spark s = ref _sparks[i];
            float alpha = Mathf.Clamp(s.Life / s.MaxLife, 0f, 1f);
            Color c = new(s.Color.R, s.Color.G, s.Color.B, alpha);
            DrawCircle(s.Position, s.Size * alpha, c);
        }
    }
}

