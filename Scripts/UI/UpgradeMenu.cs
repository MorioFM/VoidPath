using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Managers;
using VoidPath.Resources;

namespace VoidPath.UI;

/// <summary>
/// Меню выбора 1 из 3 апгрейдов при повышении уровня. Работает во время паузы игры.
/// </summary>
public partial class UpgradeMenu : Control
{
    public event Action<UpgradeData>? UpgradeSelected;

    private readonly Button?[] _cardButtons = new Button?[3];
    private readonly Label?[] _titleLabels = new Label?[3];
    private readonly Label?[] _descLabels = new Label?[3];
    private readonly UpgradeData?[] _currentChoices = new UpgradeData?[3];
    private Label? _headerLabel;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.WhenPaused;
        Visible = false;

        _headerLabel = GetNodeOrNull<Label>("CenterContainer/Panel/MarginContainer/VBox/HeaderLabel");

        for (int i = 0; i < 3; i++)
        {
            string cardPath = $"CenterContainer/Panel/MarginContainer/VBox/Card{i}";
            _cardButtons[i] = GetNodeOrNull<Button>(cardPath);
            _titleLabels[i] = GetNodeOrNull<Label>($"{cardPath}/CardMargin/CardVBox/TitleLabel");
            _descLabels[i] = GetNodeOrNull<Label>($"{cardPath}/CardMargin/CardVBox/DescLabel");
        }

        if (_cardButtons[0] != null) _cardButtons[0]!.Pressed += OnCard0Pressed;
        if (_cardButtons[1] != null) _cardButtons[1]!.Pressed += OnCard1Pressed;
        if (_cardButtons[2] != null) _cardButtons[2]!.Pressed += OnCard2Pressed;
    }

    public override void _ExitTree()
    {
        if (_cardButtons[0] != null && IsInstanceValid(_cardButtons[0])) _cardButtons[0]!.Pressed -= OnCard0Pressed;
        if (_cardButtons[1] != null && IsInstanceValid(_cardButtons[1])) _cardButtons[1]!.Pressed -= OnCard1Pressed;
        if (_cardButtons[2] != null && IsInstanceValid(_cardButtons[2])) _cardButtons[2]!.Pressed -= OnCard2Pressed;
    }

    public void ShowChoices(int level, List<UpgradeData> choices, UpgradeManager manager)
    {
        if (_headerLabel != null)
        {
            _headerLabel.Text = $"УРОВЕНЬ {level} — ВЫБЕРИТЕ УЛУЧШЕНИЕ";
        }

        for (int i = 0; i < 3; i++)
        {
            _currentChoices[i] = null;
            Button? btn = _cardButtons[i];
            if (btn == null)
            {
                continue;
            }

            if (i < choices.Count)
            {
                UpgradeData data = choices[i];
                _currentChoices[i] = data;
                btn.Visible = true;

                int rank = manager.GetStackCount(data.Id) + 1;
                string rankText = data.MaxStacks > 0 ? $" [{rank}/{data.MaxStacks}]" : $" [#{rank}]";

                if (_titleLabels[i] != null)
                {
                    _titleLabels[i]!.Text = data.Title + rankText;
                    _titleLabels[i]!.AddThemeColorOverride("font_color", data.AccentColor);
                }

                if (_descLabels[i] != null)
                {
                    _descLabels[i]!.Text = data.Description;
                }
            }
            else
            {
                btn.Visible = false;
            }
        }

        Visible = true;
    }

    public void HideMenu()
    {
        Visible = false;
    }

    private void OnCard0Pressed() => SelectIndex(0);
    private void OnCard1Pressed() => SelectIndex(1);
    private void OnCard2Pressed() => SelectIndex(2);

    private void SelectIndex(int index)
    {
        UpgradeData? chosen = _currentChoices[index];
        if (chosen == null)
        {
            return;
        }

        Visible = false;
        UpgradeSelected?.Invoke(chosen);
    }
}

