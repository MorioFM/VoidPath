using Godot;

namespace VoidPath.Resources;

/// <summary>
/// Ресурс данных врага (данные отдельно от логики).
/// </summary>
[GlobalClass]
public partial class EnemyData : Resource
{
    [Export] public string Id { get; set; } = "kamikaze_drone";
    [Export] public string DisplayName { get; set; } = "Дрон-камикадзе";
    [Export] public float MaxHealth { get; set; } = 30f;
    [Export] public float MoveSpeed { get; set; } = 185f;
    [Export] public float ContactDamage { get; set; } = 12f;
    [Export] public float SeparationRadius { get; set; } = 44f;
    [Export] public float SeparationStrength { get; set; } = 220f;
    [Export] public int XpValue { get; set; } = 1;
    [Export] public Color BodyColor { get; set; } = new(1f, 0.22f, 0.45f, 1f);
    [Export] public float VisualScale { get; set; } = 1f;
}

