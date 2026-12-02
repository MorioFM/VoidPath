using System.Collections.Generic;
using Godot;
using VoidPath.Combat;
using VoidPath.Player;
using VoidPath.UI;
using VoidPath.World;

namespace VoidPath.Core;

/// <summary>
/// Корневой узел арены. Связывает джойстик, корабль, боевые пулы, пространственную сетку, камеру и фон.
/// </summary>
public partial class Main : Node2D
{
    private PlayerShip? _player;
    private FloatingJoystick? _joystick;
    private FloatingOrigin? _floatingOrigin;
    private SpaceBackground? _background;
    private BulletPool? _bulletPool;
    private SpatialGrid2D? _targetGrid;
    private Label? _hudLabel;

    // Временный список тестовых мишеней для Этапа 3 (на Этапе 4 заменится на WaveSpawner)
    private readonly List<Node2D> _testTargets = new(8);
    private float _hudTimer;

    public override void _Ready()
    {
        _player = GetNodeOrNull<PlayerShip>("WorldRoot/PlayerShip");
        _joystick = GetNodeOrNull<FloatingJoystick>("UILayer/FloatingJoystick");
        _floatingOrigin = GetNodeOrNull<FloatingOrigin>("FloatingOrigin");
        _background = GetNodeOrNull<SpaceBackground>("BackgroundLayer/SpaceBackground");
        _bulletPool = GetNodeOrNull<BulletPool>("WorldRoot/BulletPool");
        _targetGrid = GetNodeOrNull<SpatialGrid2D>("SpatialGrid2D");
        _hudLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudLabel");

        Node? testTargetsRoot = GetNodeOrNull("WorldRoot/TestTargets");
        if (testTargetsRoot != null)
        {
            int count = testTargetsRoot.GetChildCount();
            for (int i = 0; i < count; i++)
            {
                if (testTargetsRoot.GetChild(i) is Node2D target)
                {
                    _testTargets.Add(target);
                }
            }
        }

        if (_player != null && _bulletPool != null && _targetGrid != null)
        {
            _player.InitializeCombat(_bulletPool, _targetGrid);
        }

        if (_joystick != null && _player != null)
        {
            _joystick.DirectionChanged += _player.SetMoveInput;
        }

        if (_floatingOrigin != null && _background != null)
        {
            _floatingOrigin.OriginShifted += _background.OnOriginShifted;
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
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_targetGrid == null)
        {
            return;
        }

        // Обновляем пространственную сетку целей без аллокаций
        _targetGrid.Clear();
        for (int i = 0; i < _testTargets.Count; i++)
        {
            Node2D target = _testTargets[i];
            if (IsInstanceValid(target))
            {
                _targetGrid.Insert(target);
            }
        }
    }

    public override void _Process(double delta)
    {
        // Обновляем диагностический текст раз в 0.25 с, чтобы не создавать строки каждый кадр
        _hudTimer += (float)delta;
        if (_hudTimer >= 0.25f)
        {
            _hudTimer = 0f;
            UpdateHudText();
        }
    }

    private void UpdateHudText()
    {
        if (_hudLabel == null || _player == null)
        {
            return;
        }

        int fps = (int)Engine.GetFramesPerSecond();
        Vector2 pos = _player.GlobalPosition;
        int shifts = _floatingOrigin?.ShiftCount ?? 0;
        int activeBullets = _bulletPool?.ActiveCount ?? 0;
        int totalBullets = _bulletPool?.TotalCount ?? 0;

        _hudLabel.Text =
            $"FPS: {fps} | Bullets: {activeBullets}/{totalBullets}\n" +
            $"Pos: ({(int)pos.X}, {(int)pos.Y}) | Shifts: {shifts}";
    }
}
