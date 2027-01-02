using Godot;

namespace NovosHorizontes.Presentation.World;

/// <summary>Segue o fundador até o jogador levá-la a outro lugar, e aplica zoom em direção ao cursor.</summary>
public partial class CameraController : Camera2D
{
    private Rect2 _bounds;
    private bool _isDetached;

    /// <summary>Lugar pedido, enquanto a câmera ainda desliza até ele.</summary>
    private Vector2? _place;

    /// <summary>Aproximação pedida, e o ponto da tela, a partir do centro, que fica parado até ela chegar.</summary>
    private float _wanted;
    private Vector2 _anchor;

    /// <summary>Parte da rapidez normal com que a câmera se move; menor na despedida.</summary>
    private const float FarewellPace = 0.09f;
    private float _pace = 1f;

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
    public float MaxZoom { get; set; } = 4f;

    /// <summary>Rapidez com que a aproximação chega ao que a roda pediu.</summary>
    [Export]
    public float ZoomSpeed { get; set; } = 14f;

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
        (_isDetached, _pace, _wanted) = (false, 1f, 0f);
        MoveTo(target);
    }

    /// <summary>Desliza até um lugar e fica nele até o jogador pedir para voltar ao fundador.</summary>
    public void ShowPlace(Vector2 target) => (_isDetached, _place) = (true, target.Clamp(_bounds.Position, _bounds.End));

    /// <summary>Afasta-se devagar até ver o lugar inteiro. A roda e o arraste continuam valendo.</summary>
    public void PullBack(Vector2 place, float zoom)
    {
        ShowPlace(place);
        (_pace, _wanted, _anchor) = (FarewellPace, Mathf.Min(zoom, Zoom.X), Vector2.Zero);
    }

    /// <summary>Chega perto de um lugar, ou volta à aproximação que havia.</summary>
    public void ZoomTo(float zoom) => (_wanted, _anchor) = (Mathf.Clamp(zoom, MinZoom, MaxZoom), Vector2.Zero);

    /// <summary>Volta a seguir o alvo depois de um arraste.</summary>
    public void Recenter() => _isDetached = false;

    /// <summary>Aproxima a câmera do lugar pedido ou do alvo, a menos que o jogador a tenha arrastado.</summary>
    public void Follow(Vector2 target, double delta)
    {
        if ((_isDetached ? _place : target) is not { } goal)
        {
            return;
        }

        MoveTo(Position.Lerp(goal, Motion.IsReduced ? 1f : 1f - Mathf.Exp(-FollowSpeed * _pace * (float)delta)));
        if (_isDetached && Position.DistanceTo(goal) < 0.5f)
        {
            _place = null;
        }
    }

    /// <summary>Anda um tanto, em pontos da tela, e fica ali até o jogador pedir para voltar ao fundador.</summary>
    public void Pan(Vector2 pixels)
    {
        (_isDetached, _place) = (true, null);
        MoveTo(Position + (pixels / Zoom.X));
    }

    public override void _Process(double delta)
    {
        if (_wanted == 0f)
        {
            return;
        }

        var next = Mathf.Lerp(Zoom.X, _wanted, Motion.IsReduced ? 1f : 1f - Mathf.Exp(-ZoomSpeed * _pace * (float)delta));
        if (Mathf.Abs(next - _wanted) < _wanted * 0.002f)
        {
            (next, _wanted) = (_wanted, 0f);
        }

        // Mantém o mesmo ponto do mundo sob o cursor.
        var oldZoom = Zoom.X;
        Zoom = new Vector2(next, next);
        MoveTo(Position + (_anchor / oldZoom) - (_anchor / next));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("camera_zoom_in"))
        {
            ZoomBy(ZoomStep, @event);
        }
        else if (@event.IsActionPressed("camera_zoom_out"))
        {
            ZoomBy(1f / ZoomStep, @event);
        }
    }

    private void ZoomBy(float factor, InputEvent source)
    {
        _pace = 1f;
        _wanted = Mathf.Clamp((_wanted == 0f ? Zoom.X : _wanted) * factor, MinZoom, MaxZoom);

        // Um botão da tela aproxima do centro, porque o cursor está sobre ele, e não sobre o que se quer ver.
        _anchor = source is InputEventAction ? Vector2.Zero : GetViewport().GetMousePosition() - (GetViewportRect().Size / 2);
    }

    private void MoveTo(Vector2 position) => Position = position.Clamp(_bounds.Position, _bounds.End);
}
