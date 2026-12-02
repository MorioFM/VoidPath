using Godot;

namespace VoidPath.Core;

/// <summary>
/// Корневой узел тестовой сцены этапа 1.
/// Проверяет запуск C#, безопасную зону и параметры экрана.
/// </summary>
public partial class Main : Node2D
{
    private Label? _statusLabel;

    public override void _Ready()
    {
        _statusLabel = GetNodeOrNull<Label>("UILayer/SafeAreaContainer/CenterContainer/StatusLabel");
        UpdateStatusText();
    }

    private void UpdateStatusText()
    {
        if (_statusLabel == null)
        {
            return;
        }

        Rect2I safeArea = DisplayServer.GetDisplaySafeArea();
        Vector2 viewportSize = GetViewportRect().Size;
        string renderer = RenderingServer.GetCurrentRenderingMethod();

        _statusLabel.Text =
            "VOID PATH\n" +
            "Stage 1: Project & Android Setup OK\n" +
            $"OS: {OS.GetName()} | Renderer: {renderer}\n" +
            $"Viewport: {(int)viewportSize.X}x{(int)viewportSize.Y}\n" +
            $"SafeArea: {safeArea}";
    }
}

