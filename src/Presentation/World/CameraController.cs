using Godot;

namespace NovosHorizontes.Presentation.World;

/// <summary>Move a câmera por teclado ou arraste e aplica zoom em direção ao cursor.</summary>
public partial class CameraController : Camera2D
{
    private Rect2 _bounds;

    /// <summary>Velocidade em pixels de tela por segundo.</summary>
    [Export]
    public float PanSpeed { get; set; } = 700f;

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
    }

    public override void _Process(double delta)
    {
        var direction = Input.GetVector("camera_left", "camera_right", "camera_up", "camera_down");
        MoveTo(Position + (direction * PanSpeed * (float)delta / Zoom.X));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && Input.IsActionPressed("camera_drag"))
        {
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
