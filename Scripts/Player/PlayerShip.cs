using Godot;
using VoidPath.Combat;

namespace VoidPath.Player;

/// <summary>
/// Корабль игрока: плавное движение во все стороны в пустоте от плавающего джойстика.
/// </summary>
public partial class PlayerShip : CharacterBody2D
{
    [Export] public float MoveSpeed { get; set; } = 430f;
    [Export] public float Acceleration { get; set; } = 2800f;
    [Export] public float Friction { get; set; } = 2200f;
    [Export] public float TurnSpeed { get; set; } = 14f;

    private Node2D? _visualRoot;
    private Polygon2D? _thrusterGlow;
    private WeaponController? _weaponController;
    private Vector2 _moveInput;
    private float _thrusterPulseTime;

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
        _visualRoot = GetNodeOrNull<Node2D>("VisualRoot");
        _thrusterGlow = GetNodeOrNull<Polygon2D>("VisualRoot/ThrusterGlow");
        _weaponController = GetNodeOrNull<WeaponController>("WeaponController");

        // По умолчанию нос корабля смотрит вверх (-PI / 2)
        if (_visualRoot != null)
        {
            _visualRoot.Rotation = -Mathf.Pi * 0.5f;
        }
    }

    public void InitializeCombat(BulletPool bulletPool, SpatialGrid2D targetGrid)
    {
        _weaponController?.Initialize(bulletPool, targetGrid);
    }

    /// <summary>
    /// Задаёт нормализованный вектор управления (из плавающего джойстика).
    /// </summary>
    public void SetMoveInput(Vector2 input)
    {
        _moveInput = input.LengthSquared() > 1f ? input.Normalized() : input;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector2 input = _moveInput;

        // Запасной ввод с клавиатуры на ПК (если джойстик не зажат)
        if (input == Vector2.Zero)
        {
            input = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        }

        Vector2 velocity = Velocity;
        if (input.LengthSquared() > 0.0001f)
        {
            Vector2 targetVelocity = input * MoveSpeed;
            velocity = velocity.MoveToward(targetVelocity, Acceleration * dt);
        }
        else
        {
            velocity = velocity.MoveToward(Vector2.Zero, Friction * dt);
        }

        Velocity = velocity;
        MoveAndSlide();

        UpdateVisuals(dt, velocity);
    }

    private void UpdateVisuals(float dt, Vector2 velocity)
    {
        float speedSq = velocity.LengthSquared();
        if (_visualRoot != null && speedSq > 16f)
        {
            float targetAngle = velocity.Angle();
            float weight = 1f - Mathf.Exp(-TurnSpeed * dt);
            _visualRoot.Rotation = Mathf.LerpAngle(_visualRoot.Rotation, targetAngle, weight);
        }

        if (_thrusterGlow != null)
        {
            _thrusterPulseTime += dt * 24f;
            if (_thrusterPulseTime > 1000f)
            {
                _thrusterPulseTime -= 1000f;
            }

            float speedRatio = Mathf.Clamp(Mathf.Sqrt(speedSq) / Mathf.Max(1f, MoveSpeed), 0f, 1f);
            float pulse = 0.88f + 0.12f * Mathf.Sin(_thrusterPulseTime);
            float lengthScale = Mathf.Lerp(0.35f, 1.15f, speedRatio) * pulse;
            float widthScale = Mathf.Lerp(0.6f, 1.0f, speedRatio);
            _thrusterGlow.Scale = new Vector2(lengthScale, widthScale);
        }
    }
}

