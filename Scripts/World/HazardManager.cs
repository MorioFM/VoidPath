using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Core;
using VoidPath.Player;

namespace VoidPath.World;

/// <summary>
/// Управляет космическими опасностями (метеоритные потоки, чёрные дыры, зоны урона)
/// вокруг игрока без аллокаций и за 1 draw call в _Draw().
/// </summary>
public partial class HazardManager : Node2D, IOriginShiftable
{
    private struct Meteor
    {
        public Vector2 Position;
        public Vector2 StartPos;
        public Vector2 Direction;
        public float Speed;
        public float Radius;
        public float TelegraphTimer;
        public float Life;
        public bool Active;
    }

    private struct BlackHole
    {
        public Vector2 Position;
        public float PullRadius;
        public float CoreRadius;
        public float Life;
        public float MaxLife;
        public float DamageTick;
        public bool Active;
    }

    private struct DamageZone
    {
        public Vector2 Position;
        public float Radius;
        public float TelegraphTimer;
        public float MaxTelegraph;
        public float ActiveTimer;
        public float TickTimer;
        public bool Active;
    }

    public event Action<string>? HazardAlert;

    private const int MaxMeteors = 16;
    private const int MaxBlackHoles = 3;
    private const int MaxDamageZones = 6;

    private readonly Meteor[] _meteors = new Meteor[MaxMeteors];
    private readonly BlackHole[] _blackHoles = new BlackHole[MaxBlackHoles];
    private readonly DamageZone[] _zones = new DamageZone[MaxDamageZones];
    private readonly List<Node2D> _enemyBuffer = new(64);
    private readonly RandomNumberGenerator _rng = new();

    private PlayerShip? _player;
    private SpatialGrid2D? _targetGrid;

    private float _nextEventTimer = 22f;
    private float _elapsed;
    private bool _enabled = true;

    public void Initialize(PlayerShip player, SpatialGrid2D targetGrid, ulong seed)
    {
        _player = player;
        _targetGrid = targetGrid;
        Reset(seed);
    }

    public void Reset(ulong seed)
    {
        _rng.Seed = seed ^ 0x517CC1B727220A95UL;
        _nextEventTimer = 22f;
        _elapsed = 0f;
        _enabled = true;

        for (int i = 0; i < MaxMeteors; i++) _meteors[i].Active = false;
        for (int i = 0; i < MaxBlackHoles; i++) _blackHoles[i].Active = false;
        for (int i = 0; i < MaxDamageZones; i++) _zones[i].Active = false;
        QueueRedraw();
    }

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
    }

    public void ApplyOriginShift(Vector2 shift)
    {
        for (int i = 0; i < MaxMeteors; i++)
        {
            if (_meteors[i].Active)
            {
                _meteors[i].Position -= shift;
                _meteors[i].StartPos -= shift;
            }
        }

        for (int i = 0; i < MaxBlackHoles; i++)
        {
            if (_blackHoles[i].Active) _blackHoles[i].Position -= shift;
        }

        for (int i = 0; i < MaxDamageZones; i++)
        {
            if (_zones[i].Active) _zones[i].Position -= shift;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_enabled || _player == null || !IsInstanceValid(_player) || !_player.IsAlive)
        {
            return;
        }

        float dt = (float)delta;
        _elapsed += dt;
        _nextEventTimer -= dt;

        if (_nextEventTimer <= 0f)
        {
            TriggerRandomHazard();
            _nextEventTimer = _rng.RandfRange(16f, 24f);
        }

        bool anyActive = false;
        Vector2 playerPos = _player.GlobalPosition;

        anyActive |= UpdateMeteors(dt, playerPos);
        anyActive |= UpdateBlackHoles(dt, playerPos);
        anyActive |= UpdateDamageZones(dt, playerPos);

        if (anyActive)
        {
            QueueRedraw();
        }
    }

    private void TriggerRandomHazard()
    {
        int type = _rng.RandiRange(0, 2);
        if (type == 0)
        {
            SpawnMeteorShower();
            HazardAlert?.Invoke("ОПАСНОСТЬ: МЕТЕОРИТНЫЙ ПОТОК!");
        }
        else if (type == 1)
        {
            SpawnBlackHole();
            HazardAlert?.Invoke("ОПАСНОСТЬ: ЧЁРНАЯ ДЫРА!");
        }
        else
        {
            SpawnDamageZones();
            HazardAlert?.Invoke("ОПАСНОСТЬ: ПЛАЗМЕННЫЕ ЗОНЫ!");
        }
    }

    private void SpawnMeteorShower()
    {
        float baseAngle = _rng.RandfRange(0f, Mathf.Tau);
        Vector2 dir = new(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle));
        Vector2 perp = new(-dir.Y, dir.X);
        Vector2 playerPos = _player!.GlobalPosition;

        int count = _rng.RandiRange(3, 5);
        for (int m = 0; m < count; m++)
        {
            int slot = FindFreeMeteorSlot();
            if (slot < 0) break;

            float lateral = _rng.RandfRange(-280f, 280f);
            Vector2 start = playerPos - dir * 760f + perp * lateral;
            _meteors[slot] = new Meteor
            {
                Position = start,
                StartPos = start,
                Direction = dir,
                Speed = _rng.RandfRange(760f, 940f),
                Radius = _rng.RandfRange(20f, 28f),
                TelegraphTimer = 0.9f + m * 0.16f,
                Life = 2.4f,
                Active = true
            };
        }
    }

    private void SpawnBlackHole()
    {
        int slot = FindFreeBlackHoleSlot();
        if (slot < 0) return;

        float angle = _rng.RandfRange(0f, Mathf.Tau);
        float dist = _rng.RandfRange(260f, 400f);
        _blackHoles[slot] = new BlackHole
        {
            Position = _player!.GlobalPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist,
            PullRadius = 320f,
            CoreRadius = 46f,
            Life = 8.0f,
            MaxLife = 8.0f,
            DamageTick = 0.4f,
            Active = true
        };
    }

    private void SpawnDamageZones()
    {
        int count = _rng.RandiRange(2, 3);
        Vector2 playerPos = _player!.GlobalPosition;

        for (int z = 0; z < count; z++)
        {
            int slot = FindFreeZoneSlot();
            if (slot < 0) break;

            float angle = _rng.RandfRange(0f, Mathf.Tau);
            float dist = _rng.RandfRange(90f, 280f);
            _zones[slot] = new DamageZone
            {
                Position = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist,
                Radius = _rng.RandfRange(85f, 115f),
                TelegraphTimer = 1.4f,
                MaxTelegraph = 1.4f,
                ActiveTimer = 4.0f,
                TickTimer = 0f,
                Active = true
            };
        }
    }

    private bool UpdateMeteors(float dt, Vector2 playerPos)
    {
        bool any = false;
        for (int i = 0; i < MaxMeteors; i++)
        {
            if (!_meteors[i].Active) continue;
            any = true;

            if (_meteors[i].TelegraphTimer > 0f)
            {
                _meteors[i].TelegraphTimer -= dt;
                continue;
            }

            _meteors[i].Position += _meteors[i].Direction * (_meteors[i].Speed * dt);
            _meteors[i].Life -= dt;

            float hitDist = _meteors[i].Radius + 16f;
            if (_meteors[i].Position.DistanceSquaredTo(playerPos) <= hitDist * hitDist)
            {
                _player!.TakeDamage(18f);
            }

            // Метеориты также сбивают врагов на пути
            if (_targetGrid != null)
            {
                _targetGrid.QueryRadius(_meteors[i].Position, _meteors[i].Radius + 16f, _enemyBuffer);
                for (int e = 0; e < _enemyBuffer.Count; e++)
                {
                    if (_enemyBuffer[e] is IDamageable dmg && dmg.IsAlive)
                    {
                        dmg.TakeDamage(35f * dt * 10f);
                    }
                }
            }

            if (_meteors[i].Life <= 0f)
            {
                _meteors[i].Active = false;
            }
        }
        return any;
    }

    private bool UpdateBlackHoles(float dt, Vector2 playerPos)
    {
        bool any = false;
        for (int i = 0; i < MaxBlackHoles; i++)
        {
            if (!_blackHoles[i].Active) continue;
            any = true;

            _blackHoles[i].Life -= dt;
            Vector2 center = _blackHoles[i].Position;
            Vector2 toHole = center - playerPos;
            float distSq = toHole.LengthSquared();
            float pullR = _blackHoles[i].PullRadius;

            if (distSq > 4f && distSq < pullR * pullR)
            {
                float dist = Mathf.Sqrt(distSq);
                float strength = (1f - dist / pullR) * 210f;
                _player!.GlobalPosition += (toHole / dist) * (strength * dt);
            }

            if (distSq <= _blackHoles[i].CoreRadius * _blackHoles[i].CoreRadius)
            {
                _blackHoles[i].DamageTick -= dt;
                if (_blackHoles[i].DamageTick <= 0f)
                {
                    _blackHoles[i].DamageTick = 0.5f;
                    _player!.TakeDamage(12f);
                }
            }

            // Притягиваем ближайших врагов в воронку
            if (_targetGrid != null)
            {
                _targetGrid.QueryRadius(center, pullR, _enemyBuffer);
                for (int e = 0; e < _enemyBuffer.Count; e++)
                {
                    Node2D enemyNode = _enemyBuffer[e];
                    Vector2 eToHole = center - enemyNode.GlobalPosition;
                    float eDistSq = eToHole.LengthSquared();
                    if (eDistSq > 16f && eDistSq < pullR * pullR)
                    {
                        float eDist = Mathf.Sqrt(eDistSq);
                        enemyNode.Position += (eToHole / eDist) * (180f * dt);
                    }
                }
            }

            if (_blackHoles[i].Life <= 0f)
            {
                _blackHoles[i].Active = false;
            }
        }
        return any;
    }

    private bool UpdateDamageZones(float dt, Vector2 playerPos)
    {
        bool any = false;
        for (int i = 0; i < MaxDamageZones; i++)
        {
            if (!_zones[i].Active) continue;
            any = true;

            if (_zones[i].TelegraphTimer > 0f)
            {
                _zones[i].TelegraphTimer -= dt;
                continue;
            }

            _zones[i].ActiveTimer -= dt;
            _zones[i].TickTimer -= dt;

            if (_zones[i].TickTimer <= 0f)
            {
                float r = _zones[i].Radius;
                if (_zones[i].Position.DistanceSquaredTo(playerPos) <= r * r)
                {
                    _player!.TakeDamage(10f);
                }
                _zones[i].TickTimer = 0.45f;
            }

            if (_zones[i].ActiveTimer <= 0f)
            {
                _zones[i].Active = false;
            }
        }
        return any;
    }

    public override void _Draw()
    {
        // Зоны урона
        for (int i = 0; i < MaxDamageZones; i++)
        {
            ref readonly DamageZone z = ref _zones[i];
            if (!z.Active) continue;

            if (z.TelegraphTimer > 0f)
            {
                float progress = 1f - (z.TelegraphTimer / z.MaxTelegraph);
                DrawArc(z.Position, z.Radius, 0f, Mathf.Tau, 40, new Color(1f, 0.2f, 0.35f, 0.65f), 2.5f, true);
                DrawCircle(z.Position, z.Radius * progress, new Color(1f, 0.2f, 0.35f, 0.14f));
            }
            else
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(_elapsed * 14f);
                DrawCircle(z.Position, z.Radius, new Color(1f, 0.15f, 0.38f, 0.28f * pulse));
                DrawArc(z.Position, z.Radius, 0f, Mathf.Tau, 40, new Color(1f, 0.3f, 0.5f, 0.9f), 3f, true);
            }
        }

        // Чёрные дыры
        for (int i = 0; i < MaxBlackHoles; i++)
        {
            ref readonly BlackHole bh = ref _blackHoles[i];
            if (!bh.Active) continue;

            float fade = Mathf.Clamp(bh.Life / 1.2f, 0f, 1f);
            DrawArc(bh.Position, bh.PullRadius, 0f, Mathf.Tau, 48, new Color(0.65f, 0.3f, 1f, 0.22f * fade), 2f, true);
            float swirl = _elapsed * 3.5f;
            DrawArc(bh.Position, bh.CoreRadius * 1.65f, swirl, swirl + Mathf.Pi * 1.4f, 24, new Color(0.75f, 0.4f, 1f, 0.75f * fade), 3.5f, true);
            DrawCircle(bh.Position, bh.CoreRadius, new Color(0.02f, 0.01f, 0.05f, 0.95f * fade));
            DrawArc(bh.Position, bh.CoreRadius, 0f, Mathf.Tau, 32, new Color(0.9f, 0.5f, 1f, 0.9f * fade), 2.5f, true);
        }

        // Метеориты
        for (int i = 0; i < MaxMeteors; i++)
        {
            ref readonly Meteor m = ref _meteors[i];
            if (!m.Active) continue;

            if (m.TelegraphTimer > 0f)
            {
                Vector2 lineEnd = m.StartPos + m.Direction * 1500f;
                DrawLine(m.StartPos, lineEnd, new Color(1f, 0.55f, 0.15f, 0.32f), 3f);
            }
            else
            {
                Vector2 tail = m.Position - m.Direction * (m.Radius * 2.6f);
                DrawLine(tail, m.Position, new Color(1f, 0.45f, 0.1f, 0.65f), m.Radius * 0.9f);
                DrawCircle(m.Position, m.Radius, new Color(1f, 0.65f, 0.25f, 1f));
                DrawCircle(m.Position, m.Radius * 0.55f, new Color(1f, 0.92f, 0.75f, 1f));
            }
        }
    }

    private int FindFreeMeteorSlot()
    {
        for (int i = 0; i < MaxMeteors; i++)
        {
            if (!_meteors[i].Active) return i;
        }
        return -1;
    }

    private int FindFreeBlackHoleSlot()
    {
        for (int i = 0; i < MaxBlackHoles; i++)
        {
            if (!_blackHoles[i].Active) return i;
        }
        return -1;
    }

    private int FindFreeZoneSlot()
    {
        for (int i = 0; i < MaxDamageZones; i++)
        {
            if (!_zones[i].Active) return i;
        }
        return -1;
    }
}

