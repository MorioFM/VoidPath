using System.Collections.Generic;
using Godot;
using VoidPath.Core;

namespace VoidPath.Combat;

/// <summary>
/// Пул пуль без аллокаций в бою. Управляет всеми активными пулями из одного цикла _PhysicsProcess.
/// </summary>
public partial class BulletPool : Node2D, IOriginShiftable
{
    [Export] public PackedScene? BulletScene { get; set; }
    [Export] public int InitialPoolSize { get; set; } = 160;

    private readonly Stack<Bullet> _freeStack = new(256);
    private readonly List<Bullet> _activeList = new(256);
    private readonly List<Bullet> _pendingReturn = new(64);

    private SpatialGrid2D? _targetGrid;

    public int ActiveCount => _activeList.Count;
    public int TotalCount => _activeList.Count + _freeStack.Count + _pendingReturn.Count;

    public void SetTargetGrid(SpatialGrid2D targetGrid)
    {
        _targetGrid = targetGrid;
    }

    public override void _Ready()
    {
        if (BulletScene == null)
        {
            GD.PushError("BulletPool: BulletScene не назначена.");
            return;
        }

        for (int i = 0; i < InitialPoolSize; i++)
        {
            CreateNewBullet();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        FlushPendingReturns();

        float dt = (float)delta;
        for (int i = _activeList.Count - 1; i >= 0; i--)
        {
            Bullet bullet = _activeList[i];
            if (!bullet.IsActive)
            {
                continue;
            }

            if (bullet.Step(dt, _targetGrid))
            {
                bullet.DeactivateImmediate();
                RemoveActiveAt(i);
                _freeStack.Push(bullet);
            }
        }
    }

    /// <summary>
    /// Берёт пулю из пула (или досоздаёт при нехватке) и активирует её.
    /// </summary>
    public Bullet? Spawn(
        Vector2 position,
        Vector2 direction,
        float speed,
        float damage,
        float lifetime,
        int pierce,
        Color color,
        uint collisionLayer = 4,
        uint collisionMask = 2,
        bool isHoming = false,
        float homingTurnRate = 0f,
        Node2D? initialTarget = null)
    {
        if (BulletScene == null)
        {
            return null;
        }

        Bullet bullet = _freeStack.Count > 0 ? _freeStack.Pop() : CreateNewBulletForImmediateUse();
        bullet.Activate(
            position, direction, speed, damage, lifetime, pierce, color,
            collisionLayer, collisionMask, isHoming, homingTurnRate, initialTarget);
        _activeList.Add(bullet);
        return bullet;
    }

    /// <summary>
    /// Ставит пулю в очередь на возврат из callback столкновения (безопасно для физического шага Godot).
    /// </summary>
    public void EnqueueReturn(Bullet bullet)
    {
        _pendingReturn.Add(bullet);
    }

    public void ApplyOriginShift(Vector2 shift)
    {
        for (int i = 0; i < _activeList.Count; i++)
        {
            _activeList[i].Position -= shift;
        }
    }

    public void ResetPool()
    {
        _pendingReturn.Clear();

        for (int i = _activeList.Count - 1; i >= 0; i--)
        {
            Bullet bullet = _activeList[i];
            bullet.DeactivateImmediate();
            _freeStack.Push(bullet);
        }

        _activeList.Clear();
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
            Bullet bullet = _pendingReturn[i];
            bullet.DeactivateImmediate();

            int idx = _activeList.IndexOf(bullet);
            if (idx >= 0)
            {
                RemoveActiveAt(idx);
            }

            _freeStack.Push(bullet);
        }

        _pendingReturn.Clear();
    }

    private void RemoveActiveAt(int index)
    {
        int last = _activeList.Count - 1;
        if (index != last)
        {
            _activeList[index] = _activeList[last];
        }
        _activeList.RemoveAt(last);
    }

    private Bullet CreateNewBullet()
    {
        Bullet bullet = BulletScene!.Instantiate<Bullet>();
        bullet.Initialize(this);
        AddChild(bullet);
        _freeStack.Push(bullet);
        return bullet;
    }

    private Bullet CreateNewBulletForImmediateUse()
    {
        Bullet bullet = BulletScene!.Instantiate<Bullet>();
        bullet.Initialize(this);
        AddChild(bullet);
        return bullet;
    }
}

