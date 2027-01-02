using System;
using Godot;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Câmera que gira em volta de quem o jogador acompanha. A roda aproxima, e o botão do meio ou as teclas de girar giram.
/// </summary>
public partial class OrbitCamera : Camera3D
{
    private const float NearLimit = 4.5f;
    private const float FarLimit = 75f;

    /// <summary>Graus por ponto de arraste, e por segundo com as teclas.</summary>
    private const float TurnPerPixel = 0.28f;
    private const float TurnPerSecond = 95f;

    private Ground3D _ground = null!;
    private Vector3 _limit;
    private bool _isDetached;

    /// <summary>Lugar pedido, enquanto a câmera ainda desliza até ele.</summary>
    private Vector3? _place;
    private float _distance = 21f;
    private float _wanted = 21f;
    private float _tilt = 38f;

    /// <summary>Ponto do mundo que fica parado na tela enquanto a câmera se aproxima ou se afasta.</summary>
    private Vector3 _anchor;

    /// <summary>Parte da rapidez normal com que a câmera se move; menor na despedida.</summary>
    private const float FarewellPace = 0.09f;
    private float _pace = 1f;

    /// <summary>Ponto que a câmera olha.</summary>
    public Vector3 Focus { get; private set; }

    /// <summary>Giro em graus; no começo, "para cima" na tela é a mesma diagonal do 2D.</summary>
    public float Turn { get; private set; } = 45f;

    public float Distance => _distance;

    public float FollowSpeed { get; set; } = 6f;

    /// <summary>Quanto a câmera pode passar da borda do mapa, em metros; a chegada começa em mar aberto.</summary>
    public float Margin { get; set; }

    public void Frame(Ground3D ground, int width, int height)
    {
        _ground = ground;
        _limit = new Vector3(width, 0, height) * Ground3D.Cell;
        (Fov, Near, Far) = (36f, 0.25f, 900f);
    }

    public void JumpTo(Vector3 target)
    {
        (_isDetached, _pace, _wanted) = (false, 1f, _distance);
        MoveTo(target);
        Aim();
    }

    /// <summary>Desliza até um lugar e fica nele até o jogador pedir para voltar ao fundador.</summary>
    public void ShowPlace(Vector3 target) => (_isDetached, _place) = (true, WithinLimits(target));

    /// <summary>Afasta-se devagar até ver o lugar inteiro. A roda, o arraste e o giro continuam valendo.</summary>
    public void PullBack(Vector3 place, float distance)
    {
        ShowPlace(place);
        (_pace, _wanted, _anchor) = (FarewellPace, Mathf.Max(distance, _distance), Focus);
    }

    /// <summary>Chega perto do que olha, ou volta à distância que havia.</summary>
    public void ZoomTo(float distance) => (_wanted, _anchor) = (Mathf.Clamp(distance, NearLimit, FarLimit), Focus);

    public void Recenter() => _isDetached = false;

    public void Follow(Vector3 target, double delta)
    {
        var before = _distance;
        _distance = Mathf.Lerp(_distance, _wanted, Motion.IsReduced ? 1f : 1f - Mathf.Exp(-12f * _pace * (float)delta));

        // Mantém o mesmo ponto do mundo sob o cursor, como no 2D.
        MoveTo(_anchor + ((Focus - _anchor) * (_distance / before)));
        if ((_isDetached ? _place : target) is { } goal)
        {
            MoveTo(Focus.Lerp(goal, Motion.IsReduced ? 1f : 1f - Mathf.Exp(-FollowSpeed * _pace * (float)delta)));
            if (_isDetached && Focus.DistanceTo(goal) < 0.02f)
            {
                _place = null;
            }
        }

        Aim();
    }

    /// <summary>Ponto de vista escolhido, para a abertura de uma cena e para as imagens de conferência.</summary>
    public void Look(float turn, float tilt, float distance)
    {
        (Turn, _tilt, _distance, _wanted) = (turn, tilt, distance, distance);
        Aim();
    }

    /// <summary>Anda um tanto, em pontos da tela, e fica ali até o jogador pedir para voltar ao fundador.</summary>
    public void Pan(Vector2 pixels)
    {
        (_isDetached, _place) = (true, null);
        var way = new Vector3(pixels.X, 0, pixels.Y).Rotated(Vector3.Up, Mathf.DegToRad(Turn));
        MoveTo(Focus + (way * _distance * 0.0011f));
    }

    public override void _Process(double delta)
    {
        // Quem escreve um nome não gira a câmera.
        if (!Current || GetViewport().GuiGetFocusOwner() is LineEdit)
        {
            return;
        }

        var spin = (Input.IsActionPressed("camera_turn_left") ? 1f : 0f) - (Input.IsActionPressed("camera_turn_right") ? 1f : 0f);
        if (spin != 0f)
        {
            Turn = Mathf.PosMod(Turn + (spin * TurnPerSecond * (float)delta), 360f);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Current)
        {
            return;
        }

        if (@event is InputEventMouseMotion turning && Input.IsActionPressed("camera_orbit"))
        {
            Turn = Mathf.PosMod(Turn - (turning.Relative.X * TurnPerPixel), 360f);
            _tilt = Mathf.Clamp(_tilt + (turning.Relative.Y * TurnPerPixel * 0.7f), 8f, 82f);
        }
        else if (@event.IsActionPressed("camera_zoom_in"))
        {
            ZoomBy(1f / 1.15f, @event);
        }
        else if (@event.IsActionPressed("camera_zoom_out"))
        {
            ZoomBy(1.15f, @event);
        }
    }

    private void ZoomBy(float factor, InputEvent wheel)
    {
        _pace = 1f;
        _wanted = Mathf.Clamp(_wanted * factor, NearLimit, FarLimit);

        // O ponto sob o cursor, na altura para a qual a câmera olha; acima do horizonte não há um, e vale o centro.
        // Um botão da tela também vale o centro, porque o cursor está sobre ele, e não sobre o que se quer ver.
        var mouse = wheel switch
        {
            InputEventMouse { Position: var at } => at,
            InputEventAction => GetViewport().GetVisibleRect().Size / 2,
            _ => GetViewport().GetMousePosition(),
        };
        var level = new Plane(Vector3.Up, Position.Y - (Basis.Z.Y * _distance));
        _anchor = level.IntersectsRay(ProjectRayOrigin(mouse), ProjectRayNormal(mouse)) is { } hit && hit.DistanceTo(Focus) < _distance * 2f
            ? hit with { Y = Focus.Y }
            : Focus;
    }

    private void MoveTo(Vector3 place) => Focus = WithinLimits(place);

    private Vector3 WithinLimits(Vector3 place) =>
        new(Math.Clamp(place.X, -Margin, _limit.X + Margin), place.Y, Math.Clamp(place.Z, -Margin, _limit.Z + Margin));

    private void Aim()
    {
        // De perto olha para o peito das pessoas; de longe, para o chão.
        var target = new Vector3(Focus.X, Mathf.Max(_ground.HeightAt(Focus.X, Focus.Z), 0f) + 1f, Focus.Z);
        Rotation = new Vector3(Mathf.DegToRad(-_tilt), Mathf.DegToRad(Turn), 0);
        var place = target + (Basis.Z * _distance);
        Position = place with { Y = Mathf.Max(place.Y, Mathf.Max(_ground.HeightAt(place.X, place.Z), 0f) + 0.8f) };
        if (Position.Y > place.Y)
        {
            LookAt(target);
        }
    }
}
