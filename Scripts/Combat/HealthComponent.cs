using System;
using Godot;

namespace VoidPath.Combat;

/// <summary>
/// Переиспользуемый компонент здоровья для игрока и врагов.
/// </summary>
[GlobalClass]
public partial class HealthComponent : Node
{
    [Export] public float MaxHealth { get; set; } = 100f;

    public float CurrentHealth { get; private set; }
    public bool IsAlive => CurrentHealth > 0f;

    public event Action<float, float>? HealthChanged;
    public event Action<float>? Damaged;
    public event Action? Died;

    public override void _Ready()
    {
        CurrentHealth = MaxHealth;
    }

    /// <summary>
    /// Сбрасывает здоровье при спавне или переиспользовании объекта из пула.
    /// </summary>
    public void Reset(float maxHealth)
    {
        MaxHealth = Mathf.Max(1f, maxHealth);
        CurrentHealth = MaxHealth;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        Damaged?.Invoke(amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (CurrentHealth <= 0f)
        {
            Died?.Invoke();
        }
    }

    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f)
        {
            return;
        }

        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void IncreaseMaxHealth(float extraMax, float healAmount)
    {
        if (extraMax > 0f)
        {
            MaxHealth += extraMax;
        }

        if (IsAlive && healAmount > 0f)
        {
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + healAmount);
        }

        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }
}

