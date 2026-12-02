namespace VoidPath.Player;

/// <summary>
/// Модификаторы характеристик корабля в текущем забеге (урон, скорострельность, магнит, щит и т.д.).
/// </summary>
public sealed class PlayerStats
{
    public float DamageMultiplier { get; set; } = 1f;
    public float FireRateMultiplier { get; set; } = 1f;
    public float MoveSpeedMultiplier { get; set; } = 1f;
    public float MagnetRadius { get; set; } = 150f;
    public float BonusMaxHealth { get; set; } = 0f;
    public float MaxShield { get; set; } = 0f;

    public void Reset(float baseMagnetRadius = 150f)
    {
        DamageMultiplier = 1f;
        FireRateMultiplier = 1f;
        MoveSpeedMultiplier = 1f;
        MagnetRadius = baseMagnetRadius;
        BonusMaxHealth = 0f;
        MaxShield = 0f;
    }
}

