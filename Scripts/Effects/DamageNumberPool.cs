using System.Collections.Generic;
using Godot;
using VoidPath.Core;

namespace VoidPath.Effects;

/// <summary>
/// Пул всплывающих чисел урона без аллокаций строк и узлов в бою.
/// </summary>
public partial class DamageNumberPool : Node2D, IOriginShiftable
{
    private struct ActiveNumber
    {
        public Label Label;
        public Vector2 Velocity;
        public float Life;
        public float MaxLife;
        public Color BaseColor;
    }

    [Export] public int PoolSize { get; set; } = 48;

    private const int CachedMaxInt = 999;

    private readonly Stack<Label> _freeLabels = new(64);
    private readonly List<ActiveNumber> _active = new(64);
    private readonly string[] _cachedInts = new string[CachedMaxInt + 1];

    public override void _Ready()
    {
        for (int i = 0; i <= CachedMaxInt; i++)
        {
            _cachedInts[i] = i.ToString();
        }

        for (int i = 0; i < PoolSize; i++)
        {
            Label lbl = new()
            {
                Visible = false,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ZIndex = 20
            };
            lbl.AddThemeFontSizeOverride("font_size", 18);
            AddChild(lbl);
            _freeLabels.Push(lbl);
        }
    }

    public void Spawn(Vector2 position, float amount, Color color)
    {
        if (_freeLabels.Count == 0)
        {
            return;
        }

        int value = Mathf.Max(1, Mathf.RoundToInt(amount));
        Label lbl = _freeLabels.Pop();
        lbl.Text = value <= CachedMaxInt ? _cachedInts[value] : ">999";
        lbl.Position = position + new Vector2(-12f, -24f);
        lbl.Modulate = color;
        lbl.Visible = true;

        _active.Add(new ActiveNumber
        {
            Label = lbl,
            Velocity = new Vector2((float)GD.RandRange(-22.0, 22.0), -58f),
            Life = 0.45f,
            MaxLife = 0.45f,
            BaseColor = color
        });
    }

    public void ResetPool()
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Label lbl = _active[i].Label;
            lbl.Visible = false;
            _freeLabels.Push(lbl);
        }

        _active.Clear();
    }

    public void ApplyOriginShift(Vector2 shift)
    {
        for (int i = 0; i < _active.Count; i++)
        {
            _active[i].Label.Position -= shift;
        }
    }

    public override void _Process(double delta)
    {
        if (_active.Count == 0)
        {
            return;
        }

        float dt = (float)delta;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            ActiveNumber item = _active[i];
            item.Life -= dt;
            if (item.Life <= 0f)
            {
                item.Label.Visible = false;
                _freeLabels.Push(item.Label);

                int last = _active.Count - 1;
                if (i != last)
                {
                    _active[i] = _active[last];
                }
                _active.RemoveAt(last);
                continue;
            }

            item.Label.Position += item.Velocity * dt;
            float alpha = Mathf.Clamp(item.Life / item.MaxLife, 0f, 1f);
            item.Label.Modulate = new Color(item.BaseColor.R, item.BaseColor.G, item.BaseColor.B, alpha);
            _active[i] = item;
        }
    }
}

