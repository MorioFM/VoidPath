using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Resources;

namespace VoidPath.Enemies;

/// <summary>
/// Универсальный пулированный враг: камикадзе, стрелок, танк, спавнер, элита и 3-фазный босс.
/// </summary>
public partial class Enemy : Area2D, IDamageable
{
    private static readonly Color HitFlashColor = new(1f, 1f, 1f, 1f);
    private static readonly Color BossPhase2Color = new(1f, 0.52f, 0.12f, 1f);
    private static readonly Color BossPhase3Color = new(1f, 0.25f, 0.25f, 1f);

    private const uint EnemyBulletLayer = 8;
    private const uint PlayerMask = 1;

    private EnemyPool? _pool;
    private HealthComponent? _health;
    private Node2D? _visualRoot;
    private Polygon2D? _dartShape;
    private Polygon2D? _shooterShape;
    private Polygon2D? _tankShape;
    private Polygon2D? _spawnerShape;
    private Polygon2D? _eliteShape;
    private Polygon2D? _bossShape;
    private Polygon2D? _activeBody;

    private EnemyData? _data;
    private Color _baseColor = new(1f, 0.22f, 0.45f, 1f);
    private float _speedMultiplier = 1f;
    private float _flashTimer;
    private float _actionTimer;
    private float _secondaryTimer;
    private float _spiralAngle;
    private float _dashTimer;
    private float _strafeSign = 1f;
    private int _bossPhase = 1;
    private int _attackStepCount;
    private bool _active;

    public bool IsActive => _active;
    public bool IsAlive => _active && _health != null && _health.IsAlive;
    public float ContactDamage => _data?.ContactDamage ?? 10f;
    public EnemyData? Data => _data;
    public int BossPhase => _bossPhase;

    public override void _Ready()
    {
        _health = GetNodeOrNull<HealthComponent>("HealthComponent");
        _visualRoot = GetNodeOrNull<Node2D>("VisualRoot");
        _dartShape = GetNodeOrNull<Polygon2D>("VisualRoot/DartShape");
        _shooterShape = GetNodeOrNull<Polygon2D>("VisualRoot/ShooterShape");
        _tankShape = GetNodeOrNull<Polygon2D>("VisualRoot/TankShape");
        _spawnerShape = GetNodeOrNull<Polygon2D>("VisualRoot/SpawnerShape");
        _eliteShape = GetNodeOrNull<Polygon2D>("VisualRoot/EliteShape");
        _bossShape = GetNodeOrNull<Polygon2D>("VisualRoot/BossShape");

        if (_health != null)
        {
            _health.Died += OnDied;
            _health.HealthChanged += OnHealthChanged;
        }

        SetProcess(false);
        SetPhysicsProcess(false);
    }

    public override void _ExitTree()
    {
        if (_health != null && IsInstanceValid(_health))
        {
            _health.Died -= OnDied;
            _health.HealthChanged -= OnHealthChanged;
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

    public void Activate(
        EnemyData data,
        Vector2 position,
        float strafeSign = 1f,
        float healthMultiplier = 1f,
        float speedMultiplier = 1f)
    {
        _data = data;
        _baseColor = data.BodyColor;
        _speedMultiplier = Mathf.Max(0.2f, speedMultiplier);
        _flashTimer = 0f;
        _strafeSign = strafeSign;
        _actionTimer = data.ActionCooldown * 0.65f;
        _secondaryTimer = 4.5f;
        _spiralAngle = 0f;
        _dashTimer = 0f;
        _bossPhase = 1;
        _attackStepCount = 0;

        GlobalPosition = position;
        Scale = new Vector2(data.VisualScale, data.VisualScale);

        SelectVisualForBehavior(data.BehaviorType);
        if (_activeBody != null)
        {
            _activeBody.Color = _baseColor;
        }

        _health?.Reset(data.MaxHealth * Mathf.Max(0.1f, healthMultiplier));

        _active = true;
        Visible = true;
        Monitorable = true;

        if (data.BehaviorType == EnemyBehaviorType.Boss && _health != null)
        {
            _pool?.NotifyBossHealthChanged(_health.CurrentHealth, _health.MaxHealth, _bossPhase);
        }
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
        if (sepRadius > 0f && _data.BehaviorType != EnemyBehaviorType.Boss)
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
        float moveSpeed = _data.MoveSpeed * _speedMultiplier;

        if (behavior == EnemyBehaviorType.Kamikaze || behavior == EnemyBehaviorType.Tank)
        {
            return dirToPlayer * moveSpeed;
        }

        if (behavior == EnemyBehaviorType.Boss)
        {
            return ComputeBossBehavior(dt, dirToPlayer, dist, moveSpeed, rng);
        }

        float preferred = _data.PreferredRange;
        Vector2 moveVel = ComputeRangedVelocity(dirToPlayer, dist, preferred, moveSpeed);

        _actionTimer -= dt;
        if (_actionTimer <= 0f)
        {
            if (behavior == EnemyBehaviorType.Shooter && dist <= preferred * 1.45f)
            {
                FireBullet(dirToPlayer);
                _actionTimer = _data.ActionCooldown;
            }
            else if (behavior == EnemyBehaviorType.Spawner && dist <= preferred * 1.65f)
            {
                SpawnMinions(_data.SpawnCount, rng);
                _actionTimer = _data.ActionCooldown;
            }
            else if (behavior == EnemyBehaviorType.Elite && dist <= preferred * 1.8f)
            {
                FireSpread(dirToPlayer, 5, 16f);
                _actionTimer = _data.ActionCooldown;
            }
        }

        return moveVel;
    }

    private Vector2 ComputeBossBehavior(float dt, Vector2 dirToPlayer, float dist, float moveSpeed, RandomNumberGenerator rng)
    {
        float preferred = _data!.PreferredRange;
        Vector2 velocity;

        if (_bossPhase == 3)
        {
            // Фаза 3: периодические рывки к игроку + плотные круговые залпы
            _dashTimer -= dt;
            if (_dashTimer > 0.7f)
            {
                velocity = dirToPlayer * (moveSpeed * 2.4f);
            }
            else
            {
                velocity = ComputeRangedVelocity(dirToPlayer, dist, preferred * 0.85f, moveSpeed * 1.35f);
                if (_dashTimer <= -1.8f)
                {
                    _dashTimer = 1.55f;
                    FireRadialRing(14, _spiralAngle);
                    _spiralAngle += 0.25f;
                }
            }
        }
        else
        {
            float phaseSpeedMult = _bossPhase == 2 ? 1.22f : 1.0f;
            velocity = ComputeRangedVelocity(dirToPlayer, dist, preferred, moveSpeed * phaseSpeedMult);
        }

        _actionTimer -= dt;
        if (_actionTimer <= 0f)
        {
            _attackStepCount++;
            if (_bossPhase == 1)
            {
                if (_attackStepCount % 3 == 0)
                {
                    FireRadialRing(8, _spiralAngle);
                    _spiralAngle += 0.35f;
                }
                else
                {
                    FireSpread(dirToPlayer, 3, 18f);
                }
                _actionTimer = _data.ActionCooldown;
            }
            else if (_bossPhase == 2)
            {
                FireRadialRing(10, _spiralAngle);
                _spiralAngle += 0.42f;
                _actionTimer = _data.ActionCooldown * 0.78f;
            }
            else
            {
                FireSpread(dirToPlayer, 5, 14f);
                _actionTimer = _data.ActionCooldown * 0.65f;
            }
        }

        if (_bossPhase >= 2)
        {
            _secondaryTimer -= dt;
            if (_secondaryTimer <= 0f)
            {
                SpawnMinions(_data.SpawnCount, rng);
                _secondaryTimer = _bossPhase == 3 ? 4.2f : 5.5f;
            }
        }

        return velocity;
    }

    private Vector2 ComputeRangedVelocity(Vector2 dirToPlayer, float dist, float preferred, float moveSpeed)
    {
        if (dist > preferred * 1.12f)
        {
            return dirToPlayer * moveSpeed;
        }

        if (dist < preferred * 0.72f)
        {
            return -dirToPlayer * (moveSpeed * 0.65f);
        }

        Vector2 tangent = new Vector2(-dirToPlayer.Y, dirToPlayer.X) * _strafeSign;
        return tangent * (moveSpeed * 0.55f);
    }

    private void FireBullet(Vector2 dir)
    {
        BulletPool? bullets = _pool?.BulletPool;
        if (bullets == null || _data == null)
        {
            return;
        }

        bullets.Spawn(
            GlobalPosition + dir * 24f,
            dir,
            _data.ProjectileSpeed,
            _data.ProjectileDamage,
            3.4f,
            1,
            _data.ProjectileColor,
            EnemyBulletLayer,
            PlayerMask);
    }

    private void FireSpread(Vector2 centerDir, int count, float stepDeg)
    {
        float stepRad = Mathf.DegToRad(stepDeg);
        float start = -stepRad * (count - 1) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            FireBullet(centerDir.Rotated(start + stepRad * i));
        }
    }

    private void FireRadialRing(int count, float angleOffset)
    {
        float step = Mathf.Tau / count;
        for (int i = 0; i < count; i++)
        {
            float a = angleOffset + step * i;
            FireBullet(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
        }
    }

    private void SpawnMinions(int count, RandomNumberGenerator rng)
    {
        if (_pool == null || _data?.SpawnedEnemy == null)
        {
            return;
        }

        int safeCount = Mathf.Max(1, count);
        for (int i = 0; i < safeCount; i++)
        {
            float angle = rng.RandfRange(0f, Mathf.Tau);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 46f;
            _pool.Spawn(_data.SpawnedEnemy, Position + offset);
        }
    }

    private void SelectVisualForBehavior(EnemyBehaviorType behavior)
    {
        if (_dartShape != null) _dartShape.Visible = behavior == EnemyBehaviorType.Kamikaze;
        if (_shooterShape != null) _shooterShape.Visible = behavior == EnemyBehaviorType.Shooter;
        if (_tankShape != null) _tankShape.Visible = behavior == EnemyBehaviorType.Tank;
        if (_spawnerShape != null) _spawnerShape.Visible = behavior == EnemyBehaviorType.Spawner;
        if (_eliteShape != null) _eliteShape.Visible = behavior == EnemyBehaviorType.Elite;
        if (_bossShape != null) _bossShape.Visible = behavior == EnemyBehaviorType.Boss;

        _activeBody = behavior switch
        {
            EnemyBehaviorType.Shooter => _shooterShape,
            EnemyBehaviorType.Tank => _tankShape,
            EnemyBehaviorType.Spawner => _spawnerShape,
            EnemyBehaviorType.Elite => _eliteShape,
            EnemyBehaviorType.Boss => _bossShape,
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

        _pool?.NotifyEnemyDamaged(GlobalPosition, amount, _baseColor);
        _health?.TakeDamage(amount);
    }

    private void OnHealthChanged(float current, float max)
    {
        if (!_active || _data?.BehaviorType != EnemyBehaviorType.Boss || max <= 0f)
        {
            return;
        }

        float ratio = current / max;
        int nextPhase = ratio <= 0.30f ? 3 : (ratio <= 0.65f ? 2 : 1);
        if (nextPhase != _bossPhase)
        {
            _bossPhase = nextPhase;
            _baseColor = nextPhase == 3 ? BossPhase3Color : BossPhase2Color;
            if (_flashTimer <= 0f && _activeBody != null)
            {
                _activeBody.Color = _baseColor;
            }
        }

        _pool?.NotifyBossHealthChanged(current, max, _bossPhase);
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
