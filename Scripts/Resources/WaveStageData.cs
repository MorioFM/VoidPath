using Godot;

namespace VoidPath.Resources;

/// <summary>
/// Настройки отдельного временного этапа волны (для кривой сложности забега).
/// </summary>
[GlobalClass]
public partial class WaveStageData : Resource
{
    [Export] public float StartTimeSeconds { get; set; } = 0f;
    [Export] public float SpawnInterval { get; set; } = 1.4f;
    [Export] public int BurstCount { get; set; } = 2;
    [Export] public float HealthMultiplier { get; set; } = 1f;
    [Export] public float SpeedMultiplier { get; set; } = 1f;

    [ExportGroup("Enemy Weights")]
    [Export] public float KamikazeWeight { get; set; } = 1f;
    [Export] public float ShooterWeight { get; set; } = 0f;
    [Export] public float TankWeight { get; set; } = 0f;
    [Export] public float SpawnerWeight { get; set; } = 0f;
}

