using System;
using System.Collections.Generic;
using Godot;
using VoidPath.Managers;
using VoidPath.Resources;

namespace VoidPath.UI;

/// <summary>
/// Меню выбора 1 из 3 апгрейдов (включая прокачку оружия и эволюции) во время паузы игры.
/// </summary>
public partial class UpgradeMenu : Control
{
    private static readonly Color EvolutionAccent = new(1f, 0.85f, 0.3f, 1f);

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

                FormatCard(data, manager, out string title, out string desc, out Color accent);

                if (_titleLabels[i] != null)
                {
                    _titleLabels[i]!.Text = title;
                    _titleLabels[i]!.AddThemeColorOverride("font_color", accent);
                }

                if (_descLabels[i] != null)
                {
                    _descLabels[i]!.Text = desc;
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

    private static void FormatCard(
        UpgradeData data,
        UpgradeManager manager,
        out string title,
        out string desc,
        out Color accent)
    {
        if (data.Type == UpgradeType.WeaponUnlockOrLevel && data.TargetWeapon != null)
        {
            WeaponData weapon = data.TargetWeapon;
            int currentLevel = manager.GetWeaponLevel(weapon.Id);

            if (manager.IsWeaponEvolutionReady(weapon))
            {
                title = $"ЭВОЛЮЦИЯ: {weapon.EvolvedName}";
                desc = $"Макс. трансформация {weapon.DisplayName}: повышенный урон, темп и снаряды!";
                accent = EvolutionAccent;
                return;
            }

            if (currentLevel == 0)
            {
                title = $"НОВОЕ: {weapon.DisplayName} [1/{weapon.MaxLevel}]";
                desc = data.Description;
                accent = data.AccentColor;
                return;
            }

            title = $"{weapon.DisplayName} [{currentLevel + 1}/{weapon.MaxLevel}]";
            desc = data.Description;
            accent = data.AccentColor;
            return;
        }

        int rank = manager.GetStackCount(data.Id) + 1;
        string rankText = data.MaxStacks > 0 ? $" [{rank}/{data.MaxStacks}]" : $" [#{rank}]";
        title = data.Title + rankText;
        desc = data.Description;
        accent = data.AccentColor;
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
