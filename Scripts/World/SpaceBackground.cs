using Godot;

namespace VoidPath.World;

/// <summary>
/// Управляет бесконечным зацикленным фоном с 3 слоями параллакса через шейдер.
/// Работает без аллокаций и совместим со сдвигом начала координат (FloatingOrigin).
/// </summary>
public partial class SpaceBackground : ColorRect
{
    private static readonly StringName ParamOffsetFar = new("u_offset_far");
    private static readonly StringName ParamOffsetMid = new("u_offset_mid");
    private static readonly StringName ParamOffsetNear = new("u_offset_near");
    private static readonly StringName ParamViewportSize = new("u_viewport_size");
    private static readonly StringName ParamTime = new("u_time");

    [Export] public NodePath CameraPath { get; set; } = new();
    [Export] public float FarParallaxSpeed { get; set; } = 0.08f;
    [Export] public float MidParallaxSpeed { get; set; } = 0.22f;
    [Export] public float NearParallaxSpeed { get; set; } = 0.48f;

    // Базовые размеры тайлов в пикселях для каждого слоя (синхронизированы с шейдером)
    private const float FarTileSize = 512f;
    private const float MidTileSize = 512f;
    private const float NearTileSize = 384f;

    private Camera2D? _camera;
    private ShaderMaterial? _shaderMaterial;
    private Viewport? _viewport;

    private Vector2 _prevCameraPos;
    private Vector2 _offsetFar;
    private Vector2 _offsetMid;
    private Vector2 _offsetNear;
    private float _elapsedTime;

    public override void _Ready()
    {
        _shaderMaterial = Material as ShaderMaterial;
        _camera = GetNodeOrNull<Camera2D>(CameraPath);
        if (_camera != null)
        {
            _prevCameraPos = _camera.GlobalPosition;
        }

        _viewport = GetViewport();
        if (_viewport != null)
        {
            _viewport.SizeChanged += OnViewportSizeChanged;
        }

        OnViewportSizeChanged();
    }

    public override void _ExitTree()
    {
        if (_viewport != null && IsInstanceValid(_viewport))
        {
            _viewport.SizeChanged -= OnViewportSizeChanged;
        }
        _viewport = null;
    }

    public override void _Process(double delta)
    {
        if (_shaderMaterial == null)
        {
            return;
        }

        _elapsedTime += (float)delta;
        if (_elapsedTime > 10000f)
        {
            _elapsedTime -= 10000f;
        }

        if (_camera != null)
        {
            Vector2 currentCamPos = _camera.GlobalPosition;
            Vector2 camDelta = currentCamPos - _prevCameraPos;
            _prevCameraPos = currentCamPos;

            // Накапливаем смещение по модулю 1.0, чтобы float не терял точность даже через часы игры
            _offsetFar.X = Mathf.PosMod(_offsetFar.X + (camDelta.X * FarParallaxSpeed) / FarTileSize, 1f);
            _offsetFar.Y = Mathf.PosMod(_offsetFar.Y + (camDelta.Y * FarParallaxSpeed) / FarTileSize, 1f);

            _offsetMid.X = Mathf.PosMod(_offsetMid.X + (camDelta.X * MidParallaxSpeed) / MidTileSize, 1f);
            _offsetMid.Y = Mathf.PosMod(_offsetMid.Y + (camDelta.Y * MidParallaxSpeed) / MidTileSize, 1f);

            _offsetNear.X = Mathf.PosMod(_offsetNear.X + (camDelta.X * NearParallaxSpeed) / NearTileSize, 1f);
            _offsetNear.Y = Mathf.PosMod(_offsetNear.Y + (camDelta.Y * NearParallaxSpeed) / NearTileSize, 1f);
        }

        _shaderMaterial.SetShaderParameter(ParamOffsetFar, _offsetFar);
        _shaderMaterial.SetShaderParameter(ParamOffsetMid, _offsetMid);
        _shaderMaterial.SetShaderParameter(ParamOffsetNear, _offsetNear);
        _shaderMaterial.SetShaderParameter(ParamTime, _elapsedTime);
    }

    /// <summary>
    /// Компенсирует сдвиг начала координат, чтобы фон не дёргался при Floating Origin.
    /// </summary>
    public void OnOriginShifted(Vector2 shift)
    {
        _prevCameraPos -= shift;
    }

    private void OnViewportSizeChanged()
    {
        if (_shaderMaterial == null)
        {
            return;
        }

        Vector2 size = GetViewportRect().Size;
        if (size.X > 0f && size.Y > 0f)
        {
            _shaderMaterial.SetShaderParameter(ParamViewportSize, size);
        }
    }
}
