using Godot;

namespace VoidPath.Pickups;

/// <summary>
/// Кристалл опыта, управляемый из XpCrystalPool.
/// Использует вершинные градиенты Polygon2D для яркого выделения на фоне космоса без аллокаций.
/// </summary>
public partial class XpCrystal : Node2D
{
    private static readonly Color[] SmallDiamondColors =
    {
        new(0.90f, 1.00f, 1.00f, 1.0f), // Верх: ледяной белый
        new(0.00f, 0.95f, 1.00f, 1.0f), // Право: яркий неон-циан
        new(0.45f, 0.32f, 1.00f, 1.0f), // Низ: насыщенный индиго-фиолетовый
        new(0.28f, 0.92f, 1.00f, 1.0f)  // Лево: голубой
    };

    private static readonly Color[] SmallGlowColors =
    {
        new(0.50f, 0.98f, 1.00f, 0.36f),
        new(0.00f, 0.90f, 1.00f, 0.26f),
        new(0.45f, 0.30f, 1.00f, 0.32f),
        new(0.15f, 0.85f, 1.00f, 0.26f)
    };

    private static readonly Color[] LargeDiamondColors =
    {
        new(1.00f, 1.00f, 0.86f, 1.0f), // Верх: тёплый белый
        new(0.22f, 1.00f, 0.62f, 1.0f), // Право: неоновый изумруд
        new(1.00f, 0.72f, 0.12f, 1.0f), // Низ: золотой янтарь
        new(0.45f, 1.00f, 0.72f, 1.0f)  // Лево: мятный
    };

    private static readonly Color[] LargeGlowColors =
    {
        new(0.85f, 1.00f, 0.70f, 0.42f),
        new(0.20f, 1.00f, 0.58f, 0.32f),
        new(1.00f, 0.70f, 0.15f, 0.36f),
        new(0.40f, 1.00f, 0.68f, 0.32f)
    };

    private Polygon2D? _diamond;
    private Polygon2D? _glow;
    private bool _hasAppliedStyle;
    private bool _isLargeStyle;

    public int XpValue { get; private set; }
    public bool IsMagnetized { get; private set; }
    public float PullSpeed { get; private set; }

    public override void _Ready()
    {
        _diamond = GetNodeOrNull<Polygon2D>("Diamond");
        _glow = GetNodeOrNull<Polygon2D>("Glow");
        UpdateVisual();
        SetProcess(false);
        SetPhysicsProcess(false);
    }

    public void Activate(Vector2 position, int xpValue)
    {
        Position = position;
        XpValue = Mathf.Max(1, xpValue);
        IsMagnetized = false;
        PullSpeed = 460f;
        UpdateVisual();
        Visible = true;
    }

    public void DeactivateImmediate()
    {
        Visible = false;
        IsMagnetized = false;
        XpValue = 0;
    }

    public void AddXp(int amount)
    {
        XpValue += Mathf.Max(0, amount);
        UpdateVisual();
    }

    public void SetMagnetized()
    {
        IsMagnetized = true;
    }

    public void AdvancePull(float dt, float accel, float maxSpeed)
    {
        PullSpeed = Mathf.Min(maxSpeed, PullSpeed + accel * dt);
    }

    private void UpdateVisual()
    {
        if (_diamond == null || _glow == null)
        {
            return;
        }

        bool wantLarge = XpValue >= 5;
        if (!_hasAppliedStyle || wantLarge != _isLargeStyle)
        {
            _hasAppliedStyle = true;
            _isLargeStyle = wantLarge;
            _diamond.VertexColors = wantLarge ? LargeDiamondColors : SmallDiamondColors;
            _glow.VertexColors = wantLarge ? LargeGlowColors : SmallGlowColors;
        }

        Scale = wantLarge ? new Vector2(1.25f, 1.25f) : Vector2.One;
    }
}
