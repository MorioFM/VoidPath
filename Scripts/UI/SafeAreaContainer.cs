using Godot;

namespace VoidPath.UI;

/// <summary>
/// Контейнер, который подгоняет свои отступы под безопасную зону экрана (вырез камеры, скругления).
/// </summary>
[GlobalClass]
public partial class SafeAreaContainer : Control
{
    private Viewport? _viewport;

    public override void _Ready()
    {
        // Растягиваем контейнер на весь экран с помощью якорей
        AnchorLeft = 0f;
        AnchorTop = 0f;
        AnchorRight = 1f;
        AnchorBottom = 1f;

        _viewport = GetViewport();
        if (_viewport != null)
        {
            _viewport.SizeChanged += UpdateSafeArea;
        }

        UpdateSafeArea();
    }

    public override void _ExitTree()
    {
        // Обязательная отписка от C#-события при удалении узла
        if (_viewport != null && IsInstanceValid(_viewport))
        {
            _viewport.SizeChanged -= UpdateSafeArea;
        }
        _viewport = null;
    }

    private void UpdateSafeArea()
    {
        // На ПК (Windows/Linux/macOS) вырезов экрана нет — оставляем нулевые отступы
        if (!OS.HasFeature("mobile"))
        {
            OffsetLeft = 0f;
            OffsetTop = 0f;
            OffsetRight = 0f;
            OffsetBottom = 0f;
            return;
        }

        Vector2I windowSize = DisplayServer.WindowGetSize();
        if (windowSize.X <= 0 || windowSize.Y <= 0)
        {
            return;
        }

        Rect2I safeArea = DisplayServer.GetDisplaySafeArea();
        Vector2 viewportSize = GetViewportRect().Size;

        // Переводим пиксели устройства в координаты canvas_items
        float scaleX = viewportSize.X / windowSize.X;
        float scaleY = viewportSize.Y / windowSize.Y;

        float left = Mathf.Max(0, safeArea.Position.X) * scaleX;
        float top = Mathf.Max(0, safeArea.Position.Y) * scaleY;
        float right = Mathf.Max(0, windowSize.X - safeArea.End.X) * scaleX;
        float bottom = Mathf.Max(0, windowSize.Y - safeArea.End.Y) * scaleY;

        OffsetLeft = left;
        OffsetTop = top;
        OffsetRight = -right;
        OffsetBottom = -bottom;
    }
}

