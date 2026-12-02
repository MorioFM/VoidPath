using Godot;
using VoidPath.Resources;

namespace VoidPath.Combat;

/// <summary>
/// Автоматически ищет ближайшего врага через SpatialGrid2D и стреляет пулями из BulletPool.
/// </summary>
public partial class WeaponController : Node2D
{
    [Export] public WeaponData? PrimaryWeapon { get; set; }

    // Слой 3 (PlayerBullets = 4), маска 2 (Enemies = 2)
    private const uint PlayerBulletLayer = 4;
    private const uint EnemyMask = 2;
    private const float MuzzleOffset = 24f;

    private BulletPool? _bulletPool;
    private SpatialGrid2D? _targetGrid;
    private float _cooldown;

    public bool HasTarget { get; private set; }

    public void Initialize(BulletPool bulletPool, SpatialGrid2D targetGrid)
    {
        _bulletPool = bulletPool;
        _targetGrid = targetGrid;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (PrimaryWeapon == null || _bulletPool == null || _targetGrid == null)
        {
            HasTarget = false;
            return;
        }

        if (_cooldown > 0f)
        {
            _cooldown -= (float)delta;
        }

        if (_cooldown > 0f)
        {
            return;
        }

        Node2D? target = _targetGrid.FindNearest(GlobalPosition, PrimaryWeapon.Range);
        if (target == null)
        {
            HasTarget = false;
            _cooldown = 0f;
            return;
        }

        HasTarget = true;
        Vector2 toTarget = target.GlobalPosition - GlobalPosition;
        if (toTarget.LengthSquared() < 0.0001f)
        {
            toTarget = Vector2.Right;
        }

        Vector2 baseDir = toTarget.Normalized();
        FirePattern(PrimaryWeapon, baseDir);
        _cooldown = PrimaryWeapon.FireInterval;
    }

    private void FirePattern(WeaponData weapon, Vector2 baseDir)
    {
        int count = Mathf.Max(1, weapon.ProjectileCount);
        if (count == 1)
        {
            _bulletPool!.Spawn(
                GlobalPosition + baseDir * MuzzleOffset,
                baseDir,
                weapon.ProjectileSpeed,
                weapon.Damage,
                weapon.ProjectileLifetime,
                weapon.Pierce,
                weapon.BulletColor,
                PlayerBulletLayer,
                EnemyMask);
            return;
        }

        float totalSpreadRad = Mathf.DegToRad(weapon.SpreadAngleDeg * (count - 1));
        float startAngle = -totalSpreadRad * 0.5f;
        float stepAngle = Mathf.DegToRad(weapon.SpreadAngleDeg);

        for (int i = 0; i < count; i++)
        {
            Vector2 dir = baseDir.Rotated(startAngle + stepAngle * i);
            _bulletPool!.Spawn(
                GlobalPosition + dir * MuzzleOffset,
                dir,
                weapon.ProjectileSpeed,
                weapon.Damage,
                weapon.ProjectileLifetime,
                weapon.Pierce,
                weapon.BulletColor,
                PlayerBulletLayer,
                EnemyMask);
        }
    }
}

