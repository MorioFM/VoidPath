using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Managers;
using VoidPath.Resources;

namespace VoidPath.UI;

/// <summary>
/// Экран хаба: выбор и покупка кораблей, постоянные улучшения за Осколки пустоты и старт забега.
/// </summary>
public partial class HubMenu : Control
{
    public event Action? StartRunRequested;
    public event Action? ToggleSoundRequested;

    private SaveManager? _saveManager;
    private Label? _shardsLabel;
    private Label? _statsLabel;
    private Button? _soundToggle;
    private VBoxContainer? _shipsContainer;
    private VBoxContainer? _upgradesContainer;
    private Button? _playButton;

    private readonly List<(Button Btn, Action Handler)> _boundButtons = new(12);
    private readonly List<(ShipData Ship, Button Btn, Label Title)> _shipRows = new(4);
    private readonly List<(MetaUpgradeData Upgrade, Button Btn, Label Title)> _upgradeRows = new(8);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.WhenPaused;

        _shardsLabel = GetNodeOrNull<Label>("MarginContainer/MainVBox/HeaderBox/ShardsLabel");
        _statsLabel = GetNodeOrNull<Label>("MarginContainer/MainVBox/HeaderBox/StatsLabel");
        _soundToggle = GetNodeOrNull<Button>("MarginContainer/MainVBox/HeaderBox/SoundToggle");
        _shipsContainer = GetNodeOrNull<VBoxContainer>("MarginContainer/MainVBox/ScrollContainer/ContentVBox/ShipsVBox");
        _upgradesContainer = GetNodeOrNull<VBoxContainer>("MarginContainer/MainVBox/ScrollContainer/ContentVBox/UpgradesVBox");
        _playButton = GetNodeOrNull<Button>("MarginContainer/MainVBox/PlayButton");

        if (_playButton != null)
        {
            _playButton.Pressed += OnPlayPressed;
        }

        if (_soundToggle != null)
        {
            _soundToggle.Pressed += OnSoundTogglePressed;
        }
    }

    public override void _ExitTree()
    {
        if (_playButton != null && IsInstanceValid(_playButton))
        {
            _playButton.Pressed -= OnPlayPressed;
        }

        if (_soundToggle != null && IsInstanceValid(_soundToggle))
        {
            _soundToggle.Pressed -= OnSoundTogglePressed;
        }

        if (_saveManager != null && IsInstanceValid(_saveManager))
        {
            _saveManager.SaveChanged -= Refresh;
        }

        for (int i = 0; i < _boundButtons.Count; i++)
        {
            (Button btn, Action handler) = _boundButtons[i];
            if (IsInstanceValid(btn))
            {
                btn.Pressed -= handler;
            }
        }
        _boundButtons.Clear();
    }

    public void Initialize(SaveManager saveManager)
    {
        _saveManager = saveManager;
        _saveManager.SaveChanged += Refresh;

        BuildShipCards();
        BuildMetaUpgradeRows();
        Refresh();
    }

    public void ShowHub()
    {
        Refresh();
        Visible = true;
    }

    public void HideHub()
    {
        Visible = false;
    }

    public void Refresh()
    {
        if (_saveManager == null)
        {
            return;
        }

        if (_shardsLabel != null)
        {
            _shardsLabel.Text = $"Осколки пустоты: {_saveManager.VoidShards}";
        }

        if (_statsLabel != null)
        {
            int bestSec = Mathf.FloorToInt(_saveManager.BestTimeSeconds);
            _statsLabel.Text = $"Рекорд: {bestSec / 60:00}:{bestSec % 60:00} | Забегов: {_saveManager.TotalRuns} | Побед над боссом: {_saveManager.BossDefeatedCount}";
        }

        if (_soundToggle != null)
        {
            _soundToggle.Text = _saveManager.SoundMuted ? "ЗВУК: ВЫКЛ" : "ЗВУК: ВКЛ";
        }

        for (int i = 0; i < _shipRows.Count; i++)
        {
            (ShipData ship, Button btn, Label title) = _shipRows[i];
            bool unlocked = _saveManager.IsShipUnlocked(ship.Id);
            bool selected = _saveManager.SelectedShipId == ship.Id;

            if (selected)
            {
                title.Text = $"{ship.DisplayName} [ВЫБРАН]";
                btn.Text = "ВЫБРАН";
                btn.Disabled = true;
            }
            else if (unlocked)
            {
                title.Text = ship.DisplayName;
                btn.Text = "ВЫБРАТЬ";
                btn.Disabled = false;
            }
            else
            {
                title.Text = $"{ship.DisplayName} [ЗАБЛОК.]";
                btn.Text = $"{ship.UnlockCost} ОСК.";
                btn.Disabled = _saveManager.VoidShards < ship.UnlockCost;
            }
        }

        for (int i = 0; i < _upgradeRows.Count; i++)
        {
            (MetaUpgradeData mu, Button btn, Label title) = _upgradeRows[i];
            int lvl = _saveManager.GetMetaUpgradeLevel(mu.Id);
            title.Text = $"{mu.Title} [{lvl}/{mu.MaxLevel}]";

            if (lvl >= mu.MaxLevel)
            {
                btn.Text = "МАКС.";
                btn.Disabled = true;
            }
            else
            {
                int cost = mu.GetCostForLevel(lvl);
                btn.Text = $"{cost} ОСК.";
                btn.Disabled = _saveManager.VoidShards < cost;
            }
        }
    }

    private void BuildShipCards()
    {
        if (_saveManager == null || _shipsContainer == null)
        {
            return;
        }

        for (int i = 0; i < _saveManager.AvailableShips.Length; i++)
        {
            ShipData ship = _saveManager.AvailableShips[i];
            if (ship == null)
            {
                continue;
            }

            PanelContainer card = CreateRowPanel(ship.AccentColor);
            HBoxContainer row = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 12);

            VBoxContainer textBox = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            Label title = new() { Text = ship.DisplayName };
            title.AddThemeFontSizeOverride("font_size", 21);
            title.AddThemeColorOverride("font_color", ship.AccentColor);

            Label desc = new()
            {
                Text = ship.Description,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            desc.AddThemeFontSizeOverride("font_size", 16);
            desc.AddThemeColorOverride("font_color", new Color(0.82f, 0.88f, 0.96f, 1f));

            textBox.AddChild(title);
            textBox.AddChild(desc);

            Button btn = new()
            {
                CustomMinimumSize = new Vector2(148f, 56f),
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            btn.AddThemeFontSizeOverride("font_size", 18);

            ShipData captured = ship;
            Action handler = () => _saveManager?.TryUnlockOrSelectShip(captured);
            btn.Pressed += handler;
            _boundButtons.Add((btn, handler));

            row.AddChild(textBox);
            row.AddChild(btn);
            card.GetChild(0).AddChild(row);
            _shipsContainer.AddChild(card);

            _shipRows.Add((ship, btn, title));
        }
    }

    private void BuildMetaUpgradeRows()
    {
        if (_saveManager == null || _upgradesContainer == null)
        {
            return;
        }

        for (int i = 0; i < _saveManager.MetaUpgrades.Length; i++)
        {
            MetaUpgradeData mu = _saveManager.MetaUpgrades[i];
            if (mu == null)
            {
                continue;
            }

            PanelContainer card = CreateRowPanel(mu.AccentColor);
            HBoxContainer row = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 12);

            VBoxContainer textBox = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            Label title = new() { Text = mu.Title };
            title.AddThemeFontSizeOverride("font_size", 20);
            title.AddThemeColorOverride("font_color", mu.AccentColor);

            Label desc = new()
            {
                Text = mu.Description,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            desc.AddThemeFontSizeOverride("font_size", 16);
            desc.AddThemeColorOverride("font_color", new Color(0.82f, 0.88f, 0.96f, 1f));

            textBox.AddChild(title);
            textBox.AddChild(desc);

            Button btn = new()
            {
                CustomMinimumSize = new Vector2(148f, 54f),
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            btn.AddThemeFontSizeOverride("font_size", 18);

            MetaUpgradeData captured = mu;
            Action handler = () => _saveManager?.TryBuyMetaUpgrade(captured);
            btn.Pressed += handler;
            _boundButtons.Add((btn, handler));

            row.AddChild(textBox);
            row.AddChild(btn);
            card.GetChild(0).AddChild(row);
            _upgradesContainer.AddChild(card);

            _upgradeRows.Add((mu, btn, title));
        }
    }

    private static PanelContainer CreateRowPanel(Color accent)
    {
        StyleBoxFlat style = new()
        {
            BgColor = new Color(0.05f, 0.08f, 0.16f, 0.92f),
            BorderColor = new Color(accent.R, accent.G, accent.B, 0.55f),
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10,
            CornerRadiusBottomRight = 10
        };

        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", style);

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_top", 10);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_bottom", 10);
        panel.AddChild(margin);

        return panel;
    }

    private void OnPlayPressed()
    {
        StartRunRequested?.Invoke();
    }

    private void OnSoundTogglePressed()
    {
        ToggleSoundRequested?.Invoke();
    }
}

