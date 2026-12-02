using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Core;

namespace VoidPath.Pickups;

/// <summary>
/// Пул кристаллов опыта без аллокаций. Сам обрабатывает магнитное притяжение и подбор.
/// </summary>
public partial class XpCrystalPool : Node2D, IOriginShiftable
{
    [Export] public PackedScene? CrystalScene { get; set; }
    [Export] public int InitialPoolSize { get; set; } = 180;
    [Export] public int MaxActiveCrystals { get; set; } = 260;
    [Export] public float CollectRadius { get; set; } = 26f;
    [Export] public float DespawnDistance { get; set; } = 2200f;

    public event Action<int>? XpCollected;

    private readonly Stack<XpCrystal> _freeStack = new(256);
    private readonly List<XpCrystal> _activeList = new(260);

    private Node2D? _player;
    private float _magnetRadius = 150f;

    public int ActiveCount => _activeList.Count;

    public override void _Ready()
    {
        if (CrystalScene == null)
        {
            GD.PushError("XpCrystalPool: CrystalScene не назначена.");
            return;
        }

        for (int i = 0; i < InitialPoolSize; i++)
        {
            CreateNewCrystal();
        }
    }

    public void Initialize(Node2D player, float magnetRadius)
    {
        _player = player;
        _magnetRadius = magnetRadius;
    }

    public void SetMagnetRadius(float magnetRadius)
    {
        _magnetRadius = Mathf.Max(CollectRadius, magnetRadius);
    }

    public void Spawn(Vector2 position, int xpValue)
    {
        if (CrystalScene == null || xpValue <= 0)
        {
            return;
        }

        // При достижении лимита сливаем опыт с ближайшим/последним кристаллом, чтобы не терять XP
        if (_activeList.Count >= MaxActiveCrystals)
        {
            _activeList[_activeList.Count - 1].AddXp(xpValue);
            return;
        }

        XpCrystal crystal = _freeStack.Count > 0 ? _freeStack.Pop() : CreateNewCrystalForImmediateUse();
        crystal.Activate(position, xpValue);
        _activeList.Add(crystal);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player == null || !IsInstanceValid(_player) || _activeList.Count == 0)
        {
            return;
        }

        float dt = (float)delta;
        Vector2 playerPos = _player.GlobalPosition;
        float collectSq = CollectRadius * CollectRadius;
        float magnetSq = _magnetRadius * _magnetRadius;
        float despawnSq = DespawnDistance * DespawnDistance;

        int collectedXp = 0;

        for (int i = _activeList.Count - 1; i >= 0; i--)
        {
            XpCrystal crystal = _activeList[i];
            Vector2 toPlayer = playerPos - crystal.Position;
            float distSq = toPlayer.LengthSquared();

            if (distSq <= collectSq)
            {
                collectedXp += crystal.XpValue;
                ReturnAt(i, crystal);
                continue;
            }

            if (!crystal.IsMagnetized && distSq > despawnSq)
            {
                ReturnAt(i, crystal);
                continue;
            }

            if (crystal.IsMagnetized || distSq <= magnetSq)
            {
                crystal.SetMagnetized();
                crystal.AdvancePull(dt, 1450f, 1080f);
                float dist = Mathf.Sqrt(distSq);
                if (dist > 0.001f)
                {
                    float step = Mathf.Min(dist, crystal.PullSpeed * dt);
                    crystal.Position += (toPlayer / dist) * step;
                }
            }
        }

        if (collectedXp > 0)
        {
            XpCollected?.Invoke(collectedXp);
        }
    }

    public void ResetPool()
    {
        for (int i = _activeList.Count - 1; i >= 0; i--)
        {
            XpCrystal crystal = _activeList[i];
            crystal.DeactivateImmediate();
            _freeStack.Push(crystal);
        }

        _activeList.Clear();
    }

    public void ApplyOriginShift(Vector2 shift)
    {
        for (int i = 0; i < _activeList.Count; i++)
        {
            _activeList[i].Position -= shift;
        }
    }

    private void ReturnAt(int index, XpCrystal crystal)
    {
        crystal.DeactivateImmediate();
        int last = _activeList.Count - 1;
        if (index != last)
        {
            _activeList[index] = _activeList[last];
        }
        _activeList.RemoveAt(last);
        _freeStack.Push(crystal);
    }

    private XpCrystal CreateNewCrystal()
    {
        XpCrystal crystal = CrystalScene!.Instantiate<XpCrystal>();
        crystal.DeactivateImmediate();
        AddChild(crystal);
        _freeStack.Push(crystal);
        return crystal;
    }

    private XpCrystal CreateNewCrystalForImmediateUse()
    {
        XpCrystal crystal = CrystalScene!.Instantiate<XpCrystal>();
        crystal.DeactivateImmediate();
        AddChild(crystal);
        return crystal;
    }
}

