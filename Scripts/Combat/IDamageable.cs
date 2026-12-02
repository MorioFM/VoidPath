namespace VoidPath.Combat;

/// <summary>
/// Интерфейс для любых объектов, которые могут получать урон (враги, игрок, препятствия).
/// </summary>
public interface IDamageable
{
    bool IsAlive { get; }
    void TakeDamage(float amount);
}

