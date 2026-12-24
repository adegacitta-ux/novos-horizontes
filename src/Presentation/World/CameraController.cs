using Godot;

namespace NovosHorizontes.Presentation.World;

/// <summary>Segue o fundador, aceita arraste e aplica zoom em direção ao cursor.</summary>
public partial class CameraController : Camera2D
{
    private Rect2 _bounds;
    private bool _isDetached;

    /// <summary>Rapidez com que a câmera alcança o alvo; maior é mais rápido.</summary>
    [Export]
    public float FollowSpeed { get; set; } = 6f;

    /// <summary>Aproximação no início da partida.</summary>
    [Export]
    public float StartZoom { get; set; } = 1.5f;

    [Export]
    public float ZoomStep { get; set; } = 1.15f;

    [Export]
    public float MinZoom { get; set; } = 0.4f;

    [Export]
    public float MaxZoom { get; set; } = 3f;

    /// <summary>Centraliza a câmera e limita seu centro à área informada.</summary>
    public void Frame(Rect2 bounds)
    {
        _bounds = bounds;
        Position = bounds.GetCenter();
        Zoom = new Vector2(StartZoom, StartZoom);
    }

    /// <summary>Vai direto ao alvo e passa a segui-lo.</summary>
    public void JumpTo(Vector2 target)
    {
        _isDetached = false;
        MoveTo(target);
    }

    /// <summary>Mostra um lugar e fica nele até o fundador andar.</summary>
    public void ShowPlace(Vector2 target)
    {
        _isDetached = true;
        MoveTo(target);
    }

    /// <summary>Volta a seguir o alvo depois de um arraste.</summary>
    public void Recenter() => _isDetached = false;

    /// <summary>Aproxima a câmera do alvo, a menos que o jogador a tenha arrastado.</summary>
    public void Follow(Vector2 target, double delta)
    {
        if (!_isDetached)
        {
            MoveTo(Position.Lerp(target, 1f - Mathf.Exp(-FollowSpeed * (float)delta)));
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && Input.IsActionPressed("camera_drag"))
        {
            _isDetached = true;
            MoveTo(Position - (motion.Relative / Zoom.X));
        }
        else if (@event.IsActionPressed("camera_zoom_in"))
        {
            ZoomBy(ZoomStep);
        }
        else if (@event.IsActionPressed("camera_zoom_out"))
        {
            ZoomBy(1f / ZoomStep);
        }
    }

    private void ZoomBy(float factor)
    {
        var oldZoom = Zoom.X;
        var newZoom = Mathf.Clamp(oldZoom * factor, MinZoom, MaxZoom);

        // Mantém o mesmo ponto do mundo sob o cursor.
        var cursorFromCenter = GetViewport().GetMousePosition() - (GetViewportRect().Size / 2);
        Zoom = new Vector2(newZoom, newZoom);
        MoveTo(Position + (cursorFromCenter / oldZoom) - (cursorFromCenter / newZoom));
    }

    private void MoveTo(Vector2 position) => Position = position.Clamp(_bounds.Position, _bounds.End);
}
