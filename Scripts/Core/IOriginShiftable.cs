using Godot;

namespace VoidPath.Core;

/// <summary>
/// Интерфейс для пулов и систем, которым нужно корректировать координаты при сдвиге FloatingOrigin.
/// </summary>
public interface IOriginShiftable
{
    void ApplyOriginShift(Vector2 shift);
}

