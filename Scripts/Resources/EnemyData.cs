using Godot;

namespace VoidPath.Resources;

public enum EnemyBehaviorType
{
    Kamikaze = 0,
    Shooter = 1,
    Tank = 2,
    Spawner = 3,
    Elite = 4,
    Boss = 5
}

/// <summary>
/// Ресурс данных врага (данные отдельно от логики).
/// </summary>
[GlobalClass]
public partial class EnemyData : Resource
{
    [Export] public string Id { get; set; } = "kamikaze_drone";
    [Export] public string DisplayName { get; set; } = "Дрон-камикадзе";
    [Export] public EnemyBehaviorType BehaviorType { get; set; } = EnemyBehaviorType.Kamikaze;
    [Export] public float MaxHealth { get; set; } = 30f;
    [Export] public float MoveSpeed { get; set; } = 185f;
    [Export] public float ContactDamage { get; set; } = 12f;
    [Export] public float SeparationRadius { get; set; } = 44f;
    [Export] public float SeparationStrength { get; set; } = 220f;
    [Export] public int XpValue { get; set; } = 1;
    [Export] public Color BodyColor { get; set; } = new(1f, 0.22f, 0.45f, 1f);
    [Export] public float VisualScale { get; set; } = 1f;

    [ExportGroup("Ranged / Spawner")]
    [Export] public float PreferredRange { get; set; } = 360f;
    [Export] public float ActionCooldown { get; set; } = 2.0f;
    [Export] public float ProjectileSpeed { get; set; } = 420f;
    [Export] public float ProjectileDamage { get; set; } = 10f;
    [Export] public Color ProjectileColor { get; set; } = new(1f, 0.55f, 0.1f, 1f);
    [Export] public EnemyData? SpawnedEnemy { get; set; }
    [Export] public int SpawnCount { get; set; } = 2;
}
