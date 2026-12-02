using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Player;
using VoidPath.Resources;

namespace VoidPath.Combat;

/// <summary>
/// Управляет всеми активными слотами оружия игрока (до 4 видов),
/// их уровнями (1–5) и эволюциями.
/// </summary>
public partial class WeaponController : Node2D
{
    public sealed class WeaponSlot
    {
        public WeaponData Data { get; set; } = null!;
        public int Level { get; set; } = 1;
        public bool IsEvolved { get; set; }
        public float Cooldown { get; set; }
    }

    [Export] public WeaponData? PrimaryWeapon { get; set; }

    public event Action? WeaponFired;

    private const uint PlayerBulletLayer = 4;
    private const uint EnemyMask = 2;
    private const float MuzzleOffset = 24f;

    private readonly List<WeaponSlot> _slots = new(4);

    private BulletPool? _bulletPool;
    private SpatialGrid2D? _targetGrid;
    private PlayerStats? _stats;
    private OrbitalBladesController? _orbitalController;

    public IReadOnlyList<WeaponSlot> Slots => _slots;

    public override void _Ready()
    {
        _orbitalController = GetNodeOrNull<OrbitalBladesController>("OrbitalBladesController");
        if (PrimaryWeapon != null)
        {
            GrantOrUpgradeWeapon(PrimaryWeapon);
        }
    }

    public void Initialize(BulletPool bulletPool, SpatialGrid2D targetGrid, PlayerStats? stats = null)
    {
        _bulletPool = bulletPool;
        _targetGrid = targetGrid;
        _stats = stats;

        SyncOrbitalSlot();
    }

    public void ResetWeapons()
    {
        _slots.Clear();
        _orbitalController?.ResetController();

        if (PrimaryWeapon != null)
        {
            GrantOrUpgradeWeapon(PrimaryWeapon);
        }
    }

    public void ResetCooldown()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].Cooldown = 0f;
        }
    }

    public int GetWeaponLevel(string weaponId)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Data.Id == weaponId)
            {
                return _slots[i].Level;
            }
        }
        return 0;
    }

    public bool IsWeaponEvolved(string weaponId)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Data.Id == weaponId)
            {
                return _slots[i].IsEvolved;
            }
        }
        return false;
    }

    public void GrantOrUpgradeWeapon(WeaponData data)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            WeaponSlot existing = _slots[i];
            if (existing.Data.Id == data.Id)
            {
                if (existing.Level < data.MaxLevel)
                {
                    existing.Level++;
                }
                else
                {
                    existing.IsEvolved = true;
                }

                if (data.FireMode == WeaponFireMode.OrbitalBlades)
                {
                    _orbitalController?.Configure(data, existing.Level, existing.IsEvolved, _stats);
                }
                return;
            }
        }

        WeaponSlot newSlot = new()
        {
            Data = data,
            Level = 1,
            IsEvolved = false,
            Cooldown = 0f
        };
        _slots.Add(newSlot);

        if (data.FireMode == WeaponFireMode.OrbitalBlades)
        {
            _orbitalController?.Configure(data, 1, false, _stats);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_bulletPool == null || _targetGrid == null)
        {
            return;
        }

        float dt = (float)delta;
        float globalFireRateMult = _stats != null ? Mathf.Max(0.1f, _stats.FireRateMultiplier) : 1f;

        for (int i = 0; i < _slots.Count; i++)
        {
            WeaponSlot slot = _slots[i];
            if (slot.Data.FireMode == WeaponFireMode.OrbitalBlades)
            {
                continue;
            }

            if (slot.Cooldown > 0f)
            {
                slot.Cooldown -= dt;
            }

            if (slot.Cooldown > 0f)
            {
                continue;
            }

            Node2D? target = _targetGrid.FindNearest(GlobalPosition, slot.Data.Range);
            if (target == null)
            {
                slot.Cooldown = 0f;
                continue;
            }

            Vector2 toTarget = target.GlobalPosition - GlobalPosition;
            Vector2 baseDir = toTarget.LengthSquared() > 0.0001f ? toTarget.Normalized() : Vector2.Right;

            FireSlot(slot, baseDir, target);

            float levelFireBonus = 1f + (slot.Level - 1) * slot.Data.FireRateBonusPerLevel;
            float evolvedMult = slot.IsEvolved ? slot.Data.EvolvedFireRateMultiplier : 1f;
            slot.Cooldown = slot.Data.FireInterval / (globalFireRateMult * levelFireBonus * evolvedMult);
        }
    }

    private void FireSlot(WeaponSlot slot, Vector2 baseDir, Node2D initialTarget)
    {
        WeaponData w = slot.Data;
        int level = slot.Level;
        bool evolved = slot.IsEvolved;

        float damageMult = _stats?.DamageMultiplier ?? 1f;
        float baseDamage = w.Damage + (level - 1) * w.DamagePerLevel;
        if (evolved)
        {
            baseDamage *= w.EvolvedDamageMultiplier;
        }
        float finalDamage = baseDamage * damageMult;

        int count = w.ProjectileCount;
        if (level >= 3) count += w.ExtraProjectilesAtLevel3;
        if (level >= 5) count += w.ExtraProjectilesAtLevel5;
        if (evolved) count += w.EvolvedExtraProjectiles;
        count = Mathf.Max(1, count);

        int pierce = w.Pierce + (level >= 4 ? w.ExtraPierceAtLevel4 : 0) + (evolved ? 1 : 0);
        float speed = w.ProjectileSpeed * (evolved ? 1.22f : 1f);
        Color color = evolved ? w.EvolvedColor : w.BulletColor;
        bool isHoming = w.FireMode == WeaponFireMode.HomingMissile;
        float turnRate = w.HomingTurnRate * (evolved ? 1.45f : 1f);

        WeaponFired?.Invoke();

        if (count == 1)
        {
            _bulletPool!.Spawn(
                GlobalPosition + baseDir * MuzzleOffset,
                baseDir,
                speed,
                finalDamage,
                w.ProjectileLifetime,
                pierce,
                color,
                PlayerBulletLayer,
                EnemyMask,
                isHoming,
                turnRate,
                isHoming ? initialTarget : null);
            return;
        }

        float totalSpreadRad = Mathf.DegToRad(w.SpreadAngleDeg * (count - 1));
        float startAngle = -totalSpreadRad * 0.5f;
        float stepAngle = Mathf.DegToRad(w.SpreadAngleDeg);

        for (int i = 0; i < count; i++)
        {
            Vector2 dir = baseDir.Rotated(startAngle + stepAngle * i);
            _bulletPool!.Spawn(
                GlobalPosition + dir * MuzzleOffset,
                dir,
                speed,
                finalDamage,
                w.ProjectileLifetime,
                pierce,
                color,
                PlayerBulletLayer,
                EnemyMask,
                isHoming,
                turnRate,
                isHoming ? initialTarget : null);
        }
    }

    private void SyncOrbitalSlot()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Data.FireMode == WeaponFireMode.OrbitalBlades)
            {
                _orbitalController?.Configure(_slots[i].Data, _slots[i].Level, _slots[i].IsEvolved, _stats);
                return;
            }
        }
        _orbitalController?.Configure(null, 0, false, _stats);
    }
}
