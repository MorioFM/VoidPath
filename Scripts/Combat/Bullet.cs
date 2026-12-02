using Godot;

namespace VoidPath.Combat;

/// <summary>
/// Пуля (игрока или врага), управляемая из BulletPool без аллокаций и лишних interop-вызовов.
/// </summary>
public partial class Bullet : Area2D
{
    private BulletPool? _pool;
    private Vector2 _velocity;
    private float _damage;
    private float _lifeRemaining;
    private int _pierceLeft;
    private bool _active;

    public bool IsActive => _active;

    public override void _Ready()
    {
        AreaEntered += OnAreaEntered;
        BodyEntered += OnBodyEntered;
        SetPhysicsProcess(false);
    }

    public override void _ExitTree()
    {
        AreaEntered -= OnAreaEntered;
        BodyEntered -= OnBodyEntered;
    }

    public void Initialize(BulletPool pool)
    {
        _pool = pool;
        _active = false;
        Visible = false;
        Monitoring = false;
        Monitorable = false;
    }

    public void Activate(
        Vector2 position,
        Vector2 direction,
        float speed,
        float damage,
        float lifetime,
        int pierce,
        Color color,
        uint collisionLayer,
        uint collisionMask)
    {
        GlobalPosition = position;
        Rotation = direction.Angle();
        _velocity = direction * speed;
        _damage = damage;
        _lifeRemaining = lifetime;
        _pierceLeft = pierce;
        Modulate = color;
        CollisionLayer = collisionLayer;
        CollisionMask = collisionMask;

        _active = true;
        Visible = true;
        Monitoring = true;
    }

    /// <summary>
    /// Обновляется пакетно из BulletPool за один цикл. Возвращает true, если время жизни истекло.
    /// </summary>
    public bool Step(float dt)
    {
        if (!_active)
        {
            return false;
        }

        Position += _velocity * dt;
        _lifeRemaining -= dt;
        return _lifeRemaining <= 0f;
    }

    public void DeactivateImmediate()
    {
        _active = false;
        Visible = false;
        Monitoring = false;
        Monitorable = false;
    }

    private void RequestReturn()
    {
        if (!_active)
        {
            return;
        }

        _active = false;
        Visible = false;
        _pool?.EnqueueReturn(this);
    }

    private void OnAreaEntered(Area2D area)
    {
        TryHit(area);
    }

    private void OnBodyEntered(Node2D body)
    {
        TryHit(body);
    }

    private void TryHit(Node2D targetNode)
    {
        if (!_active)
        {
            return;
        }

        if (targetNode is IDamageable damageable && damageable.IsAlive)
        {
            damageable.TakeDamage(_damage);
            _pierceLeft--;
            if (_pierceLeft <= 0)
            {
                RequestReturn();
            }
        }
    }
}

