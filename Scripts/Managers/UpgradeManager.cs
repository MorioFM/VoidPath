using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Pickups;
using VoidPath.Player;
using VoidPath.Resources;

namespace VoidPath.Managers;

/// <summary>
/// Менеджер прогрессии внутри забега: опыт, уровни, апгрейды, уровни оружия (1–5) и эволюции.
/// </summary>
public partial class UpgradeManager : Node
{
    [Export] public UpgradeData[] AvailableUpgrades { get; set; } = Array.Empty<UpgradeData>();

    public event Action<int, int, int>? XpChanged;
    public event Action<int>? LevelUpTriggered;

    private readonly RandomNumberGenerator _rng = new();
    private readonly Dictionary<string, int> _appliedStacks = new(16);
    private readonly List<UpgradeData> _eligibleBuffer = new(16);

    private PlayerShip? _player;
    private XpCrystalPool? _crystalPool;

    public int Level { get; private set; } = 1;
    public int CurrentXp { get; private set; }
    public int XpToNextLevel { get; private set; } = 10;
    public int PendingLevelUps { get; private set; }

    public void Initialize(PlayerShip player, XpCrystalPool crystalPool, ulong seed)
    {
        _player = player;
        _crystalPool = crystalPool;
        Reset(seed);
    }

    public void Reset(ulong seed)
    {
        _rng.Seed = seed ^ 0x9E3779B97F4A7C15UL;
        _appliedStacks.Clear();
        Level = 1;
        CurrentXp = 0;
        XpToNextLevel = CalculateXpRequired(Level);
        PendingLevelUps = 0;
        XpChanged?.Invoke(CurrentXp, XpToNextLevel, Level);
    }

    public void AddXp(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        CurrentXp += amount;
        bool leveledUp = false;

        while (CurrentXp >= XpToNextLevel)
        {
            CurrentXp -= XpToNextLevel;
            Level++;
            XpToNextLevel = CalculateXpRequired(Level);
            PendingLevelUps++;
            leveledUp = true;
        }

        XpChanged?.Invoke(CurrentXp, XpToNextLevel, Level);

        if (leveledUp)
        {
            LevelUpTriggered?.Invoke(Level);
        }
    }

    public int GetStackCount(string upgradeId)
    {
        return _appliedStacks.TryGetValue(upgradeId, out int count) ? count : 0;
    }

    public bool IsWeaponEvolutionReady(WeaponData weapon)
    {
        WeaponController? wc = _player?.Weapons;
        if (wc == null)
        {
            return false;
        }

        int currentLevel = wc.GetWeaponLevel(weapon.Id);
        if (currentLevel < weapon.MaxLevel || wc.IsWeaponEvolved(weapon.Id))
        {
            return false;
        }

        return string.IsNullOrEmpty(weapon.EvolutionPassiveId) || GetStackCount(weapon.EvolutionPassiveId) > 0;
    }

    public int GetWeaponLevel(string weaponId)
    {
        return _player?.Weapons?.GetWeaponLevel(weaponId) ?? 0;
    }

    public void RollChoices(int maxChoices, List<UpgradeData> outChoices)
    {
        outChoices.Clear();
        _eligibleBuffer.Clear();

        for (int i = 0; i < AvailableUpgrades.Length; i++)
        {
            UpgradeData candidate = AvailableUpgrades[i];
            if (candidate == null || !IsUpgradeEligible(candidate))
            {
                continue;
            }

            _eligibleBuffer.Add(candidate);
        }

        for (int i = _eligibleBuffer.Count - 1; i > 0; i--)
        {
            int j = _rng.RandiRange(0, i);
            (_eligibleBuffer[i], _eligibleBuffer[j]) = (_eligibleBuffer[j], _eligibleBuffer[i]);
        }

        int count = Mathf.Min(maxChoices, _eligibleBuffer.Count);
        for (int i = 0; i < count; i++)
        {
            outChoices.Add(_eligibleBuffer[i]);
        }
    }

    private bool IsUpgradeEligible(UpgradeData candidate)
    {
        if (candidate.Type == UpgradeType.WeaponUnlockOrLevel)
        {
            WeaponData? weapon = candidate.TargetWeapon;
            if (weapon == null || _player?.Weapons == null)
            {
                return false;
            }

            int level = _player.Weapons.GetWeaponLevel(weapon.Id);
            if (_player.Weapons.IsWeaponEvolved(weapon.Id))
            {
                return false;
            }

            if (level < weapon.MaxLevel)
            {
                return true;
            }

            // На 5-м уровне оружие появляется в выборе только при наличии нужного пассивного апгрейда для эволюции
            return IsWeaponEvolutionReady(weapon);
        }

        int stacks = GetStackCount(candidate.Id);
        return candidate.MaxStacks <= 0 || stacks < candidate.MaxStacks;
    }

    public void ApplyUpgrade(UpgradeData upgrade)
    {
        if (_player == null)
        {
            return;
        }

        if (upgrade.Type == UpgradeType.WeaponUnlockOrLevel && upgrade.TargetWeapon != null)
        {
            _player.Weapons?.GrantOrUpgradeWeapon(upgrade.TargetWeapon);
        }
        else
        {
            int current = GetStackCount(upgrade.Id);
            _appliedStacks[upgrade.Id] = current + 1;

            switch (upgrade.Type)
            {
                case UpgradeType.DamagePercent:
                    _player.Stats.DamageMultiplier += upgrade.Value;
                    break;

                case UpgradeType.FireRatePercent:
                    _player.Stats.FireRateMultiplier += upgrade.Value;
                    break;

                case UpgradeType.MoveSpeedPercent:
                    _player.Stats.MoveSpeedMultiplier += upgrade.Value;
                    break;

                case UpgradeType.MagnetRadiusFlat:
                    _player.Stats.MagnetRadius += upgrade.Value;
                    _crystalPool?.SetMagnetRadius(_player.Stats.MagnetRadius);
                    break;

                case UpgradeType.MaxHealthAndHeal:
                    _player.GrantMaxHealth(upgrade.Value, upgrade.SecondaryValue);
                    break;

                case UpgradeType.ShieldCapacity:
                    _player.AddShieldCapacity(upgrade.Value);
                    break;
            }
        }

        if (PendingLevelUps > 0)
        {
            PendingLevelUps--;
        }
    }

    private static int CalculateXpRequired(int level)
    {
        int n = Mathf.Max(0, level - 1);
        return 10 + n * 8 + n * n * 2;
    }
}
