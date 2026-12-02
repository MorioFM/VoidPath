using Godot;
using VoidPath.Player;
using VoidPath.UI;
using VoidPath.World;

namespace VoidPath.Core;

/// <summary>
/// Корневой узел арены. Связывает ввод джойстика, корабль, камеру, фон и сдвиг начала координат.
/// </summary>
public partial class Main : Node2D
{
    private PlayerShip? _player;
    private FloatingJoystick? _joystick;
    private FloatingOrigin? _floatingOrigin;
    private SpaceBackground? _background;
    private Label? _hudLabel;

    private float _hudTimer;

    public override void _Ready()
    {
        _player = GetNodeOrNull<PlayerShip>("WorldRoot/PlayerShip");
        _joystick = GetNodeOrNull<FloatingJoystick>("UILayer/FloatingJoystick");
        _floatingOrigin = GetNodeOrNull<FloatingOrigin>("FloatingOrigin");
        _background = GetNodeOrNull<SpaceBackground>("BackgroundLayer/SpaceBackground");
        _hudLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/HudMargin/HudLabel");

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

        _hudLabel.Text =
            $"FPS: {fps}\n" +
            $"Pos: ({(int)pos.X}, {(int)pos.Y}) | Shifts: {shifts}";
    }
}
