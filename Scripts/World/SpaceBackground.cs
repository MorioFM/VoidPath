using Godot;

namespace VoidPath.World;

/// <summary>
/// Управляет бесконечным зацикленным фоном с 3 слоями параллакса через шейдер.
/// Работает без аллокаций и совместим со сдвигом начала координат (FloatingOrigin).
/// </summary>
public partial class SpaceBackground : ColorRect
{
    private static readonly StringName ParamNoiseTex = new("u_noise_tex");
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
        if (_shaderMaterial != null)
        {
            _shaderMaterial.SetShaderParameter(ParamNoiseTex, GenerateSeamlessSpaceTexture(256));
        }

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

    /// <summary>
    /// Однократно при запуске генерирует бесшовную текстуру для туманностей и ближней пыли.
    /// </summary>
    private static ImageTexture GenerateSeamlessSpaceTexture(int size)
    {
        Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgb8);
        float invSize = 1f / size;

        for (int y = 0; y < size; y++)
        {
            float v = y * invSize * Mathf.Tau;
            for (int x = 0; x < size; x++)
            {
                float u = x * invSize * Mathf.Tau;

                // Периодические гармоники (100% бесшовные по краям тайла)
                float r = 0.5f
                    + 0.24f * Mathf.Sin(u + 0.4f * Mathf.Cos(v))
                    + 0.16f * Mathf.Cos(2f * v - u + 0.8f)
                    + 0.10f * Mathf.Sin(3f * u + 2f * v);

                float g = 0.5f
                    + 0.25f * Mathf.Cos(v + 0.5f * Mathf.Sin(u))
                    + 0.15f * Mathf.Sin(2f * u + v + 1.3f)
                    + 0.10f * Mathf.Cos(3f * v - 2f * u);

                // Мелкая высокочастотная пыль в канале B
                float b = 0.5f
                    + 0.22f * Mathf.Sin(4f * u + 3f * v + Mathf.Cos(2f * u))
                    + 0.18f * Mathf.Cos(5f * v - 4f * u)
                    + 0.10f * Mathf.Sin(7f * u + 6f * v);

                img.SetPixel(x, y, new Color(
                    Mathf.Clamp(r, 0f, 1f),
                    Mathf.Clamp(g, 0f, 1f),
                    Mathf.Clamp(b, 0f, 1f)
                ));
            }
        }

        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
}

