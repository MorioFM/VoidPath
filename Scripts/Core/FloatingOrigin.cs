using System;
using Godot;
using VoidPath.World;

namespace VoidPath.Core;

/// <summary>
/// Возврат начала координат (Floating Origin):
/// удерживает корабль и игровой мир рядом с (0, 0), сохраняя точность float на бесконечной арене.
/// </summary>
public partial class FloatingOrigin : Node
{
    [Export] public NodePath PlayerPath { get; set; } = new();
    [Export] public NodePath WorldRootPath { get; set; } = new();
    [Export] public NodePath CameraPath { get; set; } = new();
    [Export] public float ShiftThreshold { get; set; } = 4096f;

    /// <summary>
    /// Вызывается после сдвига мира; аргумент — вектор shift, вычтенный из мировых координат.
    /// </summary>
    public event Action<Vector2>? OriginShifted;

    public int ShiftCount { get; private set; }

    private Node2D? _player;
    private Node2D? _worldRoot;
    private FollowCamera? _camera;

    public override void _Ready()
    {
        _player = GetNodeOrNull<Node2D>(PlayerPath);
        _worldRoot = GetNodeOrNull<Node2D>(WorldRootPath);
        _camera = GetNodeOrNull<FollowCamera>(CameraPath);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player == null || _worldRoot == null)
        {
            return;
        }

        Vector2 playerPos = _player.GlobalPosition;
        if (playerPos.LengthSquared() <= ShiftThreshold * ShiftThreshold)
        {
            return;
        }

        // Смещаем все объекты внутри WorldRoot (с поддержкой пулов через IOriginShiftable) и камеру на -playerPos
        Vector2 shift = playerPos;
        int childCount = _worldRoot.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            Node child = _worldRoot.GetChild(i);
            if (child is IOriginShiftable shiftable)
            {
                shiftable.ApplyOriginShift(shift);
            }
            else if (child is Node2D node2D)
            {
                node2D.GlobalPosition -= shift;
            }
        }

        _camera?.ApplyOriginShift(shift);
        ShiftCount++;
        OriginShifted?.Invoke(shift);
    }
}

