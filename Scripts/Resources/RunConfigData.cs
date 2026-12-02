using System;
using Godot;

namespace VoidPath.Resources;

/// <summary>
/// Конфигурация забега: длительность, кривая волн, элитные враги и финальный босс.
/// </summary>
[GlobalClass]
public partial class RunConfigData : Resource
{
    [Export] public float RunDurationSeconds { get; set; } = 900f; // 15 минут
    [Export] public float MidBossTimeSeconds { get; set; } = 450f; // 7:30
    [Export] public float[] EliteSpawnTimes { get; set; } = { 180f, 450f, 690f };
    [Export] public int MaxActiveEnemies { get; set; } = 250;

    [ExportGroup("Enemies")]
    [Export] public EnemyData? KamikazeEnemy { get; set; }
    [Export] public EnemyData? ShooterEnemy { get; set; }
    [Export] public EnemyData? TankEnemy { get; set; }
    [Export] public EnemyData? SpawnerEnemy { get; set; }
    [Export] public EnemyData? EliteEnemy { get; set; }
    [Export] public EnemyData? BossEnemy { get; set; }

    [ExportGroup("Wave Stages")]
    [Export] public WaveStageData[] Stages { get; set; } = Array.Empty<WaveStageData>();
}

