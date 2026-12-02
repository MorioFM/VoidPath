using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Resources;

namespace VoidPath.Enemies;

/// <summary>
/// Универсальный пулированный враг: поддерживает 4 поведения (камикадзе, стрелок, танк, спавнер).
/// </summary>
public partial class Enemy : Area2D, IDamageable
{
    private static readonly Color HitFlashColor = new(1f, 1f, 1f, 1f);

    // Слой 4 (EnemyBullets = 8), маска 1 (Player = 1)
    private const uint EnemyBulletLayer = 8;
    private const uint PlayerMask = 1;

    private EnemyPool? _pool;
    private HealthComponent? _health;
    private Node2D? _visualRoot;
    private Polygon2D? _dartShape;
    private Polygon2D? _shooterShape;
    private Polygon2D? _tankShape;
    private Polygon2D? _spawnerShape;
    private Polygon2D? _activeBody;

    private EnemyData? _data;
    private Color _baseColor = new(1f, 0.22f, 0.45f, 1f);
    private float _flashTimer;
    private float _actionTimer;
    private float _strafeSign = 1f;
    private bool _active;

    public bool IsActive => _active;
    public bool IsAlive => _active && _health != null && _health.IsAlive;
    public float ContactDamage => _data?.ContactDamage ?? 10f;
    public EnemyData? Data => _data;

    public override void _Ready()
    {
        _health = GetNodeOrNull<HealthComponent>("HealthComponent");
        _visualRoot = GetNodeOrNull<Node2D>("VisualRoot");
        _dartShape = GetNodeOrNull<Polygon2D>("VisualRoot/DartShape");
        _shooterShape = GetNodeOrNull<Polygon2D>("VisualRoot/ShooterShape");
        _tankShape = GetNodeOrNull<Polygon2D>("VisualRoot/TankShape");
        _spawnerShape = GetNodeOrNull<Polygon2D>("VisualRoot/SpawnerShape");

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

    public void Activate(EnemyData data, Vector2 position, float strafeSign = 1f)
    {
        _data = data;
        _baseColor = data.BodyColor;
        _flashTimer = 0f;
        _strafeSign = strafeSign;
        _actionTimer = data.ActionCooldown * 0.65f;

        GlobalPosition = position;
        Scale = new Vector2(data.VisualScale, data.VisualScale);

        SelectVisualForBehavior(data.BehaviorType);
        if (_activeBody != null)
        {
            _activeBody.Color = _baseColor;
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
            if (_flashTimer <= 0f && _activeBody != null)
            {
                _activeBody.Color = _baseColor;
            }
        }

        Vector2 myPos = Position;
        Vector2 toPlayer = playerPos - myPos;
        float distSq = toPlayer.LengthSquared();

        if (distSq > despawnDistSq)
        {
            float angle = rng.RandfRange(0f, Mathf.Tau);
            Position = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * wrapRadius;
            return;
        }

        float dist = distSq > 0.001f ? Mathf.Sqrt(distSq) : 0.001f;
        Vector2 dirToPlayer = toPlayer / dist;
        Vector2 velocity = ComputeBehaviorVelocity(dt, dirToPlayer, dist, rng);

        // Лёгкое разделение от соседей через SpatialGrid2D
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
            _visualRoot.Rotation = dirToPlayer.Angle();
        }
    }

    private Vector2 ComputeBehaviorVelocity(float dt, Vector2 dirToPlayer, float dist, RandomNumberGenerator rng)
    {
        EnemyBehaviorType behavior = _data!.BehaviorType;
        if (behavior == EnemyBehaviorType.Kamikaze || behavior == EnemyBehaviorType.Tank)
        {
            return dirToPlayer * _data.MoveSpeed;
        }

        float preferred = _data.PreferredRange;
        Vector2 moveVel;

        if (dist > preferred * 1.12f)
        {
            moveVel = dirToPlayer * _data.MoveSpeed;
        }
        else if (dist < preferred * 0.72f)
        {
            moveVel = -dirToPlayer * (_data.MoveSpeed * 0.65f);
        }
        else
        {
            // Плавный боковой манёвр на рабочей дистанции
            Vector2 tangent = new Vector2(-dirToPlayer.Y, dirToPlayer.X) * _strafeSign;
            moveVel = tangent * (_data.MoveSpeed * 0.55f);
        }

        _actionTimer -= dt;
        if (_actionTimer <= 0f)
        {
            if (behavior == EnemyBehaviorType.Shooter && dist <= preferred * 1.45f)
            {
                FireAtPlayer(dirToPlayer);
                _actionTimer = _data.ActionCooldown;
            }
            else if (behavior == EnemyBehaviorType.Spawner && dist <= preferred * 1.65f)
            {
                SpawnMinions(rng);
                _actionTimer = _data.ActionCooldown;
            }
        }

        return moveVel;
    }

    private void FireAtPlayer(Vector2 dirToPlayer)
    {
        BulletPool? bullets = _pool?.BulletPool;
        if (bullets == null || _data == null)
        {
            return;
        }

        bullets.Spawn(
            GlobalPosition + dirToPlayer * 22f,
            dirToPlayer,
            _data.ProjectileSpeed,
            _data.ProjectileDamage,
            3.2f,
            1,
            _data.ProjectileColor,
            EnemyBulletLayer,
            PlayerMask);
    }

    private void SpawnMinions(RandomNumberGenerator rng)
    {
        if (_pool == null || _data?.SpawnedEnemy == null)
        {
            return;
        }

        int count = Mathf.Max(1, _data.SpawnCount);
        for (int i = 0; i < count; i++)
        {
            float angle = rng.RandfRange(0f, Mathf.Tau);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 34f;
            _pool.Spawn(_data.SpawnedEnemy, Position + offset);
        }
    }

    private void SelectVisualForBehavior(EnemyBehaviorType behavior)
    {
        if (_dartShape != null) _dartShape.Visible = behavior == EnemyBehaviorType.Kamikaze;
        if (_shooterShape != null) _shooterShape.Visible = behavior == EnemyBehaviorType.Shooter;
        if (_tankShape != null) _tankShape.Visible = behavior == EnemyBehaviorType.Tank;
        if (_spawnerShape != null) _spawnerShape.Visible = behavior == EnemyBehaviorType.Spawner;

        _activeBody = behavior switch
        {
            EnemyBehaviorType.Shooter => _shooterShape,
            EnemyBehaviorType.Tank => _tankShape,
            EnemyBehaviorType.Spawner => _spawnerShape,
            _ => _dartShape
        };
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive)
        {
            return;
        }

        _flashTimer = 0.07f;
        if (_activeBody != null)
        {
            _activeBody.Color = HitFlashColor;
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
