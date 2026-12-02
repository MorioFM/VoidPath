using System;
using Godot;
using VoidPath.Resources;

namespace VoidPath.Enemies;

/// <summary>
/// Спавнер волн врагов вокруг игрока по кривой сложности RunConfigData и seed забега.
/// </summary>
public partial class WaveSpawner : Node
{
    [Export] public RunConfigData? RunConfig { get; set; }
    [Export] public float ExtraSpawnMargin { get; set; } = 110f;

    public event Action<string>? EliteSpawned;
    public event Action<string>? BossSpawned;

    private readonly RandomNumberGenerator _rng = new();

    private EnemyPool? _enemyPool;
    private Node2D? _player;
    private Viewport? _viewport;

    private float _spawnTimer;
    private float _elapsedTime;
    private int _nextEliteIndex;
    private bool _spawningEnabled = true;
    private bool _bossMode;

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
        _nextEliteIndex = 0;
        _spawningEnabled = true;
        _bossMode = false;
    }

    public void SetSpawningEnabled(bool enabled)
    {
        _spawningEnabled = enabled;
    }

    public void SetBossMode(bool bossMode)
    {
        _bossMode = bossMode;
    }

    public void SpawnBoss()
    {
        if (RunConfig?.BossEnemy == null || _enemyPool == null || _player == null)
        {
            return;
        }

        _bossMode = true;
        WaveStageData? stage = GetCurrentStage();
        float hpMult = stage != null ? Mathf.Max(1f, stage.HealthMultiplier * 0.6f) : 1f;

        Vector2 pos = GetOffscreenPosition();
        _enemyPool.Spawn(RunConfig.BossEnemy, pos, hpMult, 1f);
        BossSpawned?.Invoke(RunConfig.BossEnemy.DisplayName);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_spawningEnabled || RunConfig == null || _enemyPool == null || _player == null)
        {
            return;
        }

        if (!IsInstanceValid(_player))
        {
            return;
        }

        float dt = (float)delta;
        _elapsedTime += dt;

        WaveStageData? stage = GetCurrentStage();
        float hpMult = stage?.HealthMultiplier ?? 1f;
        float speedMult = stage?.SpeedMultiplier ?? 1f;

        // Проверка запланированных элитных врагов (в середине и по ходу забега)
        if (!_bossMode && RunConfig.EliteEnemy != null && RunConfig.EliteSpawnTimes != null)
        {
            while (_nextEliteIndex < RunConfig.EliteSpawnTimes.Length
                && _elapsedTime >= RunConfig.EliteSpawnTimes[_nextEliteIndex])
            {
                _nextEliteIndex++;
                _enemyPool.Spawn(RunConfig.EliteEnemy, GetOffscreenPosition(), hpMult, speedMult);
                EliteSpawned?.Invoke(RunConfig.EliteEnemy.DisplayName);
            }
        }

        _spawnTimer -= dt;
        if (_spawnTimer > 0f)
        {
            return;
        }

        if (_bossMode)
        {
            _spawnTimer = 2.8f;
            SpawnMixedBurst(2, stage, hpMult, speedMult);
            return;
        }

        float interval = stage?.SpawnInterval ?? 1.2f;
        int burstCount = stage?.BurstCount ?? 2;
        _spawnTimer = interval;

        SpawnMixedBurst(burstCount, stage, hpMult, speedMult);
    }

    private void SpawnMixedBurst(int count, WaveStageData? stage, float hpMult, float speedMult)
    {
        int maxActive = RunConfig?.MaxActiveEnemies ?? 250;
        int availableSlots = maxActive - _enemyPool!.ActiveCount;
        if (availableSlots <= 0)
        {
            return;
        }

        int toSpawn = Mathf.Min(count, availableSlots);
        float spawnRadius = ComputeSpawnRadius();
        Vector2 playerPos = _player!.GlobalPosition;

        for (int i = 0; i < toSpawn; i++)
        {
            EnemyData? data = PickEnemyWeighted(stage);
            if (data == null)
            {
                continue;
            }

            float angle = _rng.RandfRange(0f, Mathf.Tau);
            float jitter = _rng.RandfRange(0f, 80f);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (spawnRadius + jitter);
            _enemyPool.Spawn(data, playerPos + offset, hpMult, speedMult);
        }
    }

    private WaveStageData? GetCurrentStage()
    {
        WaveStageData[]? stages = RunConfig?.Stages;
        if (stages == null || stages.Length == 0)
        {
            return null;
        }

        WaveStageData current = stages[0];
        for (int i = 1; i < stages.Length; i++)
        {
            if (stages[i] != null && _elapsedTime >= stages[i].StartTimeSeconds)
            {
                current = stages[i];
            }
        }

        return current;
    }

    private EnemyData? PickEnemyWeighted(WaveStageData? stage)
    {
        if (RunConfig == null)
        {
            return null;
        }

        if (stage == null)
        {
            return RunConfig.KamikazeEnemy;
        }

        float wKamikaze = RunConfig.KamikazeEnemy != null ? Mathf.Max(0f, stage.KamikazeWeight) : 0f;
        float wShooter = RunConfig.ShooterEnemy != null ? Mathf.Max(0f, stage.ShooterWeight) : 0f;
        float wTank = RunConfig.TankEnemy != null ? Mathf.Max(0f, stage.TankWeight) : 0f;
        float wSpawner = RunConfig.SpawnerEnemy != null ? Mathf.Max(0f, stage.SpawnerWeight) : 0f;

        float total = wKamikaze + wShooter + wTank + wSpawner;
        if (total <= 0.0001f)
        {
            return RunConfig.KamikazeEnemy;
        }

        float roll = _rng.RandfRange(0f, total);
        if (roll < wKamikaze) return RunConfig.KamikazeEnemy;
        roll -= wKamikaze;
        if (roll < wShooter) return RunConfig.ShooterEnemy;
        roll -= wShooter;
        if (roll < wTank) return RunConfig.TankEnemy;
        return RunConfig.SpawnerEnemy;
    }

    private Vector2 GetOffscreenPosition()
    {
        float radius = ComputeSpawnRadius() + 40f;
        float angle = _rng.RandfRange(0f, Mathf.Tau);
        return _player!.GlobalPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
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
