using System;
using Godot;

namespace VoidPath.UI;

/// <summary>
/// Экран итогов забега после смерти или победы над боссом.
/// </summary>
public partial class RunSummaryMenu : Control
{
    private static readonly Color VictoryColor = new(0.25f, 1f, 0.65f, 1f);
    private static readonly Color DefeatColor = new(1f, 0.25f, 0.48f, 1f);

    public event Action? ReturnToHubRequested;
    public event Action? RetryRequested;

    private Label? _titleLabel;
    private Label? _detailsLabel;
    private Label? _shardsLabel;
    private Button? _hubButton;
    private Button? _retryButton;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.WhenPaused;
        Visible = false;

        _titleLabel = GetNodeOrNull<Label>("CenterContainer/Panel/MarginContainer/VBox/TitleLabel");
        _detailsLabel = GetNodeOrNull<Label>("CenterContainer/Panel/MarginContainer/VBox/DetailsLabel");
        _shardsLabel = GetNodeOrNull<Label>("CenterContainer/Panel/MarginContainer/VBox/ShardsLabel");
        _hubButton = GetNodeOrNull<Button>("CenterContainer/Panel/MarginContainer/VBox/ButtonsRow/HubButton");
        _retryButton = GetNodeOrNull<Button>("CenterContainer/Panel/MarginContainer/VBox/ButtonsRow/RetryButton");

        if (_hubButton != null) _hubButton.Pressed += OnHubPressed;
        if (_retryButton != null) _retryButton.Pressed += OnRetryPressed;
    }

    public override void _ExitTree()
    {
        if (_hubButton != null && IsInstanceValid(_hubButton)) _hubButton.Pressed -= OnHubPressed;
        if (_retryButton != null && IsInstanceValid(_retryButton)) _retryButton.Pressed -= OnRetryPressed;
    }

    public void ShowSummary(bool victory, float elapsedSeconds, int kills, int level, int shardsEarned, int totalShards)
    {
        if (_titleLabel != null)
        {
            _titleLabel.Text = victory ? "ПОБЕДА! БОСС ПОВЕРЖЕН" : "КОРАБЛЬ УНИЧТОЖЕН";
            _titleLabel.AddThemeColorOverride("font_color", victory ? VictoryColor : DefeatColor);
        }

        if (_detailsLabel != null)
        {
            int sec = Mathf.FloorToInt(elapsedSeconds);
            _detailsLabel.Text =
                $"Время выживания: {sec / 60:00}:{sec % 60:00}\n" +
                $"Уничтожено врагов: {kills}\n" +
                $"Достигнутый уровень: {level}";
        }

        if (_shardsLabel != null)
        {
            _shardsLabel.Text = $"Получено Осколков пустоты: +{shardsEarned}\n(Всего в хранилище: {totalShards})";
        }

        Visible = true;
    }

    public void HideSummary()
    {
        Visible = false;
    }

    private void OnHubPressed() => ReturnToHubRequested?.Invoke();
    private void OnRetryPressed() => RetryRequested?.Invoke();
}

