using Godot;

namespace VoidPath.Combat;

/// <summary>
/// Отдельный орбитальный клинок, вращающийся вокруг корабля игрока.
/// </summary>
public partial class OrbitalBlade : Area2D
{
    private OrbitalBladesController? _controller;
    private Polygon2D? _bladePoly;

    public override void _Ready()
    {
        _bladePoly = GetNodeOrNull<Polygon2D>("BladePolygon");
        AreaEntered += OnAreaEntered;
    }

    public override void _ExitTree()
    {
        AreaEntered -= OnAreaEntered;
    }

    public void Initialize(OrbitalBladesController controller)
    {
        _controller = controller;
        Visible = false;
        Monitoring = false;
        Monitorable = false;
    }

    public void SetActiveState(bool active, Color color)
    {
        Visible = active;
        Monitoring = active;
        if (_bladePoly != null)
        {
            _bladePoly.Color = color;
        }
    }

    private void OnAreaEntered(Area2D area)
    {
        _controller?.HandleBladeHit(area);
    }
}

