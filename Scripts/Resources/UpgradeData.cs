using Godot;

namespace VoidPath.Resources;

public enum UpgradeType
{
    DamagePercent = 0,
    FireRatePercent = 1,
    MoveSpeedPercent = 2,
    MagnetRadiusFlat = 3,
    MaxHealthAndHeal = 4,
    ShieldCapacity = 5,
    WeaponUnlockOrLevel = 6,
    OrbitDrone = 7
}

/// <summary>
/// Ресурс апгрейда внутри забега (данные отдельно от логики).
/// </summary>
[GlobalClass]
public partial class UpgradeData : Resource
{
    [Export] public string Id { get; set; } = "damage_up";
    [Export] public string Title { get; set; } = "Перегрузка плазмы";
    [Export] public string Description { get; set; } = "+20% к урону оружия";
    [Export] public UpgradeType Type { get; set; } = UpgradeType.DamagePercent;
    [Export] public float Value { get; set; } = 0.20f;
    [Export] public float SecondaryValue { get; set; } = 0f;
    [Export] public int MaxStacks { get; set; } = 5;
    [Export] public Color AccentColor { get; set; } = new(0f, 0.94f, 1f, 1f);
    [Export] public WeaponData? TargetWeapon { get; set; }
}

