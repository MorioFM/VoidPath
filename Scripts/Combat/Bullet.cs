using Godot;

namespace VoidPath.Combat;

/// <summary>
/// Пуля или самонаводящаяся ракета, управляемая из BulletPool без аллокаций.
/// </summary>
public partial class Bullet : Area2D
{
    private BulletPool? _pool;
    private Vector2 _velocity;
    private float _speed;
    private float _damage;
    private float _lifeRemaining;
    private int _pierceLeft;
    private bool _active;

    private bool _isHoming;
    private float _homingTurnRate;
    private float _retargetTimer;
    private Node2D? _homingTarget;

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
        uint collisionMask,
        bool isHoming = false,
        float homingTurnRate = 0f,
        Node2D? initialTarget = null)
    {
        GlobalPosition = position;
        Rotation = direction.Angle();
        _speed = speed;
        _velocity = direction * speed;
        _damage = damage;
        _lifeRemaining = lifetime;
        _pierceLeft = pierce;
        Modulate = color;
        CollisionLayer = collisionLayer;
        CollisionMask = collisionMask;

        _isHoming = isHoming;
        _homingTurnRate = homingTurnRate;
        _homingTarget = initialTarget;
        _retargetTimer = 0f;

        Scale = isHoming ? new Vector2(1.25f, 1.35f) : Vector2.One;

        _active = true;
        Visible = true;
        Monitoring = true;
    }

    public bool Step(float dt, SpatialGrid2D? targetGrid)
    {
        if (!_active)
        {
            return false;
        }

        if (_isHoming && targetGrid != null)
        {
            UpdateHoming(dt, targetGrid);
        }

        Position += _velocity * dt;
        _lifeRemaining -= dt;
        return _lifeRemaining <= 0f;
    }

    private void UpdateHoming(float dt, SpatialGrid2D targetGrid)
    {
        _retargetTimer -= dt;
        bool needTarget = _homingTarget == null
            || !IsInstanceValid(_homingTarget)
            || (_homingTarget is IDamageable dmg && !dmg.IsAlive);

        if (needTarget || _retargetTimer <= 0f)
        {
            _homingTarget = targetGrid.FindNearest(GlobalPosition, 620f);
            _retargetTimer = 0.12f;
        }

        if (_homingTarget != null)
        {
            Vector2 toTarget = _homingTarget.GlobalPosition - GlobalPosition;
            if (toTarget.LengthSquared() > 4f)
            {
                float currentAngle = _velocity.Angle();
                float targetAngle = toTarget.Angle();
                float nextAngle = Mathf.RotateToward(currentAngle, targetAngle, _homingTurnRate * dt);
                _velocity = new Vector2(Mathf.Cos(nextAngle), Mathf.Sin(nextAngle)) * _speed;
                Rotation = nextAngle;
            }
        }
    }

    public void DeactivateImmediate()
    {
        _active = false;
        _homingTarget = null;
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
        _homingTarget = null;
        Visible = false;
        _pool?.EnqueueReturn(this);
    }

    private void OnAreaEntered(Area2D area) => TryHit(area);
    private void OnBodyEntered(Node2D body) => TryHit(body);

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
