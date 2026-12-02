using Godot;

namespace VoidPath.World;

/// <summary>
/// Камера, плавно следующая за кораблём без рывков при сдвиге начала координат.
/// </summary>
public partial class FollowCamera : Camera2D
{
    [Export] public NodePath TargetPath { get; set; } = new();
    [Export] public float FollowSpeed { get; set; } = 8.5f;

    private Node2D? _target;

    public override void _Ready()
    {
        // Отключаем встроенное сглаживание, чтобы вручную синхронизироваться с FloatingOrigin
        PositionSmoothingEnabled = false;
        _target = GetNodeOrNull<Node2D>(TargetPath);

        if (_target != null)
        {
            GlobalPosition = _target.GlobalPosition;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_target == null || !IsInstanceValid(_target))
        {
            return;
        }

        float weight = 1f - Mathf.Exp(-FollowSpeed * (float)delta);
        GlobalPosition = GlobalPosition.Lerp(_target.GlobalPosition, weight);
    }

    /// <summary>
    /// Синхронный сдвиг камеры при возврате начала координат (без скачка картинки).
    /// </summary>
    public void ApplyOriginShift(Vector2 shift)
    {
        GlobalPosition -= shift;
    }
}

