using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Enemies;
using VoidPath.Managers;
using VoidPath.Resources;

namespace VoidPath.Player;

/// <summary>
/// Корабль игрока: движение, автострельба, энергощит и получение урона через HealthComponent.
/// </summary>
public partial class PlayerShip : CharacterBody2D, IDamageable
{
    [Export] public float MoveSpeed { get; set; } = 430f;
    [Export] public float Acceleration { get; set; } = 2800f;
    [Export] public float Friction { get; set; } = 2200f;
    [Export] public float TurnSpeed { get; set; } = 14f;
    [Export] public float DamageCooldown { get; set; } = 0.45f;
    [Export] public float BaseMaxHealth { get; set; } = 100f;
    [Export] public float ShieldRechargeDelay { get; set; } = 5.5f;
    [Export] public float ShieldRechargeRate { get; set; } = 12f;

    public event Action? PlayerDied;
    public event Action<float>? PlayerDamaged;

    private static readonly Color HitFrameColor = new(1f, 0.25f, 0.45f, 1f);
    private static readonly Color ShieldColor = new(0.3f, 0.82f, 1f, 0.7f);

    private Color _normalFrameColor = new(0f, 0.94f, 1f, 1f);
    private float _currentBaseMaxHealth = 100f;
    private float _currentBaseMoveSpeed = 430f;

    private Node2D? _visualRoot;
    private Polygon2D? _thrusterGlow;
    private Polygon2D? _outerFrame;
    private WeaponController? _weaponController;
    private HealthComponent? _health;
    private Area2D? _hurtbox;

    public PlayerStats Stats { get; } = new();

    private readonly List<Enemy> _overlappingEnemies = new(8);
    private Vector2 _moveInput;
    private float _thrusterPulseTime;
    private float _invulnTimer;
    private float _hitFlashTimer;
    private float _shieldRechargeTimer;
    private bool _hadShieldVisual;

    public bool IsAlive => _health != null && _health.IsAlive;
    public float CurrentHealth => _health?.CurrentHealth ?? 0f;
    public float MaxHealth => _health?.MaxHealth ?? BaseMaxHealth;
    public float CurrentShield { get; private set; }
    public float MaxShield => Stats.MaxShield;
    public WeaponController? Weapons => _weaponController;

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
            _health.Reset(BaseMaxHealth);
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
        _weaponController?.Initialize(bulletPool, targetGrid, Stats);
    }

    public void GrantMaxHealth(float extraMax, float healAmount)
    {
        Stats.BonusMaxHealth += extraMax;
        _health?.IncreaseMaxHealth(extraMax, healAmount);
    }

    public void AddShieldCapacity(float extraShield)
    {
        Stats.MaxShield += extraShield;
        CurrentShield = Mathf.Min(Stats.MaxShield, CurrentShield + extraShield);
        QueueRedraw();
    }

    public void ResetShip(ShipData? ship = null, SaveManager? saveManager = null)
    {
        Stats.Reset();
        _currentBaseMaxHealth = ship?.BaseMaxHealth ?? BaseMaxHealth;
        _currentBaseMoveSpeed = ship?.MoveSpeed ?? MoveSpeed;
        _normalFrameColor = ship?.AccentColor ?? new Color(0f, 0.94f, 1f, 1f);

        if (ship != null)
        {
            Stats.DamageMultiplier = ship.DamageMultiplier;
            Stats.FireRateMultiplier = ship.FireRateMultiplier;
            Stats.MagnetRadius = ship.MagnetRadius;
            Stats.MaxShield = ship.StartingShield;

            if (_weaponController != null && ship.StartingWeapon != null)
            {
                _weaponController.PrimaryWeapon = ship.StartingWeapon;
            }
        }

        if (saveManager != null)
        {
            MetaUpgradeData[] metas = saveManager.MetaUpgrades;
            for (int i = 0; i < metas.Length; i++)
            {
                MetaUpgradeData mu = metas[i];
                if (mu == null)
                {
                    continue;
                }

                int lvl = saveManager.GetMetaUpgradeLevel(mu.Id);
                if (lvl <= 0)
                {
                    continue;
                }

                float bonus = lvl * mu.ValuePerLevel;
                switch (mu.StatType)
                {
                    case MetaStatType.MaxHealthFlat:
                        _currentBaseMaxHealth += bonus;
                        break;
                    case MetaStatType.DamagePercent:
                        Stats.DamageMultiplier += bonus;
                        break;
                    case MetaStatType.FireRatePercent:
                        Stats.FireRateMultiplier += bonus;
                        break;
                    case MetaStatType.MoveSpeedPercent:
                        Stats.MoveSpeedMultiplier += bonus;
                        break;
                    case MetaStatType.MagnetFlat:
                        Stats.MagnetRadius += bonus;
                        break;
                    case MetaStatType.StartingShieldFlat:
                        Stats.MaxShield += bonus;
                        break;
                }
            }
        }

        CurrentShield = Stats.MaxShield;
        _shieldRechargeTimer = 0f;
        _overlappingEnemies.Clear();
        _invulnTimer = 0f;
        _hitFlashTimer = 0f;
        Velocity = Vector2.Zero;
        Visible = true;
        _health?.Reset(_currentBaseMaxHealth);
        _weaponController?.ResetWeapons();
        _weaponController?.ResetCooldown();

        if (_outerFrame != null)
        {
            _outerFrame.Color = _normalFrameColor;
        }

        _weaponController?.SetPhysicsProcess(true);
        QueueRedraw();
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

        UpdateShieldRecharge(dt);

        if (_invulnTimer <= 0f && _overlappingEnemies.Count > 0)
        {
            ProcessContactDamage();
        }

        Vector2 input = _moveInput;
        if (input == Vector2.Zero)
        {
            input = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        }

        float effectiveMoveSpeed = _currentBaseMoveSpeed * Stats.MoveSpeedMultiplier;
        Vector2 velocity = Velocity;
        if (input.LengthSquared() > 0.0001f)
        {
            Vector2 targetVelocity = input * effectiveMoveSpeed;
            velocity = velocity.MoveToward(targetVelocity, Acceleration * dt);
        }
        else
        {
            velocity = velocity.MoveToward(Vector2.Zero, Friction * dt);
        }

        Velocity = velocity;
        MoveAndSlide();

        UpdateVisuals(dt, velocity, effectiveMoveSpeed);
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive || _invulnTimer > 0f || amount <= 0f)
        {
            return;
        }

        _invulnTimer = DamageCooldown;
        _shieldRechargeTimer = ShieldRechargeDelay;
        _hitFlashTimer = 0.14f;
        if (_outerFrame != null)
        {
            _outerFrame.Color = HitFrameColor;
        }

        float remaining = amount;
        if (CurrentShield > 0f)
        {
            float absorbed = Mathf.Min(CurrentShield, remaining);
            CurrentShield -= absorbed;
            remaining -= absorbed;
            QueueRedraw();
        }

        if (remaining > 0f)
        {
            _health?.TakeDamage(remaining);
        }

        PlayerDamaged?.Invoke(amount);
    }

    private void UpdateShieldRecharge(float dt)
    {
        if (Stats.MaxShield <= 0f)
        {
            return;
        }

        if (_shieldRechargeTimer > 0f)
        {
            _shieldRechargeTimer -= dt;
            return;
        }

        if (CurrentShield < Stats.MaxShield)
        {
            CurrentShield = Mathf.Min(Stats.MaxShield, CurrentShield + ShieldRechargeRate * dt);
            QueueRedraw();
        }
        else if (!_hadShieldVisual)
        {
            QueueRedraw();
        }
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

    public override void _Draw()
    {
        bool showShield = CurrentShield > 0.5f && Stats.MaxShield > 0f;
        _hadShieldVisual = showShield;
        if (!showShield)
        {
            return;
        }

        float ratio = Mathf.Clamp(CurrentShield / Stats.MaxShield, 0.25f, 1f);
        Color ring = new(ShieldColor.R, ShieldColor.G, ShieldColor.B, 0.25f + 0.55f * ratio);
        DrawCircle(Vector2.Zero, 28f, new Color(ShieldColor.R, ShieldColor.G, ShieldColor.B, 0.08f));
        DrawArc(Vector2.Zero, 28f, 0f, Mathf.Tau, 36, ring, 2.5f, true);
    }

    private void UpdateVisuals(float dt, Vector2 velocity, float effectiveMoveSpeed)
    {
        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= dt;
            if (_hitFlashTimer <= 0f && _outerFrame != null)
            {
                _outerFrame.Color = _normalFrameColor;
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

            float speedRatio = Mathf.Clamp(Mathf.Sqrt(speedSq) / Mathf.Max(1f, effectiveMoveSpeed), 0f, 1f);
            float pulse = 0.88f + 0.12f * Mathf.Sin(_thrusterPulseTime);
            float lengthScale = Mathf.Lerp(0.35f, 1.15f, speedRatio) * pulse;
            float widthScale = Mathf.Lerp(0.6f, 1.0f, speedRatio);
            _thrusterGlow.Scale = new Vector2(lengthScale, widthScale);
        }
    }
}
