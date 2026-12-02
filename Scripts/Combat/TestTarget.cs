using Godot;

namespace VoidPath.Combat;

/// <summary>
/// Временная тестовая мишень для проверки автоприцеливания и пула пуль на Этапе 3.
/// На Этапе 4 будет заменена на полноценных врагов с HealthComponent и WaveSpawner.
/// </summary>
public partial class TestTarget : Area2D, IDamageable
{
    private static readonly Color BaseColor = new(1f, 0.22f, 0.48f, 1f);
    private static readonly Color HitColor = new(1f, 1f, 1f, 1f);

    private Polygon2D? _body;
    private float _flashTimer;

    public bool IsAlive => true;
    public int HitCount { get; private set; }

    public override void _Ready()
    {
        _body = GetNodeOrNull<Polygon2D>("Body");
        if (_body != null)
        {
            _body.Color = BaseColor;
        }
    }

    public override void _Process(double delta)
    {
        if (_flashTimer > 0f)
        {
            _flashTimer -= (float)delta;
            if (_flashTimer <= 0f && _body != null)
            {
                _body.Color = BaseColor;
            }
        }
    }

    public void TakeDamage(float amount)
    {
        HitCount++;
        _flashTimer = 0.08f;
        if (_body != null)
        {
            _body.Color = HitColor;
        }
    }
}

