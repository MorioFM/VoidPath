using Godot;

namespace VoidPath.Resources;

public enum MetaStatType
{
    MaxHealthFlat = 0,
    DamagePercent = 1,
    FireRatePercent = 2,
    MoveSpeedPercent = 3,
    MagnetFlat = 4,
    StartingShieldFlat = 5,
    ShardBonusPercent = 6
}

/// <summary>
/// Ресурс постоянного улучшения в хабе за Осколки пустоты.
/// </summary>
[GlobalClass]
public partial class MetaUpgradeData : Resource
{
    [Export] public string Id { get; set; } = "meta_hull";
    [Export] public string Title { get; set; } = "Усиление корпуса";
    [Export] public string Description { get; set; } = "+15 к макс. HP за уровень";
    [Export] public MetaStatType StatType { get; set; } = MetaStatType.MaxHealthFlat;
    [Export] public float ValuePerLevel { get; set; } = 15f;
    [Export] public int MaxLevel { get; set; } = 5;
    [Export] public int BaseCost { get; set; } = 15;
    [Export] public int CostStep { get; set; } = 15;
    [Export] public Color AccentColor { get; set; } = new(0f, 0.94f, 1f, 1f);

    public int GetCostForLevel(int currentLevel)
    {
        return BaseCost + currentLevel * CostStep;
    }
}

