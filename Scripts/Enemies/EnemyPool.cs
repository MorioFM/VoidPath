using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Core;
using VoidPath.Resources;

namespace VoidPath.Enemies;

/// <summary>
/// Пул врагов без аллокаций: пакетно обновляет всех активных врагов и заполняет SpatialGrid2D.
/// </summary>
public partial class EnemyPool : Node2D, IOriginShiftable
{
    [Export] public PackedScene? EnemyScene { get; set; }
    [Export] public int InitialPoolSize { get; set; } = 140;
    [Export] public int HardPoolCap { get; set; } = 320;
    [Export] public float DespawnDistance { get; set; } = 1450f;
    [Export] public float WrapRadius { get; set; } = 860f;

    public event Action<EnemyData?, Vector2>? EnemyKilled;
    public event Action<Vector2, float, Color>? EnemyDamaged;
    public event Action<float, float, int>? BossHealthChanged;
    public event Action? BossDefeated;

    private readonly Stack<Enemy> _freeStack = new(320);
    private readonly List<Enemy> _activeList = new(320);
    private readonly List<Enemy> _pendingReturn = new(64);
    private readonly List<Node2D> _neighborBuffer = new(32);
    private readonly RandomNumberGenerator _rng = new();

    private Node2D? _player;
    private SpatialGrid2D? _grid;

    public BulletPool? BulletPool { get; private set; }
    public int ActiveCount => _activeList.Count;
    public int TotalCount => _activeList.Count + _freeStack.Count + _pendingReturn.Count;
    public int KillCount { get; private set; }

    public override void _Ready()
    {
        _rng.Seed = 1337UL;

        if (EnemyScene == null)
        {
            GD.PushError("EnemyPool: EnemyScene не назначена.");
            return;
        }

        for (int i = 0; i < InitialPoolSize; i++)
        {
            CreateNewEnemy();
        }
    }

    public void Initialize(Node2D player, SpatialGrid2D grid, BulletPool? bulletPool = null)
    {
        _player = player;
        _grid = grid;
        BulletPool = bulletPool;
    }

    public override void _PhysicsProcess(double delta)
    {
        FlushPendingReturns();

        if (_player == null || _grid == null || !IsInstanceValid(_player))
        {
            return;
        }

        _grid.Clear();
        int activeCount = _activeList.Count;
        for (int i = 0; i < activeCount; i++)
        {
            Enemy enemy = _activeList[i];
            if (enemy.IsAlive)
            {
                _grid.Insert(enemy);
            }
        }

        float dt = (float)delta;
        Vector2 playerPos = _player.GlobalPosition;
        float despawnDistSq = DespawnDistance * DespawnDistance;

        for (int i = 0; i < activeCount; i++)
        {
            Enemy enemy = _activeList[i];
            if (enemy.IsAlive)
            {
                enemy.Step(dt, playerPos, _grid, _neighborBuffer, despawnDistSq, WrapRadius, _rng);
            }
        }
    }

    public Enemy? Spawn(
        EnemyData data,
        Vector2 position,
        float healthMultiplier = 1f,
        float speedMultiplier = 1f)
    {
        if (EnemyScene == null || _activeList.Count >= HardPoolCap)
        {
            return null;
        }

        Enemy enemy = _freeStack.Count > 0 ? _freeStack.Pop() : CreateNewEnemyForImmediateUse();
        float strafeSign = _rng.Randf() < 0.5f ? -1f : 1f;
        enemy.Activate(data, position, strafeSign, healthMultiplier, speedMultiplier);
        _activeList.Add(enemy);
        return enemy;
    }

    public void NotifyBossHealthChanged(float current, float max, int phase)
    {
        BossHealthChanged?.Invoke(current, max, phase);
    }

    public void NotifyEnemyDamaged(Vector2 position, float amount, Color color)
    {
        EnemyDamaged?.Invoke(position, amount, color);
    }

    public void NotifyEnemyDied(Enemy enemy, EnemyData? data, Vector2 deathPosition)
    {
        KillCount++;
        _pendingReturn.Add(enemy);
        EnemyKilled?.Invoke(data, deathPosition);

        if (data?.BehaviorType == EnemyBehaviorType.Boss)
        {
            BossDefeated?.Invoke();
        }
    }

    public void ResetPool()
    {
        KillCount = 0;
        _pendingReturn.Clear();

        for (int i = _activeList.Count - 1; i >= 0; i--)
        {
            Enemy enemy = _activeList[i];
            enemy.DeactivateImmediate();
            _freeStack.Push(enemy);
        }

        _activeList.Clear();
        _grid?.Clear();
    }

    public void ApplyOriginShift(Vector2 shift)
    {
        for (int i = 0; i < _activeList.Count; i++)
        {
            _activeList[i].Position -= shift;
        }
    }

    private void FlushPendingReturns()
    {
        int count = _pendingReturn.Count;
        if (count == 0)
        {
            return;
        }

        for (int i = 0; i < count; i++)
        {
            Enemy enemy = _pendingReturn[i];
            enemy.DeactivateImmediate();

            int idx = _activeList.IndexOf(enemy);
            if (idx >= 0)
            {
                int last = _activeList.Count - 1;
                if (idx != last)
                {
                    _activeList[idx] = _activeList[last];
                }
                _activeList.RemoveAt(last);
            }

            _freeStack.Push(enemy);
        }

        _pendingReturn.Clear();
    }

    private Enemy CreateNewEnemy()
    {
        Enemy enemy = EnemyScene!.Instantiate<Enemy>();
        enemy.Initialize(this);
        AddChild(enemy);
        _freeStack.Push(enemy);
        return enemy;
    }

    private Enemy CreateNewEnemyForImmediateUse()
    {
        Enemy enemy = EnemyScene!.Instantiate<Enemy>();
        enemy.Initialize(this);
        AddChild(enemy);
        return enemy;
    }
}
