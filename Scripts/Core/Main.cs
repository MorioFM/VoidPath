using System.Collections.Generic;
using System.Text;
using Godot;
using VoidPath.Combat;
using VoidPath.Enemies;
using VoidPath.Managers;
using VoidPath.Pickups;
using VoidPath.Player;
using VoidPath.Resources;
using VoidPath.UI;
using VoidPath.World;

namespace VoidPath.Core;

/// <summary>
/// Корневой узел арены. Связывает игрока, пулы, WaveSpawner, прогрессию, паузу и UI.
/// </summary>
public partial class Main : Node2D
{
    private PlayerShip? _player;
    private FloatingJoystick? _joystick;
    private FloatingOrigin? _floatingOrigin;
    private SpaceBackground? _background;
    private BulletPool? _bulletPool;
    private EnemyPool? _enemyPool;
    private XpCrystalPool? _crystalPool;
    private WaveSpawner? _waveSpawner;
    private UpgradeManager? _upgradeManager;
    private UpgradeMenu? _upgradeMenu;
    private SpatialGrid2D? _targetGrid;
    private FollowCamera? _camera;
    private Label? _hudLabel;
    private Label? _levelLabel;
    private ProgressBar? _xpBar;

    private readonly List<UpgradeData> _upgradeChoices = new(3);
    private readonly StringBuilder _hudBuilder = new(160);
    private ulong _runSeed = 20261202UL;
    private float _hudTimer;
    private float _restartTimer = -1f;

    public override void _Ready()
    {
        _player = GetNodeOrNull<PlayerShip>("WorldRoot/PlayerShip");
        _joystick = GetNodeOrNull<FloatingJoystick>("UILayer/FloatingJoystick");
        _floatingOrigin = GetNodeOrNull<FloatingOrigin>("FloatingOrigin");
        _background = GetNodeOrNull<SpaceBackground>("BackgroundLayer/SpaceBackground");
        _bulletPool = GetNodeOrNull<BulletPool>("WorldRoot/BulletPool");
        _enemyPool = GetNodeOrNull<EnemyPool>("WorldRoot/EnemyPool");
        _crystalPool = GetNodeOrNull<XpCrystalPool>("WorldRoot/XpCrystalPool");
        _waveSpawner = GetNodeOrNull<WaveSpawner>("WaveSpawner");
        _upgradeManager = GetNodeOrNull<UpgradeManager>("UpgradeManager");
        _upgradeMenu = GetNodeOrNull<UpgradeMenu>("UILayer/SafeAreaContainer/UpgradeMenu");
        _targetGrid = GetNodeOrNull<SpatialGrid2D>("SpatialGrid2D");
        _camera = GetNodeOrNull<FollowCamera>("FollowCamera");

        _hudLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudVBox/HudRow/HudLabel");
        _levelLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudVBox/HudRow/LevelLabel");
        _xpBar = GetNodeOrNull<ProgressBar>("UILayer/SafeAreaContainer/HudMargin/HudVBox/XpBar");

        if (_player != null && _bulletPool != null && _targetGrid != null)
        {
            _bulletPool.SetTargetGrid(_targetGrid);
            _player.InitializeCombat(_bulletPool, _targetGrid);
        }

        if (_enemyPool != null && _player != null && _targetGrid != null)
        {
            _enemyPool.Initialize(_player, _targetGrid, _bulletPool);
            _enemyPool.EnemyKilled += OnEnemyKilled;
        }

        if (_crystalPool != null && _player != null)
        {
            _crystalPool.Initialize(_player, _player.Stats.MagnetRadius);
            _crystalPool.XpCollected += OnXpCollected;
        }

        if (_upgradeManager != null && _player != null && _crystalPool != null)
        {
            _upgradeManager.Initialize(_player, _crystalPool, _runSeed);
            _upgradeManager.XpChanged += OnXpChanged;
            _upgradeManager.LevelUpTriggered += OnLevelUpTriggered;
        }

        if (_upgradeMenu != null)
        {
            _upgradeMenu.UpgradeSelected += OnUpgradeSelected;
        }

        if (_waveSpawner != null && _enemyPool != null && _player != null)
        {
            _waveSpawner.Initialize(_enemyPool, _player, _runSeed);
        }

        if (_joystick != null && _player != null)
        {
            _joystick.DirectionChanged += _player.SetMoveInput;
        }

        if (_floatingOrigin != null && _background != null)
        {
            _floatingOrigin.OriginShifted += _background.OnOriginShifted;
        }

        if (_player != null)
        {
            _player.PlayerDied += OnPlayerDied;
        }

        UpdateHudText();
    }

    public override void _ExitTree()
    {
        // Обязательная отписка от всех C#-событий
        if (_joystick != null && IsInstanceValid(_joystick) && _player != null && IsInstanceValid(_player))
        {
            _joystick.DirectionChanged -= _player.SetMoveInput;
        }

        if (_floatingOrigin != null && IsInstanceValid(_floatingOrigin) && _background != null && IsInstanceValid(_background))
        {
            _floatingOrigin.OriginShifted -= _background.OnOriginShifted;
        }

        if (_player != null && IsInstanceValid(_player))
        {
            _player.PlayerDied -= OnPlayerDied;
        }

        if (_enemyPool != null && IsInstanceValid(_enemyPool))
        {
            _enemyPool.EnemyKilled -= OnEnemyKilled;
        }

        if (_crystalPool != null && IsInstanceValid(_crystalPool))
        {
            _crystalPool.XpCollected -= OnXpCollected;
        }

        if (_upgradeManager != null && IsInstanceValid(_upgradeManager))
        {
            _upgradeManager.XpChanged -= OnXpChanged;
            _upgradeManager.LevelUpTriggered -= OnLevelUpTriggered;
        }

        if (_upgradeMenu != null && IsInstanceValid(_upgradeMenu))
        {
            _upgradeMenu.UpgradeSelected -= OnUpgradeSelected;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        if (_restartTimer > 0f)
        {
            _restartTimer -= dt;
            if (_restartTimer <= 0f)
            {
                RestartRun();
            }
        }

        // Обновляем диагностический текст раз в 0.25 с, чтобы не создавать строки каждый кадр
        _hudTimer += dt;
        if (_hudTimer >= 0.25f)
        {
            _hudTimer = 0f;
            UpdateHudText();
        }
    }

    private void OnEnemyKilled(EnemyData? data, Vector2 deathPosition)
    {
        int xp = data?.XpValue ?? 1;
        _crystalPool?.Spawn(deathPosition, xp);
    }

    private void OnXpCollected(int amount)
    {
        _upgradeManager?.AddXp(amount);
    }

    private void OnXpChanged(int currentXp, int xpToNext, int level)
    {
        if (_xpBar != null)
        {
            _xpBar.MaxValue = xpToNext;
            _xpBar.Value = currentXp;
        }

        if (_levelLabel != null)
        {
            _levelLabel.Text = $"УР. {level}";
        }
    }

    private void OnLevelUpTriggered(int level)
    {
        PresentNextUpgradeChoice(level);
    }

    private void PresentNextUpgradeChoice(int level)
    {
        if (_upgradeManager == null || _upgradeMenu == null)
        {
            return;
        }

        _upgradeManager.RollChoices(3, _upgradeChoices);
        if (_upgradeChoices.Count == 0)
        {
            // Все апгрейды уже максимальны — лечим немного и не блокируем игру пустым меню
            _player?.GrantMaxHealth(0f, 15f);
            GetTree().Paused = false;
            return;
        }

        _joystick?.ResetStick();
        GetTree().Paused = true;
        _upgradeMenu.ShowChoices(level, _upgradeChoices, _upgradeManager);
    }

    private void OnUpgradeSelected(UpgradeData chosen)
    {
        if (_upgradeManager == null)
        {
            GetTree().Paused = false;
            return;
        }

        _upgradeManager.ApplyUpgrade(chosen);

        if (_upgradeManager.PendingLevelUps > 0)
        {
            PresentNextUpgradeChoice(_upgradeManager.Level);
        }
        else
        {
            GetTree().Paused = false;
        }

        UpdateHudText();
    }

    private void OnPlayerDied()
    {
        GetTree().Paused = false;
        _upgradeMenu?.HideMenu();
        _waveSpawner?.SetSpawningEnabled(false);
        _restartTimer = 1.6f;
        UpdateHudText();
    }

    private void RestartRun()
    {
        GetTree().Paused = false;
        _restartTimer = -1f;
        _enemyPool?.ResetPool();
        _bulletPool?.ResetPool();
        _crystalPool?.ResetPool();
        _upgradeMenu?.HideMenu();

        if (_player != null)
        {
            _player.GlobalPosition = Vector2.Zero;
            _player.ResetShip();
            _crystalPool?.SetMagnetRadius(_player.Stats.MagnetRadius);
        }

        if (_camera != null)
        {
            _camera.GlobalPosition = Vector2.Zero;
        }

        _runSeed++;
        _upgradeManager?.Reset(_runSeed);
        _waveSpawner?.Reset(_runSeed);
        UpdateHudText();
    }

    private void UpdateHudText()
    {
        if (_hudLabel == null || _player == null)
        {
            return;
        }

        if (!_player.IsAlive)
        {
            _hudLabel.Text = "КОРАБЛЬ УНИЧТОЖЕН — ПЕРЕЗАПУСК...";
            return;
        }

        int fps = (int)Engine.GetFramesPerSecond();
        int hp = Mathf.CeilToInt(_player.CurrentHealth);
        int maxHp = Mathf.CeilToInt(_player.MaxHealth);
        int shield = Mathf.CeilToInt(_player.CurrentShield);
        int maxShield = Mathf.CeilToInt(_player.MaxShield);
        int kills = _enemyPool?.KillCount ?? 0;
        int enemies = _enemyPool?.ActiveCount ?? 0;

        _hudBuilder.Clear();
        _hudBuilder.Append("HP: ").Append(hp).Append('/').Append(maxHp);
        if (maxShield > 0)
        {
            _hudBuilder.Append(" | Щит: ").Append(shield).Append('/').Append(maxShield);
        }

        _hudBuilder.Append(" | Kills: ").Append(kills);
        _hudBuilder.Append(" | Враги: ").Append(enemies);
        _hudBuilder.Append(" | FPS: ").Append(fps).Append('\n');

        WeaponController? wc = _player.Weapons;
        if (wc != null && wc.Slots.Count > 0)
        {
            for (int i = 0; i < wc.Slots.Count; i++)
            {
                if (i > 0)
                {
                    _hudBuilder.Append(" • ");
                }

                WeaponController.WeaponSlot slot = wc.Slots[i];
                if (slot.IsEvolved)
                {
                    _hudBuilder.Append(slot.Data.EvolvedName).Append(" [MAX]");
                }
                else
                {
                    _hudBuilder.Append(slot.Data.DisplayName).Append(" ур.").Append(slot.Level);
                }
            }
        }

        _hudLabel.Text = _hudBuilder.ToString();
    }
}
