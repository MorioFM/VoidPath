using System.Collections.Generic;
using Godot;
using VoidPath.Player;
using VoidPath.Resources;

namespace VoidPath.Combat;

/// <summary>
/// Управляет орбитальными клинками вокруг корабля без аллокаций в _PhysicsProcess.
/// </summary>
public partial class OrbitalBladesController : Node2D
{
    [Export] public PackedScene? BladeScene { get; set; }

    private const int MaxBlades = 8;

    private readonly OrbitalBlade[] _blades = new OrbitalBlade[MaxBlades];
    private readonly Dictionary<ulong, float> _hitCooldowns = new(64);
    private readonly List<ulong> _pruneKeys = new(64);

    private WeaponData? _data;
    private PlayerStats? _stats;
    private int _level;
    private bool _isEvolved;
    private int _activeCount;
    private float _radius = 96f;
    private float _speed = 3.4f;
    private float _damage = 18f;
    private float _angle;
    private float _elapsed;
    private float _pruneTimer;

    public override void _Ready()
    {
        if (BladeScene == null)
        {
            return;
        }

        for (int i = 0; i < MaxBlades; i++)
        {
            OrbitalBlade blade = BladeScene.Instantiate<OrbitalBlade>();
            blade.Initialize(this);
            AddChild(blade);
            _blades[i] = blade;
        }
    }

    public void Configure(WeaponData? data, int level, bool isEvolved, PlayerStats? stats)
    {
        _data = data;
        _level = level;
        _isEvolved = isEvolved;
        _stats = stats;

        if (_data == null || _level <= 0)
        {
            _activeCount = 0;
            for (int i = 0; i < MaxBlades; i++)
            {
                _blades[i]?.SetActiveState(false, Colors.White);
            }
            return;
        }

        int count = _data.ProjectileCount;
        if (_level >= 2) count++;
        if (_level >= 3) count += _data.ExtraProjectilesAtLevel3;
        if (_level >= 5) count += _data.ExtraProjectilesAtLevel5;
        if (_isEvolved) count += _data.EvolvedExtraProjectiles;

        _activeCount = Mathf.Clamp(count, 1, MaxBlades);
        _radius = _data.OrbitRadius + (_level - 1) * 7f + (_isEvolved ? 14f : 0f);
        _speed = _data.OrbitSpeed * (1f + (_level - 1) * _data.FireRateBonusPerLevel) * (_isEvolved ? _data.EvolvedFireRateMultiplier : 1f);
        _damage = (_data.Damage + (_level - 1) * _data.DamagePerLevel) * (_isEvolved ? _data.EvolvedDamageMultiplier : 1f);

        Color bladeColor = _isEvolved ? _data.EvolvedColor : _data.BulletColor;
        for (int i = 0; i < MaxBlades; i++)
        {
            _blades[i]?.SetActiveState(i < _activeCount, bladeColor);
        }
    }

    public void ResetController()
    {
        _hitCooldowns.Clear();
        _angle = 0f;
        _elapsed = 0f;
        Configure(null, 0, false, _stats);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_activeCount <= 0)
        {
            return;
        }

        float dt = (float)delta;
        _elapsed += dt;
        _pruneTimer += dt;

        if (_pruneTimer >= 2.0f)
        {
            _pruneTimer = 0f;
            PruneExpiredCooldowns();
        }

        float fireRateMult = _stats != null ? Mathf.Max(0.25f, _stats.FireRateMultiplier) : 1f;
        _angle = Mathf.PosMod(_angle + _speed * fireRateMult * dt, Mathf.Tau);

        float stepAngle = Mathf.Tau / _activeCount;
        for (int i = 0; i < _activeCount; i++)
        {
            OrbitalBlade blade = _blades[i];
            if (blade == null)
            {
                continue;
            }

            float a = _angle + stepAngle * i;
            blade.Position = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * _radius;
            blade.Rotation = a + Mathf.Pi * 0.5f;
        }
    }

    public void HandleBladeHit(Area2D targetArea)
    {
        if (_activeCount <= 0 || targetArea is not IDamageable dmg || !dmg.IsAlive)
        {
            return;
        }

        ulong id = targetArea.GetInstanceId();
        if (_hitCooldowns.TryGetValue(id, out float nextTime) && _elapsed < nextTime)
        {
            return;
        }

        _hitCooldowns[id] = _elapsed + 0.18f;
        float damageMult = _stats?.DamageMultiplier ?? 1f;
        dmg.TakeDamage(_damage * damageMult);
    }

    private void PruneExpiredCooldowns()
    {
        if (_hitCooldowns.Count == 0)
        {
            return;
        }

        _pruneKeys.Clear();
        foreach (KeyValuePair<ulong, float> kv in _hitCooldowns)
        {
            if (_elapsed >= kv.Value)
            {
                _pruneKeys.Add(kv.Key);
            }
        }

        for (int i = 0; i < _pruneKeys.Count; i++)
        {
            _hitCooldowns.Remove(_pruneKeys[i]);
        }
    }
}

