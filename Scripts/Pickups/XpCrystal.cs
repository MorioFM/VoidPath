using Godot;

namespace VoidPath.Pickups;

/// <summary>
/// Кристалл опыта, управляемый из XpCrystalPool.
/// Без отдельного PhysicsBody/Area2D для максимальной производительности при сотнях кристаллов.
/// </summary>
public partial class XpCrystal : Node2D
{
    private static readonly Color SmallXpColor = new(0f, 0.94f, 1f, 1f);
    private static readonly Color LargeXpColor = new(0.18f, 1f, 0.56f, 1f);

    private Polygon2D? _diamond;

    public int XpValue { get; private set; }
    public bool IsMagnetized { get; private set; }
    public float PullSpeed { get; private set; }

    public override void _Ready()
    {
        _diamond = GetNodeOrNull<Polygon2D>("Diamond");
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
        if (_diamond == null)
        {
            return;
        }

        if (XpValue >= 5)
        {
            _diamond.Color = LargeXpColor;
            Scale = new Vector2(1.25f, 1.25f);
        }
        else
        {
            _diamond.Color = SmallXpColor;
            Scale = Vector2.One;
        }
    }
}

