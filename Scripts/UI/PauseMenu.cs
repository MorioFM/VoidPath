using System;
using Godot;

namespace VoidPath.UI;

/// <summary>
/// Меню паузы во время забега: продолжить, звук, выход в хаб.
/// </summary>
public partial class PauseMenu : Control
{
    public event Action? ResumeRequested;
    public event Action? ToggleSoundRequested;
    public event Action? ExitToHubRequested;

    private Button? _resumeButton;
    private Button? _soundButton;
    private Button? _hubButton;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.WhenPaused;
        Visible = false;

        _resumeButton = GetNodeOrNull<Button>("CenterContainer/Panel/MarginContainer/VBox/ResumeButton");
        _soundButton = GetNodeOrNull<Button>("CenterContainer/Panel/MarginContainer/VBox/SoundButton");
        _hubButton = GetNodeOrNull<Button>("CenterContainer/Panel/MarginContainer/VBox/HubButton");

        if (_resumeButton != null) _resumeButton.Pressed += OnResumePressed;
        if (_soundButton != null) _soundButton.Pressed += OnSoundPressed;
        if (_hubButton != null) _hubButton.Pressed += OnHubPressed;
    }

    public override void _ExitTree()
    {
        if (_resumeButton != null && IsInstanceValid(_resumeButton)) _resumeButton.Pressed -= OnResumePressed;
        if (_soundButton != null && IsInstanceValid(_soundButton)) _soundButton.Pressed -= OnSoundPressed;
        if (_hubButton != null && IsInstanceValid(_hubButton)) _hubButton.Pressed -= OnHubPressed;
    }

    public void ShowPause(bool isMuted)
    {
        UpdateSoundLabel(isMuted);
        Visible = true;
    }

    public void HidePause()
    {
        Visible = false;
    }

    public void UpdateSoundLabel(bool isMuted)
    {
        if (_soundButton != null)
        {
            _soundButton.Text = isMuted ? "ЗВУК: ВЫКЛ" : "ЗВУК: ВКЛ";
        }
    }

    private void OnResumePressed() => ResumeRequested?.Invoke();
    private void OnSoundPressed() => ToggleSoundRequested?.Invoke();
    private void OnHubPressed() => ExitToHubRequested?.Invoke();
}

