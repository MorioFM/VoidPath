using Godot;
using VoidPath.Resources;

namespace VoidPath.Enemies;

/// <summary>
/// Спавнер волн врагов вокруг игрока: смешивает все 4 типа врагов (камикадзе, стрелок, танк, спавнер)
/// по мере роста времени забега в зависимости от seed.
/// </summary>
public partial class WaveSpawner : Node
{
    [Export] public EnemyData? InitialEnemy { get; set; }
    [Export] public EnemyData? ShooterEnemy { get; set; }
    [Export] public EnemyData? TankEnemy { get; set; }
    [Export] public EnemyData? SpawnerEnemy { get; set; }

    [Export] public float BaseSpawnInterval { get; set; } = 1.35f;
    [Export] public float MinSpawnInterval { get; set; } = 0.35f;
    [Export] public int MaxActiveEnemies { get; set; } = 240;
    [Export] public float ExtraSpawnMargin { get; set; } = 110f;

    private readonly RandomNumberGenerator _rng = new();

    private EnemyPool? _enemyPool;
    private Node2D? _player;
    private Viewport? _viewport;

    private float _spawnTimer;
    private float _elapsedTime;
    private bool _spawningEnabled = true;

    public void Initialize(EnemyPool enemyPool, Node2D player, ulong seed)
    {
        _enemyPool = enemyPool;
        _player = player;
        _viewport = GetViewport();
        Reset(seed);
    }

    public void Reset(ulong seed)
    {
        _rng.Seed = seed;
        _elapsedTime = 0f;
        _spawnTimer = 0.6f;
        _spawningEnabled = true;
    }

    public void SetSpawningEnabled(bool enabled)
    {
        _spawningEnabled = enabled;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_spawningEnabled || InitialEnemy == null || _enemyPool == null || _player == null)
        {
            return;
        }

        if (!IsInstanceValid(_player))
        {
            return;
        }

        float dt = (float)delta;
        _elapsedTime += dt;
        _spawnTimer -= dt;

        if (_spawnTimer > 0f)
        {
            return;
        }

        float difficultyFactor = Mathf.Clamp(_elapsedTime / 240f, 0f, 1f);
        float currentInterval = Mathf.Lerp(BaseSpawnInterval, MinSpawnInterval, difficultyFactor);
        _spawnTimer = currentInterval;

        int burstCount = 2 + (int)(_elapsedTime / 28f);
        if (burstCount > 8)
        {
            burstCount = 8;
        }

        SpawnMixedBurst(burstCount);
    }

    private void SpawnMixedBurst(int count)
    {
        int availableSlots = MaxActiveEnemies - _enemyPool!.ActiveCount;
        if (availableSlots <= 0)
        {
            return;
        }

        int toSpawn = Mathf.Min(count, availableSlots);
        float spawnRadius = ComputeSpawnRadius();
        Vector2 playerPos = _player!.GlobalPosition;

        for (int i = 0; i < toSpawn; i++)
        {
            EnemyData data = PickEnemyForCurrentTime();
            float angle = _rng.RandfRange(0f, Mathf.Tau);
            float jitter = _rng.RandfRange(0f, 80f);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (spawnRadius + jitter);
            _enemyPool.Spawn(data, playerPos + offset);
        }
    }

    private EnemyData PickEnemyForCurrentTime()
    {
        float roll = _rng.Randf();

        // Постепенное введение всех 4 типов врагов
        if (_elapsedTime >= 30f && SpawnerEnemy != null && roll < 0.12f)
        {
            return SpawnerEnemy;
        }

        if (_elapsedTime >= 20f && TankEnemy != null && roll < 0.28f)
        {
            return TankEnemy;
        }

        if (_elapsedTime >= 10f && ShooterEnemy != null && roll < 0.52f)
        {
            return ShooterEnemy;
        }

        return InitialEnemy!;
    }

    private float ComputeSpawnRadius()
    {
        if (_viewport != null)
        {
            Vector2 size = _viewport.GetVisibleRect().Size;
            float halfDiag = size.Length() * 0.5f;
            return Mathf.Max(780f, halfDiag + ExtraSpawnMargin);
        }

        return 840f;
    }
}
