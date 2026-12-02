using System.Collections.Generic;
using System.Text;
using Godot;
using VoidPath.Combat;
using VoidPath.Effects;
using VoidPath.Enemies;
using VoidPath.Managers;
using VoidPath.Pickups;
using VoidPath.Player;
using VoidPath.Resources;
using VoidPath.UI;
using VoidPath.World;

namespace VoidPath.Core;

/// <summary>
/// Корневой узел игры. Управляет переходами между хабом, забегом, паузой, опасностями, эффектами и звуком.
/// </summary>
public partial class Main : Node2D
{
    private static readonly Color EliteBannerColor = new(1f, 0.82f, 0.2f, 1f);
    private static readonly Color BossBannerColor = new(1f, 0.25f, 0.48f, 1f);
    private static readonly Color HazardBannerColor = new(1f, 0.52f, 0.18f, 1f);

    private PlayerShip? _player;
    private FloatingJoystick? _joystick;
    private FloatingOrigin? _floatingOrigin;
    private SpaceBackground? _background;
    private BulletPool? _bulletPool;
    private EnemyPool? _enemyPool;
    private XpCrystalPool? _crystalPool;
    private EffectPool? _effectPool;
    private DamageNumberPool? _damageNumberPool;
    private HazardManager? _hazardManager;
    private WaveSpawner? _waveSpawner;
    private GameManager? _gameManager;
    private SaveManager? _saveManager;
    private AudioManager? _audioManager;
    private UpgradeManager? _upgradeManager;

    private UpgradeMenu? _upgradeMenu;
    private PauseMenu? _pauseMenu;
    private HubMenu? _hubMenu;
    private RunSummaryMenu? _runSummaryMenu;
    private SpatialGrid2D? _targetGrid;
    private FollowCamera? _camera;

    private Control? _hudMargin;
    private ColorRect? _hurtFlashRect;
    private Label? _hudLabel;
    private Label? _timerLabel;
    private Label? _levelLabel;
    private ProgressBar? _xpBar;
    private Control? _bossBox;
    private Label? _bossNameLabel;
    private ProgressBar? _bossBar;
    private Label? _bannerLabel;
    private Button? _pauseButton;

    private readonly List<UpgradeData> _upgradeChoices = new(3);
    private readonly StringBuilder _hudBuilder = new(160);
    private ulong _runSeed = 20261202UL;
    private float _hudTimer;
    private float _bannerTimer;
    private float _hurtFlashAlpha;

    public override void _Ready()
    {
        _player = GetNodeOrNull<PlayerShip>("WorldRoot/PlayerShip");
        _joystick = GetNodeOrNull<FloatingJoystick>("UILayer/FloatingJoystick");
        _floatingOrigin = GetNodeOrNull<FloatingOrigin>("FloatingOrigin");
        _background = GetNodeOrNull<SpaceBackground>("BackgroundLayer/SpaceBackground");
        _bulletPool = GetNodeOrNull<BulletPool>("WorldRoot/BulletPool");
        _enemyPool = GetNodeOrNull<EnemyPool>("WorldRoot/EnemyPool");
        _crystalPool = GetNodeOrNull<XpCrystalPool>("WorldRoot/XpCrystalPool");
        _effectPool = GetNodeOrNull<EffectPool>("WorldRoot/EffectPool");
        _damageNumberPool = GetNodeOrNull<DamageNumberPool>("WorldRoot/DamageNumberPool");
        _hazardManager = GetNodeOrNull<HazardManager>("WorldRoot/HazardManager");
        _waveSpawner = GetNodeOrNull<WaveSpawner>("WaveSpawner");
        _gameManager = GetNodeOrNull<GameManager>("GameManager");
        _saveManager = GetNodeOrNull<SaveManager>("SaveManager");
        _audioManager = GetNodeOrNull<AudioManager>("AudioManager");
        _upgradeManager = GetNodeOrNull<UpgradeManager>("UpgradeManager");

        _upgradeMenu = GetNodeOrNull<UpgradeMenu>("UILayer/SafeAreaContainer/UpgradeMenu");
        _pauseMenu = GetNodeOrNull<PauseMenu>("UILayer/SafeAreaContainer/PauseMenu");
        _hubMenu = GetNodeOrNull<HubMenu>("UILayer/SafeAreaContainer/HubMenu");
        _runSummaryMenu = GetNodeOrNull<RunSummaryMenu>("UILayer/SafeAreaContainer/RunSummaryMenu");
        _targetGrid = GetNodeOrNull<SpatialGrid2D>("SpatialGrid2D");
        _camera = GetNodeOrNull<FollowCamera>("FollowCamera");

        _hurtFlashRect = GetNodeOrNull<ColorRect>("UILayer/HurtFlashRect");
        _hudMargin = GetNodeOrNull<Control>("UILayer/SafeAreaContainer/HudMargin");
        _hudLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudVBox/HudRow/HudLabel");
        _timerLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudVBox/HudRow/TimerLabel");
        _levelLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudVBox/HudRow/LevelLabel");
        _xpBar = GetNodeOrNull<ProgressBar>("UILayer/SafeAreaContainer/HudMargin/HudVBox/XpBar");
        _bossBox = GetNodeOrNull<Control>("UILayer/SafeAreaContainer/HudMargin/HudVBox/BossBox");
        _bossNameLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudVBox/BossBox/BossNameLabel");
        _bossBar = GetNodeOrNull<ProgressBar>("UILayer/SafeAreaContainer/HudMargin/HudVBox/BossBox/BossBar");
        _bannerLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudVBox/BannerLabel");
        _pauseButton = GetNodeOrNull<Button>("UILayer/SafeAreaContainer/HudMargin/HudVBox/HudRow/PauseButton");

        if (_player != null && _bulletPool != null && _targetGrid != null)
        {
            _bulletPool.SetTargetGrid(_targetGrid);
            _player.InitializeCombat(_bulletPool, _targetGrid);
            if (_player.Weapons != null)
            {
                _player.Weapons.WeaponFired += OnWeaponFired;
            }
        }

        if (_enemyPool != null && _player != null && _targetGrid != null)
        {
            _enemyPool.Initialize(_player, _targetGrid, _bulletPool);
            _enemyPool.EnemyDamaged += OnEnemyDamaged;
            _enemyPool.EnemyKilled += OnEnemyKilled;
            _enemyPool.BossHealthChanged += OnBossHealthChanged;
            _enemyPool.BossDefeated += OnBossDefeated;
        }

        if (_crystalPool != null && _player != null)
        {
            _crystalPool.Initialize(_player, _player.Stats.MagnetRadius);
            _crystalPool.XpCollected += OnXpCollected;
        }

        if (_hazardManager != null && _player != null && _targetGrid != null)
        {
            _hazardManager.Initialize(_player, _targetGrid, _runSeed);
            _hazardManager.HazardAlert += OnHazardAlert;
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

        if (_pauseButton != null)
        {
            _pauseButton.Pressed += OnPauseButtonPressed;
        }

        if (_pauseMenu != null)
        {
            _pauseMenu.ResumeRequested += OnResumeRequested;
            _pauseMenu.ToggleSoundRequested += OnToggleSoundRequested;
            _pauseMenu.ExitToHubRequested += EnterHub;
        }

        if (_waveSpawner != null && _enemyPool != null && _player != null)
        {
            _waveSpawner.Initialize(_enemyPool, _player, _runSeed);
            _waveSpawner.EliteSpawned += OnEliteSpawned;
            _waveSpawner.BossSpawned += OnBossSpawned;
        }

        if (_gameManager != null)
        {
            _gameManager.StartRun(_runSeed);
            _gameManager.BossPhaseStarted += OnBossPhaseStarted;
            _gameManager.RunEnded += OnRunEnded;
        }

        if (_saveManager != null)
        {
            _saveManager.SaveChanged += OnSaveChanged;
            _audioManager?.Configure(_saveManager.SoundMuted, _saveManager.SoundVolume);
        }

        if (_hubMenu != null && _saveManager != null)
        {
            _hubMenu.Initialize(_saveManager);
            _hubMenu.StartRunRequested += StartNewRun;
            _hubMenu.ToggleSoundRequested += OnToggleSoundRequested;
        }

        if (_runSummaryMenu != null)
        {
            _runSummaryMenu.ReturnToHubRequested += EnterHub;
            _runSummaryMenu.RetryRequested += StartNewRun;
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
            _player.PlayerDamaged += OnPlayerDamaged;
            _player.PlayerDied += OnPlayerDied;
        }

        EnterHub();
    }

    public override void _ExitTree()
    {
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
            _player.PlayerDamaged -= OnPlayerDamaged;
            _player.PlayerDied -= OnPlayerDied;
            if (_player.Weapons != null && IsInstanceValid(_player.Weapons))
            {
                _player.Weapons.WeaponFired -= OnWeaponFired;
            }
        }

        if (_enemyPool != null && IsInstanceValid(_enemyPool))
        {
            _enemyPool.EnemyDamaged -= OnEnemyDamaged;
            _enemyPool.EnemyKilled -= OnEnemyKilled;
            _enemyPool.BossHealthChanged -= OnBossHealthChanged;
            _enemyPool.BossDefeated -= OnBossDefeated;
        }

        if (_crystalPool != null && IsInstanceValid(_crystalPool))
        {
            _crystalPool.XpCollected -= OnXpCollected;
        }

        if (_hazardManager != null && IsInstanceValid(_hazardManager))
        {
            _hazardManager.HazardAlert -= OnHazardAlert;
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

        if (_pauseButton != null && IsInstanceValid(_pauseButton))
        {
            _pauseButton.Pressed -= OnPauseButtonPressed;
        }

        if (_pauseMenu != null && IsInstanceValid(_pauseMenu))
        {
            _pauseMenu.ResumeRequested -= OnResumeRequested;
            _pauseMenu.ToggleSoundRequested -= OnToggleSoundRequested;
            _pauseMenu.ExitToHubRequested -= EnterHub;
        }

        if (_waveSpawner != null && IsInstanceValid(_waveSpawner))
        {
            _waveSpawner.EliteSpawned -= OnEliteSpawned;
            _waveSpawner.BossSpawned -= OnBossSpawned;
        }

        if (_gameManager != null && IsInstanceValid(_gameManager))
        {
            _gameManager.BossPhaseStarted -= OnBossPhaseStarted;
            _gameManager.RunEnded -= OnRunEnded;
        }

        if (_saveManager != null && IsInstanceValid(_saveManager))
        {
            _saveManager.SaveChanged -= OnSaveChanged;
        }

        if (_hubMenu != null && IsInstanceValid(_hubMenu))
        {
            _hubMenu.StartRunRequested -= StartNewRun;
            _hubMenu.ToggleSoundRequested -= OnToggleSoundRequested;
        }

        if (_runSummaryMenu != null && IsInstanceValid(_runSummaryMenu))
        {
            _runSummaryMenu.ReturnToHubRequested -= EnterHub;
            _runSummaryMenu.RetryRequested -= StartNewRun;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        if (_hurtFlashAlpha > 0f && _hurtFlashRect != null)
        {
            _hurtFlashAlpha = Mathf.Max(0f, _hurtFlashAlpha - dt * 1.4f);
            _hurtFlashRect.Color = new Color(1f, 0.15f, 0.35f, _hurtFlashAlpha);
        }

        if (_bannerTimer > 0f)
        {
            _bannerTimer -= dt;
            if (_bannerTimer <= 0f && _bannerLabel != null)
            {
                _bannerLabel.Visible = false;
            }
        }

        _hudTimer += dt;
        if (_hudTimer >= 0.25f)
        {
            _hudTimer = 0f;
            UpdateHudText();
        }
    }

    private void EnterHub()
    {
        GetTree().Paused = true;
        _joystick?.ResetStick();
        _upgradeMenu?.HideMenu();
        _pauseMenu?.HidePause();
        _runSummaryMenu?.HideSummary();
        _hurtFlashAlpha = 0f;
        if (_hurtFlashRect != null) _hurtFlashRect.Color = new Color(1f, 0.15f, 0.35f, 0f);
        if (_hudMargin != null) _hudMargin.Visible = false;
        if (_bossBox != null) _bossBox.Visible = false;
        if (_bannerLabel != null) _bannerLabel.Visible = false;

        _enemyPool?.ResetPool();
        _bulletPool?.ResetPool();
        _crystalPool?.ResetPool();
        _effectPool?.ResetPool();
        _damageNumberPool?.ResetPool();
        _hazardManager?.Reset(_runSeed);

        ApplyShipPreview();
        _hubMenu?.ShowHub();
    }

    private void StartNewRun()
    {
        _bannerTimer = 0f;
        _hurtFlashAlpha = 0f;
        if (_hurtFlashRect != null) _hurtFlashRect.Color = new Color(1f, 0.15f, 0.35f, 0f);
        if (_bannerLabel != null) _bannerLabel.Visible = false;
        if (_bossBox != null) _bossBox.Visible = false;
        if (_hudMargin != null) _hudMargin.Visible = true;

        _hubMenu?.HideHub();
        _runSummaryMenu?.HideSummary();
        _upgradeMenu?.HideMenu();
        _pauseMenu?.HidePause();

        _enemyPool?.ResetPool();
        _bulletPool?.ResetPool();
        _crystalPool?.ResetPool();
        _effectPool?.ResetPool();
        _damageNumberPool?.ResetPool();

        if (_player != null)
        {
            _player.GlobalPosition = Vector2.Zero;
            _player.ResetShip(_saveManager?.GetSelectedShip(), _saveManager);
            _crystalPool?.SetMagnetRadius(_player.Stats.MagnetRadius);
        }

        if (_camera != null)
        {
            _camera.GlobalPosition = Vector2.Zero;
        }

        _runSeed = Time.GetTicksUsec() ^ (_runSeed * 1664525UL + 1013904223UL);
        _upgradeManager?.Reset(_runSeed);
        _waveSpawner?.Reset(_runSeed);
        _hazardManager?.Reset(_runSeed);
        _gameManager?.StartRun(_runSeed);

        _joystick?.ResetStick();
        GetTree().Paused = false;
        UpdateHudText();
    }

    private void OnPauseButtonPressed()
    {
        if (GetTree().Paused || (_hubMenu != null && _hubMenu.Visible))
        {
            return;
        }

        _joystick?.ResetStick();
        GetTree().Paused = true;
        _pauseMenu?.ShowPause(_saveManager?.SoundMuted ?? false);
    }

    private void OnResumeRequested()
    {
        _pauseMenu?.HidePause();
        GetTree().Paused = false;
    }

    private void OnToggleSoundRequested()
    {
        if (_saveManager == null)
        {
            return;
        }

        bool nextMuted = !_saveManager.SoundMuted;
        _saveManager.SoundMuted = nextMuted;
        _audioManager?.Configure(nextMuted, _saveManager.SoundVolume);
        _pauseMenu?.UpdateSoundLabel(nextMuted);
        _hubMenu?.Refresh();
    }

    private void OnSaveChanged()
    {
        if (_hubMenu != null && _hubMenu.Visible)
        {
            ApplyShipPreview();
        }
    }

    private void ApplyShipPreview()
    {
        if (_player == null)
        {
            return;
        }

        _player.GlobalPosition = Vector2.Zero;
        _player.ResetShip(_saveManager?.GetSelectedShip(), _saveManager);
        if (_camera != null)
        {
            _camera.GlobalPosition = Vector2.Zero;
        }
    }

    private void OnWeaponFired()
    {
        _audioManager?.PlayLaser();
    }

    private void OnEnemyDamaged(Vector2 position, float amount, Color color)
    {
        _effectPool?.SpawnHitSpark(position, color);
        _damageNumberPool?.Spawn(position, amount, color);
        _audioManager?.PlayHit();
    }

    private void OnEnemyKilled(EnemyData? data, Vector2 deathPosition)
    {
        int xp = data?.XpValue ?? 1;
        _crystalPool?.Spawn(deathPosition, xp);
        _effectPool?.SpawnDeathBurst(deathPosition, data?.BodyColor ?? Colors.White, data?.VisualScale ?? 1f);
        _audioManager?.PlayExplosion();
    }

    private void OnXpCollected(int amount)
    {
        _audioManager?.PlayPickup();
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
        _audioManager?.PlayLevelUp();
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

    private void OnHazardAlert(string text)
    {
        _audioManager?.PlayAlert();
        ShowBanner(text, HazardBannerColor, 3.0f);
    }

    private void OnEliteSpawned(string eliteName)
    {
        _audioManager?.PlayAlert();
        ShowBanner($"ВНИМАНИЕ: {eliteName.ToUpper()}!", EliteBannerColor, 3.5f);
    }

    private void OnBossPhaseStarted()
    {
        _waveSpawner?.SpawnBoss();
    }

    private void OnBossSpawned(string bossName)
    {
        _audioManager?.PlayAlert();
        ShowBanner($"БОСС: {bossName.ToUpper()}!", BossBannerColor, 4.0f);
        if (_bossBox != null)
        {
            _bossBox.Visible = true;
        }
    }

    private void OnBossHealthChanged(float current, float max, int phase)
    {
        if (_bossBar != null)
        {
            _bossBar.MaxValue = Mathf.Max(1f, max);
            _bossBar.Value = Mathf.Max(0f, current);
        }

        if (_bossNameLabel != null)
        {
            string roman = phase == 3 ? "III" : (phase == 2 ? "II" : "I");
            _bossNameLabel.Text = $"ВЛАДЫКА ПУСТОТЫ — ФАЗА {roman}";
        }
    }

    private void OnBossDefeated()
    {
        if (_bossBox != null)
        {
            _bossBox.Visible = false;
        }

        _gameManager?.NotifyBossDefeated();
    }

    private void OnPlayerDamaged(float amount)
    {
        _audioManager?.PlayHurt();
        _hurtFlashAlpha = 0.28f;
    }

    private void OnPlayerDied()
    {
        _gameManager?.NotifyPlayerDied();
    }

    private void OnRunEnded(bool victory)
    {
        _joystick?.ResetStick();
        GetTree().Paused = true;
        _upgradeMenu?.HideMenu();
        _pauseMenu?.HidePause();
        _waveSpawner?.SetSpawningEnabled(false);
        _hazardManager?.SetEnabled(false);

        float elapsed = _gameManager?.ElapsedTime ?? 0f;
        int kills = _enemyPool?.KillCount ?? 0;
        int level = _upgradeManager?.Level ?? 1;
        int earned = _saveManager?.RecordRunResult(victory, elapsed, kills) ?? 0;
        int total = _saveManager?.VoidShards ?? 0;

        _runSummaryMenu?.ShowSummary(victory, elapsed, kills, level, earned, total);
        UpdateHudText();
    }

    private void ShowBanner(string message, Color color, float duration)
    {
        if (_bannerLabel == null)
        {
            return;
        }

        _bannerLabel.Text = message;
        _bannerLabel.AddThemeColorOverride("font_color", color);
        _bannerLabel.Visible = true;
        _bannerTimer = duration;
    }

    private void UpdateHudText()
    {
        if (_timerLabel != null && _gameManager != null)
        {
            int elapsedSec = Mathf.FloorToInt(_gameManager.ElapsedTime);
            int totalSec = Mathf.FloorToInt(_gameManager.RunDuration);
            _timerLabel.Text = $"{elapsedSec / 60:00}:{elapsedSec % 60:00} / {totalSec / 60:00}:{totalSec % 60:00}";
        }

        if (_hudLabel == null || _player == null)
        {
            return;
        }

        int fps = (int)Engine.GetFramesPerSecond();
        int hp = Mathf.CeilToInt(_player.CurrentHealth);
        int maxHp = Mathf.CeilToInt(_player.MaxHealth);
        int shield = Mathf.CeilToInt(_player.CurrentShield);
        int maxShield = Mathf.CeilToInt(_player.MaxShield);
        int kills = _enemyPool?.KillCount ?? 0;

        _hudBuilder.Clear();
        _hudBuilder.Append("HP: ").Append(hp).Append('/').Append(maxHp);
        if (maxShield > 0)
        {
            _hudBuilder.Append(" | Щит: ").Append(shield).Append('/').Append(maxShield);
        }

        _hudBuilder.Append(" | Kills: ").Append(kills);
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
