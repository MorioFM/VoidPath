using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using VoidPath.Resources;

namespace VoidPath.Managers;

/// <summary>
/// Менеджер сохранений и мета-прогрессии: Осколки пустоты, корабли, постоянные улучшения.
/// Автосохраняется при паузе приложения (Android) и закрытии окна (ПК).
/// </summary>
public partial class SaveManager : Node
{
    private const string SaveFilePath = "user://voidpath_save.json";

    [Export] public ShipData[] AvailableShips { get; set; } = Array.Empty<ShipData>();
    [Export] public MetaUpgradeData[] MetaUpgrades { get; set; } = Array.Empty<MetaUpgradeData>();

    public event Action? SaveChanged;

    private sealed class SaveDataDto
    {
        public int VoidShards { get; set; }
        public string SelectedShipId { get; set; } = "vanguard";
        public List<string> UnlockedShipIds { get; set; } = new() { "vanguard" };
        public Dictionary<string, int> MetaUpgradeLevels { get; set; } = new();
        public int TotalRuns { get; set; }
        public int TotalKills { get; set; }
        public float BestTimeSeconds { get; set; }
        public int BossDefeatedCount { get; set; }
        public float SoundVolume { get; set; } = 1.0f;
        public bool SoundMuted { get; set; }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private SaveDataDto _data = new();

    public int VoidShards => _data.VoidShards;
    public string SelectedShipId => _data.SelectedShipId;
    public int TotalRuns => _data.TotalRuns;
    public int TotalKills => _data.TotalKills;
    public float BestTimeSeconds => _data.BestTimeSeconds;
    public int BossDefeatedCount => _data.BossDefeatedCount;
    public float SoundVolume
    {
        get => _data.SoundVolume;
        set { _data.SoundVolume = Mathf.Clamp(value, 0f, 1f); Save(); }
    }
    public bool SoundMuted
    {
        get => _data.SoundMuted;
        set { _data.SoundMuted = value; Save(); }
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Load();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationPaused || what == NotificationWMCloseRequest)
        {
            Save();
        }
    }

    public ShipData? GetSelectedShip()
    {
        for (int i = 0; i < AvailableShips.Length; i++)
        {
            if (AvailableShips[i] != null && AvailableShips[i].Id == _data.SelectedShipId)
            {
                return AvailableShips[i];
            }
        }

        return AvailableShips.Length > 0 ? AvailableShips[0] : null;
    }

    public bool IsShipUnlocked(string shipId)
    {
        return _data.UnlockedShipIds.Contains(shipId);
    }

    public bool TryUnlockOrSelectShip(ShipData ship)
    {
        if (ship == null)
        {
            return false;
        }

        if (IsShipUnlocked(ship.Id))
        {
            _data.SelectedShipId = ship.Id;
            Save();
            SaveChanged?.Invoke();
            return true;
        }

        if (_data.VoidShards < ship.UnlockCost)
        {
            return false;
        }

        _data.VoidShards -= ship.UnlockCost;
        _data.UnlockedShipIds.Add(ship.Id);
        _data.SelectedShipId = ship.Id;
        Save();
        SaveChanged?.Invoke();
        return true;
    }

    public int GetMetaUpgradeLevel(string upgradeId)
    {
        return _data.MetaUpgradeLevels.TryGetValue(upgradeId, out int lvl) ? lvl : 0;
    }

    public bool TryBuyMetaUpgrade(MetaUpgradeData upgrade)
    {
        if (upgrade == null)
        {
            return false;
        }

        int current = GetMetaUpgradeLevel(upgrade.Id);
        if (current >= upgrade.MaxLevel)
        {
            return false;
        }

        int cost = upgrade.GetCostForLevel(current);
        if (_data.VoidShards < cost)
        {
            return false;
        }

        _data.VoidShards -= cost;
        _data.MetaUpgradeLevels[upgrade.Id] = current + 1;
        Save();
        SaveChanged?.Invoke();
        return true;
    }

    public float GetShardBonusMultiplier()
    {
        float bonus = 1f;
        for (int i = 0; i < MetaUpgrades.Length; i++)
        {
            MetaUpgradeData mu = MetaUpgrades[i];
            if (mu != null && mu.StatType == MetaStatType.ShardBonusPercent)
            {
                bonus += GetMetaUpgradeLevel(mu.Id) * mu.ValuePerLevel;
            }
        }
        return bonus;
    }

    public int RecordRunResult(bool victory, float elapsedTime, int kills)
    {
        _data.TotalRuns++;
        _data.TotalKills += kills;
        if (elapsedTime > _data.BestTimeSeconds)
        {
            _data.BestTimeSeconds = elapsedTime;
        }

        if (victory)
        {
            _data.BossDefeatedCount++;
        }

        // Расчёт награды «Осколки пустоты» за время, убийства и победу над боссом
        int baseShards = Mathf.FloorToInt(elapsedTime / 18f) + kills / 10 + (victory ? 60 : 0);
        if (kills >= 3 || elapsedTime >= 15f)
        {
            baseShards = Mathf.Max(5, baseShards);
        }

        int earned = Mathf.RoundToInt(baseShards * GetShardBonusMultiplier());
        _data.VoidShards += earned;

        Save();
        SaveChanged?.Invoke();
        return earned;
    }

    public void Save()
    {
        try
        {
            string json = JsonSerializer.Serialize(_data, JsonOptions);
            using Godot.FileAccess? file = Godot.FileAccess.Open(SaveFilePath, Godot.FileAccess.ModeFlags.Write);
            if (file != null)
            {
                file.StoreString(json);
            }
        }
        catch (Exception ex)
        {
            GD.PushWarning($"SaveManager: ошибка сохранения: {ex.Message}");
        }
    }

    public void Load()
    {
        if (!Godot.FileAccess.FileExists(SaveFilePath))
        {
            _data = new SaveDataDto();
            EnsureDefaults();
            return;
        }

        try
        {
            using Godot.FileAccess? file = Godot.FileAccess.Open(SaveFilePath, Godot.FileAccess.ModeFlags.Read);
            if (file == null)
            {
                _data = new SaveDataDto();
                EnsureDefaults();
                return;
            }

            string json = file.GetAsText();
            SaveDataDto? loaded = JsonSerializer.Deserialize<SaveDataDto>(json, JsonOptions);
            _data = loaded ?? new SaveDataDto();
        }
        catch (Exception ex)
        {
            GD.PushWarning($"SaveManager: повреждённый файл сохранения ({ex.Message}), создан новый.");
            _data = new SaveDataDto();
        }

        EnsureDefaults();
    }

    private void EnsureDefaults()
    {
        _data.UnlockedShipIds ??= new List<string>();
        if (!_data.UnlockedShipIds.Contains("vanguard"))
        {
            _data.UnlockedShipIds.Add("vanguard");
        }

        _data.MetaUpgradeLevels ??= new Dictionary<string, int>();
        if (string.IsNullOrEmpty(_data.SelectedShipId) || !_data.UnlockedShipIds.Contains(_data.SelectedShipId))
        {
            _data.SelectedShipId = "vanguard";
        }
    }
}
