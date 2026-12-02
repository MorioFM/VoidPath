using Godot;

namespace VoidPath.Resources;

public enum WeaponFireMode
{
    TargetedBurst = 0,
    HomingMissile = 1,
    OrbitalBlades = 2
}

/// <summary>
/// Ресурс данных оружия с поддержкой 5 уровней прокачки и эволюции.
/// </summary>
[GlobalClass]
public partial class WeaponData : Resource
{
    [Export] public string Id { get; set; } = "basic_blaster";
    [Export] public string DisplayName { get; set; } = "Плазменный бластер";
    [Export] public WeaponFireMode FireMode { get; set; } = WeaponFireMode.TargetedBurst;

    [ExportGroup("Base Stats")]
    [Export] public float Damage { get; set; } = 15f;
    [Export] public float FireInterval { get; set; } = 0.25f;
    [Export] public float ProjectileSpeed { get; set; } = 980f;
    [Export] public float ProjectileLifetime { get; set; } = 1.25f;
    [Export] public float Range { get; set; } = 640f;
    [Export] public int ProjectileCount { get; set; } = 1;
    [Export] public float SpreadAngleDeg { get; set; } = 8f;
    [Export] public int Pierce { get; set; } = 1;
    [Export] public Color BulletColor { get; set; } = new(0f, 0.94f, 1f, 1f);

    [ExportGroup("Homing & Orbital")]
    [Export] public float HomingTurnRate { get; set; } = 5.5f;
    [Export] public float OrbitRadius { get; set; } = 98f;
    [Export] public float OrbitSpeed { get; set; } = 3.4f;

    [ExportGroup("Leveling (1-5) & Evolution")]
    [Export] public int MaxLevel { get; set; } = 5;
    [Export] public float DamagePerLevel { get; set; } = 4f;
    [Export] public float FireRateBonusPerLevel { get; set; } = 0.08f;
    [Export] public int ExtraProjectilesAtLevel3 { get; set; } = 1;
    [Export] public int ExtraProjectilesAtLevel5 { get; set; } = 1;
    [Export] public int ExtraPierceAtLevel4 { get; set; } = 1;

    [Export] public string EvolutionPassiveId { get; set; } = "firerate_up";
    [Export] public string EvolvedName { get; set; } = "Гипербластер";
    [Export] public Color EvolvedColor { get; set; } = new(1f, 0.85f, 0.35f, 1f);
    [Export] public float EvolvedDamageMultiplier { get; set; } = 1.6f;
    [Export] public float EvolvedFireRateMultiplier { get; set; } = 1.45f;
    [Export] public int EvolvedExtraProjectiles { get; set; } = 2;
}
