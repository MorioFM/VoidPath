using Godot;

namespace VoidPath.Resources;

/// <summary>
/// Ресурс данных оружия (данные отдельно от логики).
/// </summary>
[GlobalClass]
public partial class WeaponData : Resource
{
    [Export] public string Id { get; set; } = "basic_blaster";
    [Export] public string DisplayName { get; set; } = "Базовый бластер";
    [Export] public float Damage { get; set; } = 15f;
    [Export] public float FireInterval { get; set; } = 0.25f;
    [Export] public float ProjectileSpeed { get; set; } = 980f;
    [Export] public float ProjectileLifetime { get; set; } = 1.25f;
    [Export] public float Range { get; set; } = 640f;
    [Export] public int ProjectileCount { get; set; } = 1;
    [Export] public float SpreadAngleDeg { get; set; } = 8f;
    [Export] public int Pierce { get; set; } = 1;
    [Export] public Color BulletColor { get; set; } = new(0f, 0.94f, 1f, 1f);
}

