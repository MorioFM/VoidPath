using Godot;

namespace VoidPath.Resources;

/// <summary>
/// Ресурс данных игрового корабля (характеристики, стартовое оружие и цена открытия).
/// </summary>
[GlobalClass]
public partial class ShipData : Resource
{
    [Export] public string Id { get; set; } = "vanguard";
    [Export] public string DisplayName { get; set; } = "Авангард";
    [Export] public string Description { get; set; } = "Сбалансированный штурмовой корабль Пустоты.";
    [Export] public int UnlockCost { get; set; } = 0;

    [ExportGroup("Base Stats")]
    [Export] public float BaseMaxHealth { get; set; } = 100f;
    [Export] public float MoveSpeed { get; set; } = 430f;
    [Export] public float DamageMultiplier { get; set; } = 1f;
    [Export] public float FireRateMultiplier { get; set; } = 1f;
    [Export] public float StartingShield { get; set; } = 0f;
    [Export] public float MagnetRadius { get; set; } = 150f;

    [ExportGroup("Loadout & Visual")]
    [Export] public WeaponData? StartingWeapon { get; set; }
    [Export] public Color AccentColor { get; set; } = new(0f, 0.94f, 1f, 1f);
}

