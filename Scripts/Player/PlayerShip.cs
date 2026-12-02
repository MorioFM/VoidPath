using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Enemies;

namespace VoidPath.Player;

/// <summary>
/// Корабль игрока: движение, автострельба и получение урона через HealthComponent.
/// </summary>
public partial class PlayerShip : CharacterBody2D, IDamageable
{
    [Export] public float MoveSpeed { get; set; } = 430f;
    [Export] public float Acceleration { get; set; } = 2800f;
    [Export] public float Friction { get; set; } = 2200f;
    [Export] public float TurnSpeed { get; set; } = 14f;
    [Export] public float DamageCooldown { get; set; } = 0.45f;

    public event Action? PlayerDied;

    private static readonly Color NormalFrameColor = new(0f, 0.94f, 1f, 1f);
    private static readonly Color HitFrameColor = new(1f, 0.25f, 0.45f, 1f);

    private Node2D? _visualRoot;
    private Polygon2D? _thrusterGlow;
    private Polygon2D? _outerFrame;
    private WeaponController? _weaponController;
    private HealthComponent? _health;
    private Area2D? _hurtbox;

    private readonly List<Enemy> _overlappingEnemies = new(8);
    private Vector2 _moveInput;
    private float _thrusterPulseTime;
    private float _invulnTimer;
    private float _hitFlashTimer;

    public bool IsAlive => _health != null && _health.IsAlive;
    public float CurrentHealth => _health?.CurrentHealth ?? 0f;
    public float MaxHealth => _health?.MaxHealth ?? 100f;

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
        _visualRoot = GetNodeOrNull<Node2D>("VisualRoot");
        _thrusterGlow = GetNodeOrNull<Polygon2D>("VisualRoot/ThrusterGlow");
        _outerFrame = GetNodeOrNull<Polygon2D>("VisualRoot/OuterFrame");
        _weaponController = GetNodeOrNull<WeaponController>("WeaponController");
        _health = GetNodeOrNull<HealthComponent>("HealthComponent");
        _hurtbox = GetNodeOrNull<Area2D>("Hurtbox");

        if (_visualRoot != null)
        {
            _visualRoot.Rotation = -Mathf.Pi * 0.5f;
        }

        if (_health != null)
        {
            _health.Died += OnHealthDied;
        }

        if (_hurtbox != null)
        {
            _hurtbox.AreaEntered += OnHurtboxAreaEntered;
            _hurtbox.AreaExited += OnHurtboxAreaExited;
        }
    }

    public override void _ExitTree()
    {
        if (_health != null && IsInstanceValid(_health))
        {
            _health.Died -= OnHealthDied;
        }

        if (_hurtbox != null && IsInstanceValid(_hurtbox))
        {
            _hurtbox.AreaEntered -= OnHurtboxAreaEntered;
            _hurtbox.AreaExited -= OnHurtboxAreaExited;
        }
    }

    public void InitializeCombat(BulletPool bulletPool, SpatialGrid2D targetGrid)
    {
        _weaponController?.Initialize(bulletPool, targetGrid);
    }

    public void ResetShip()
    {
        _overlappingEnemies.Clear();
        _invulnTimer = 0f;
        _hitFlashTimer = 0f;
        Velocity = Vector2.Zero;
        Visible = true;
        _health?.Reset(MaxHealth);

        if (_outerFrame != null)
        {
            _outerFrame.Color = NormalFrameColor;
        }

        _weaponController?.SetPhysicsProcess(true);
    }

    public void SetMoveInput(Vector2 input)
    {
        _moveInput = input.LengthSquared() > 1f ? input.Normalized() : input;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        if (!IsAlive)
        {
            Velocity = Vector2.Zero;
            return;
        }

        if (_invulnTimer > 0f)
        {
            _invulnTimer -= dt;
        }

        if (_invulnTimer <= 0f && _overlappingEnemies.Count > 0)
        {
            ProcessContactDamage();
        }

        Vector2 input = _moveInput;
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

    public void TakeDamage(float amount)
    {
        if (!IsAlive || _invulnTimer > 0f)
        {
            return;
        }

        _invulnTimer = DamageCooldown;
        _hitFlashTimer = 0.14f;
        if (_outerFrame != null)
        {
            _outerFrame.Color = HitFrameColor;
        }

        _health?.TakeDamage(amount);
    }

    private void ProcessContactDamage()
    {
        for (int i = _overlappingEnemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = _overlappingEnemies[i];
            if (!IsInstanceValid(enemy) || !enemy.IsAlive)
            {
                _overlappingEnemies.RemoveAt(i);
                continue;
            }

            TakeDamage(enemy.ContactDamage);
            return;
        }
    }

    private void OnHurtboxAreaEntered(Area2D area)
    {
        if (area is Enemy enemy && !_overlappingEnemies.Contains(enemy))
        {
            _overlappingEnemies.Add(enemy);
        }
    }

    private void OnHurtboxAreaExited(Area2D area)
    {
        if (area is Enemy enemy)
        {
            _overlappingEnemies.Remove(enemy);
        }
    }

    private void OnHealthDied()
    {
        Visible = false;
        _weaponController?.SetPhysicsProcess(false);
        PlayerDied?.Invoke();
    }

    private void UpdateVisuals(float dt, Vector2 velocity)
    {
        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= dt;
            if (_hitFlashTimer <= 0f && _outerFrame != null)
            {
                _outerFrame.Color = NormalFrameColor;
            }
        }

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
