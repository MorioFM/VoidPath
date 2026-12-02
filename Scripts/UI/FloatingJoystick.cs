using System;
using Godot;

namespace VoidPath.UI;

/// <summary>
/// Плавающий мультитач-джойстик: касание в любой точке экрана задаёт центр,
/// свайп — вектор движения. Отрисовывается через _Draw() без лишних узлов и аллокаций.
/// </summary>
public partial class FloatingJoystick : Control
{
    [Export] public float MaxRadius { get; set; } = 110f;
    [Export] public float DeadZone { get; set; } = 10f;

    [Export] public Color RingColor { get; set; } = new(0f, 0.94f, 1f, 0.45f);
    [Export] public Color KnobColor { get; set; } = new(0f, 0.94f, 1f, 0.85f);
    [Export] public Color FillColor { get; set; } = new(0f, 0.94f, 1f, 0.08f);

    public Vector2 Direction { get; private set; }
    public bool IsActive { get; private set; }

    public event Action<Vector2>? DirectionChanged;

    private int _activeTouchIndex = -1;
    private Vector2 _centerPos;
    private Vector2 _knobPos;

    public override void _Ready()
    {
        // Пропускаем клики по UI-элементам выше, а касания по арене ловим в _UnhandledInput
        MouseFilter = MouseFilterEnum.Ignore;
        AnchorLeft = 0f;
        AnchorTop = 0f;
        AnchorRight = 1f;
        AnchorBottom = 1f;
    }

    public override void _Notification(int what)
    {
        // Сбрасываем стик при сворачивании приложения или потере фокуса
        if (what == NotificationApplicationPaused || what == NotificationWMWindowFocusOut)
        {
            ResetStick();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventScreenTouch touch)
        {
            if (touch.Pressed)
            {
                if (_activeTouchIndex == -1)
                {
                    _activeTouchIndex = touch.Index;
                    _centerPos = touch.Position;
                    _knobPos = touch.Position;
                    IsActive = true;
                    UpdateDirection(Vector2.Zero);
                    QueueRedraw();
                }
            }
            else if (touch.Index == _activeTouchIndex)
            {
                ResetStick();
            }
        }
        else if (@event is InputEventScreenDrag drag)
        {
            if (IsActive && drag.Index == _activeTouchIndex)
            {
                UpdateFromDrag(drag.Position);
            }
        }
    }

    private void UpdateFromDrag(Vector2 touchPos)
    {
        Vector2 delta = touchPos - _centerPos;
        float dist = delta.Length();

        if (dist > MaxRadius && dist > 0.001f)
        {
            delta = delta / dist * MaxRadius;
            dist = MaxRadius;
        }

        _knobPos = _centerPos + delta;

        Vector2 newDir;
        if (dist <= DeadZone || MaxRadius <= DeadZone)
        {
            newDir = Vector2.Zero;
        }
        else
        {
            float strength = (dist - DeadZone) / (MaxRadius - DeadZone);
            newDir = (delta / dist) * Mathf.Clamp(strength, 0f, 1f);
        }

        UpdateDirection(newDir);
        QueueRedraw();
    }

    public void ResetStick()
    {
        if (!IsActive && _activeTouchIndex == -1 && Direction == Vector2.Zero)
        {
            return;
        }

        _activeTouchIndex = -1;
        IsActive = false;
        UpdateDirection(Vector2.Zero);
        QueueRedraw();
    }

    private void UpdateDirection(Vector2 newDir)
    {
        if (Direction == newDir)
        {
            return;
        }

        Direction = newDir;
        DirectionChanged?.Invoke(Direction);
    }

    public override void _Draw()
    {
        if (!IsActive)
        {
            return;
        }

        // Полупрозрачная подложка, внешнее неоновое кольцо и бегунок
        DrawCircle(_centerPos, MaxRadius, FillColor);
        DrawArc(_centerPos, MaxRadius, 0f, Mathf.Tau, 48, RingColor, 3f, true);
        DrawCircle(_knobPos, 32f, KnobColor);
        DrawArc(_knobPos, 38f, 0f, Mathf.Tau, 32, RingColor, 2f, true);
    }
}

