using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Resources;

namespace VoidPath.Enemies;

/// <summary>
/// Базовый враг (Этап 4: дрон-камикадзе). Движется к игроку с лёгким разделением,
/// получает урон через HealthComponent и возвращается в EnemyPool при смерти.
/// </summary>
public partial class Enemy : Area2D, IDamageable
{
    private static readonly Color HitFlashColor = new(1f, 1f, 1f, 1f);

    private EnemyPool? _pool;
    private HealthComponent? _health;
    private Node2D? _visualRoot;
    private Polygon2D? _bodyPolygon;

    private EnemyData? _data;
    private Color _baseColor = new(1f, 0.22f, 0.45f, 1f);
    private float _flashTimer;
    private bool _active;

    public bool IsActive => _active;
    public bool IsAlive => _active && _health != null && _health.IsAlive;
    public float ContactDamage => _data?.ContactDamage ?? 10f;
    public EnemyData? Data => _data;

    public override void _Ready()
    {
        _health = GetNodeOrNull<HealthComponent>("HealthComponent");
        _visualRoot = GetNodeOrNull<Node2D>("VisualRoot");
        _bodyPolygon = GetNodeOrNull<Polygon2D>("VisualRoot/BodyPolygon");

        if (_health != null)
        {
            _health.Died += OnDied;
        }

        SetProcess(false);
        SetPhysicsProcess(false);
    }

    public override void _ExitTree()
    {
        if (_health != null && IsInstanceValid(_health))
        {
            _health.Died -= OnDied;
        }
    }

    public void Initialize(EnemyPool pool)
    {
        _pool = pool;
        _active = false;
        Visible = false;
        Monitoring = false;
        Monitorable = false;
    }

    public void Activate(EnemyData data, Vector2 position)
    {
        _data = data;
        _baseColor = data.BodyColor;
        _flashTimer = 0f;

        GlobalPosition = position;
        Scale = new Vector2(data.VisualScale, data.VisualScale);

        if (_bodyPolygon != null)
        {
            _bodyPolygon.Color = _baseColor;
        }

        _health?.Reset(data.MaxHealth);

        _active = true;
        Visible = true;
        Monitorable = true;
    }

    public void DeactivateImmediate()
    {
        _active = false;
        Visible = false;
        Monitoring = false;
        Monitorable = false;
    }

    /// <summary>
    /// Пакетное обновление врага из EnemyPool за один цикл без аллокаций.
    /// </summary>
    public void Step(
        float dt,
        Vector2 playerPos,
        SpatialGrid2D grid,
        List<Node2D> neighborBuffer,
        float despawnDistSq,
        float wrapRadius,
        RandomNumberGenerator rng)
    {
        if (!_active || _data == null)
        {
            return;
        }

        if (_flashTimer > 0f)
        {
            _flashTimer -= dt;
            if (_flashTimer <= 0f && _bodyPolygon != null)
            {
                _bodyPolygon.Color = _baseColor;
            }
        }

        Vector2 myPos = Position;
        Vector2 toPlayer = playerPos - myPos;
        float distSq = toPlayer.LengthSquared();

        // Если враг остался далеко за экраном — телепортируем на границу спавна вокруг игрока
        if (distSq > despawnDistSq)
        {
            float angle = rng.RandfRange(0f, Mathf.Tau);
            Position = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * wrapRadius;
            return;
        }

        Vector2 moveDir = distSq > 0.001f ? toPlayer / Mathf.Sqrt(distSq) : Vector2.Right;
        Vector2 velocity = moveDir * _data.MoveSpeed;

        // Лёгкое разделение от соседних врагов через SpatialGrid2D (без тяжелой физики)
        float sepRadius = _data.SeparationRadius;
        if (sepRadius > 0f)
        {
            grid.QueryRadius(myPos, sepRadius, neighborBuffer);
            float sepRadiusSq = sepRadius * sepRadius;
            Vector2 push = Vector2.Zero;
            int count = neighborBuffer.Count;

            for (int i = 0; i < count; i++)
            {
                Node2D other = neighborBuffer[i];
                if (other == this)
                {
                    continue;
                }

                Vector2 diff = myPos - other.Position;
                float dSq = diff.LengthSquared();
                if (dSq > 0.001f && dSq < sepRadiusSq)
                {
                    float d = Mathf.Sqrt(dSq);
                    float factor = 1f - (d / sepRadius);
                    push += (diff / d) * factor;
                }
            }

            velocity += push * _data.SeparationStrength;
        }

        Position = myPos + velocity * dt;

        if (_visualRoot != null)
        {
            _visualRoot.Rotation = moveDir.Angle();
        }
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive)
        {
            return;
        }

        _flashTimer = 0.07f;
        if (_bodyPolygon != null)
        {
            _bodyPolygon.Color = HitFlashColor;
        }

        _health?.TakeDamage(amount);
    }

    private void OnDied()
    {
        if (!_active)
        {
            return;
        }

        Vector2 deathPos = GlobalPosition;
        EnemyData? data = _data;
        _active = false;
        Visible = false;
        _pool?.NotifyEnemyDied(this, data, deathPos);
    }
}

