using System.Collections.Generic;
using Godot;

namespace VoidPath.Combat;

/// <summary>
/// Пространственная хэш-сетка для быстрого поиска ближайших врагов и соседей
/// без перебора всех объектов и без аллокаций в _PhysicsProcess.
/// </summary>
public partial class SpatialGrid2D : Node
{
    [Export] public float CellSize { get; set; } = 160f;

    private readonly Dictionary<long, List<Node2D>> _cells = new(128);
    private readonly List<long> _activeKeys = new(128);
    private readonly Stack<List<Node2D>> _listPool = new(128);

    private float _invCellSize = 1f / 160f;

    public override void _Ready()
    {
        float safeCellSize = Mathf.Max(32f, CellSize);
        CellSize = safeCellSize;
        _invCellSize = 1f / safeCellSize;

        // Предварительно прогреваем пул списков, чтобы избежать аллокаций во время боя
        for (int i = 0; i < 64; i++)
        {
            _listPool.Push(new List<Node2D>(16));
        }
    }

    public void Clear()
    {
        for (int i = 0; i < _activeKeys.Count; i++)
        {
            long key = _activeKeys[i];
            if (_cells.TryGetValue(key, out List<Node2D>? list))
            {
                list.Clear();
                _listPool.Push(list);
            }
        }

        _cells.Clear();
        _activeKeys.Clear();
    }

    public void Insert(Node2D target)
    {
        Vector2 pos = target.GlobalPosition;
        int cx = Mathf.FloorToInt(pos.X * _invCellSize);
        int cy = Mathf.FloorToInt(pos.Y * _invCellSize);
        long key = PackKey(cx, cy);

        if (!_cells.TryGetValue(key, out List<Node2D>? list))
        {
            list = _listPool.Count > 0 ? _listPool.Pop() : new List<Node2D>(16);
            _cells.Add(key, list);
            _activeKeys.Add(key);
        }

        list.Add(target);
    }

    /// <summary>
    /// Ищет ближайшую живую цель в радиусе maxRange, проверяя только ячейки сетки вокруг точки.
    /// </summary>
    public Node2D? FindNearest(Vector2 origin, float maxRange)
    {
        int minCx = Mathf.FloorToInt((origin.X - maxRange) * _invCellSize);
        int maxCx = Mathf.FloorToInt((origin.X + maxRange) * _invCellSize);
        int minCy = Mathf.FloorToInt((origin.Y - maxRange) * _invCellSize);
        int maxCy = Mathf.FloorToInt((origin.Y + maxRange) * _invCellSize);

        float bestDistSq = maxRange * maxRange;
        Node2D? bestTarget = null;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                long key = PackKey(cx, cy);
                if (!_cells.TryGetValue(key, out List<Node2D>? bucket))
                {
                    continue;
                }

                int count = bucket.Count;
                for (int i = 0; i < count; i++)
                {
                    Node2D candidate = bucket[i];
                    if (!IsInstanceValid(candidate))
                    {
                        continue;
                    }

                    if (candidate is IDamageable dmg && !dmg.IsAlive)
                    {
                        continue;
                    }

                    float distSq = origin.DistanceSquaredTo(candidate.GlobalPosition);
                    if (distSq <= bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestTarget = candidate;
                    }
                }
            }
        }

        return bestTarget;
    }

    /// <summary>
    /// Заполняет переданный список всеми объектами в радиусе radius (без аллокаций).
    /// </summary>
    public void QueryRadius(Vector2 origin, float radius, List<Node2D> results)
    {
        results.Clear();
        int minCx = Mathf.FloorToInt((origin.X - radius) * _invCellSize);
        int maxCx = Mathf.FloorToInt((origin.X + radius) * _invCellSize);
        int minCy = Mathf.FloorToInt((origin.Y - radius) * _invCellSize);
        int maxCy = Mathf.FloorToInt((origin.Y + radius) * _invCellSize);

        float radiusSq = radius * radius;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                long key = PackKey(cx, cy);
                if (!_cells.TryGetValue(key, out List<Node2D>? bucket))
                {
                    continue;
                }

                int count = bucket.Count;
                for (int i = 0; i < count; i++)
                {
                    Node2D candidate = bucket[i];
                    if (IsInstanceValid(candidate) && origin.DistanceSquaredTo(candidate.GlobalPosition) <= radiusSq)
                    {
                        results.Add(candidate);
                    }
                }
            }
        }
    }

    private static long PackKey(int cx, int cy)
    {
        return ((long)cx << 32) | (uint)cy;
    }
}

