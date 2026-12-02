using Godot;
using VoidPath.Combat;
using VoidPath.Enemies;
using VoidPath.Player;
using VoidPath.UI;
using VoidPath.World;

namespace VoidPath.Core;

/// <summary>
/// Корневой узел арены. Связывает игрока, пулы пуль и врагов, WaveSpawner, камеру и фон.
/// </summary>
public partial class Main : Node2D
{
    private PlayerShip? _player;
    private FloatingJoystick? _joystick;
    private FloatingOrigin? _floatingOrigin;
    private SpaceBackground? _background;
    private BulletPool? _bulletPool;
    private EnemyPool? _enemyPool;
    private WaveSpawner? _waveSpawner;
    private SpatialGrid2D? _targetGrid;
    private FollowCamera? _camera;
    private Label? _hudLabel;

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
        _waveSpawner = GetNodeOrNull<WaveSpawner>("WaveSpawner");
        _targetGrid = GetNodeOrNull<SpatialGrid2D>("SpatialGrid2D");
        _camera = GetNodeOrNull<FollowCamera>("FollowCamera");
        _hudLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudLabel");

        if (_player != null && _bulletPool != null && _targetGrid != null)
        {
            _player.InitializeCombat(_bulletPool, _targetGrid);
        }

        if (_enemyPool != null && _player != null && _targetGrid != null)
        {
            _enemyPool.Initialize(_player, _targetGrid);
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

    private void OnPlayerDied()
    {
        _waveSpawner?.SetSpawningEnabled(false);
        _restartTimer = 1.6f;
        UpdateHudText();
    }

    private void RestartRun()
    {
        _restartTimer = -1f;
        _enemyPool?.ResetPool();
        _bulletPool?.ResetPool();

        if (_player != null)
        {
            _player.GlobalPosition = Vector2.Zero;
            _player.ResetShip();
        }

        if (_camera != null)
        {
            _camera.GlobalPosition = Vector2.Zero;
        }

        _runSeed++;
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
        int enemies = _enemyPool?.ActiveCount ?? 0;
        int enemyTotal = _enemyPool?.TotalCount ?? 0;
        int kills = _enemyPool?.KillCount ?? 0;
        int bullets = _bulletPool?.ActiveCount ?? 0;

        _hudLabel.Text =
            $"HP: {hp}/{maxHp} | Kills: {kills}\n" +
            $"Enemies: {enemies}/{enemyTotal} | Bullets: {bullets} | FPS: {fps}";
    }
}
