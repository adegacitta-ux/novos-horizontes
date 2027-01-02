using System;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.Survival;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// O mundo em 3D, que vive ao lado do 2D e mostra a mesma partida. Enquanto ele não faz tudo o que o 2D faz, o jogador escolhe
/// qual dos dois quer ver. É criado só quando alguém o liga.
/// </summary>
public partial class Stage3D : Node3D
{
    private readonly Island3D _island = new();
    private readonly Colony3D _colony = new();
    private readonly Sky3D _sky = new();
    private readonly Signs3D _signs = new();
    private readonly Rain3D _rain = new();
    private readonly Gulls3D _gulls = new();
    private readonly Plants3D _plants = new() { Name = "Plants" };
    private WorldView _world = null!;
    private ColonyView _view = null!;
    private Colony? _shown;
    private (int Trails, int Traffic) _trails = (-1, -1);
    private Color _cursorColor = Colors.White;

    public OrbitCamera Camera { get; } = new();

    private Ground3D Ground => _island.Ground;

    public void Build(WorldMap map, WorldView world, ColonyView view, Node overlay)
    {
        (_world, _view) = (world, view);
        foreach (var part in new Node[] { _sky, _island, _colony, _rain, _gulls, _plants, Camera })
        {
            AddChild(part);
        }

        overlay.AddChild(_signs);
        overlay.MoveChild(_signs, 0);
        _island.Render(map, world);
        Camera.Frame(Ground, map.Width, map.Height);
    }

    /// <summary>Desmonta o mundo, quando a partida aberta é de outra ilha.</summary>
    public void TearDown()
    {
        SetOn(false);
        foreach (var node in new Node[] { _signs, this })
        {
            // Sai já da cena, para o nome ficar livre para o próximo.
            node.GetParent().RemoveChild(node);
            node.QueueFree();
        }
    }

    /// <summary>Liga ou desliga; desligado, não gasta nada.</summary>
    public void SetOn(bool isOn)
    {
        Visible = isOn;
        _signs.Visible = isOn;
        Camera.Current = isOn;
        _view.Is3D = isOn;
        _view.Projection = isOn ? OnScreen : null;
        _world.Picker = isOn ? PickAt : null;
    }

    /// <summary>0: computador simples; 1: médio; 2: tudo ligado.</summary>
    public void SetQuality(int level)
    {
        _sky.SetQuality(level);
        _island.SetQuality(level);
        _colony.SetQuality(level);
        _rain.SetQuality(level);
        _plants.SetQuality(level);

        // Em computador simples, os modelos trocam mais cedo pela versão com menos detalhe.
        GetViewport().MeshLodThreshold = level switch { 0 => 3f, 1 => 1.5f, _ => 1f };
        var viewport = GetViewport();
        viewport.Scaling3DScale = level == 0 ? 0.75f : 1f;
        viewport.Msaa3D = level switch { 0 => Viewport.Msaa.Disabled, 1 => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Msaa4X };
    }

    public void Show(Colony colony)
    {
        _shown = colony;
        _trails = (-1, -1);
        _colony.Show(colony, _view, Ground);
    }

    /// <summary>Atualiza a cena depois de <see cref="ColonyView.Refresh"/>.</summary>
    /// <param name="day">De 0, amanhecer, a 1, anoitecer.</param>
    public void Refresh(float day, float night, float overcast, float autumn, float snow, bool isSnowing, (Vector2 Ground, float Height)? marker, double delta)
    {
        if (_shown is null)
        {
            return;
        }

        if (_trails != (_shown.TrailVersion, _shown.TrafficVersion))
        {
            _trails = (_shown.TrailVersion, _shown.TrafficVersion);
            _island.ShowTrails(_shown.IsTrail);
        }

        _island.RefreshMist(_view.Arrival?.Boat);
        _sky.SetTime(day, night, overcast, snow);
        _sky.SetReach(Camera.Distance);
        _island.SetWeather(autumn, snow, overcast);
        _island.SetSky(_sky.Horizon);
        Models3D.SetWeather(autumn, snow, isSnowing ? 0f : overcast);
        _view.SetZoom(33f / Camera.Distance);
        if (marker is { } place)
        {
            _colony.PutMarker(Ground.At(place.Ground, place.Height * Colony3D.PixelHeight));
        }

        _view.Gaze = (new Vector2(Camera.Focus.X, Camera.Focus.Z) / Ground3D.Cell, Mathf.Min(8f + (Camera.Distance * 0.6f), 26f));
        _plants.Refresh(_view.Landscape, Ground, snow);
        _colony.Refresh(night, delta);
        _rain.Refresh(isSnowing, _view, Ground, Camera, overcast, night);
        _gulls.Refresh(_view.Arrival is null ? Ground.At(_shown.Camp) : Camera.Focus, (float)_view.Clock, 1f - Mathf.Max(night, overcast));
        _island.ShowCursor(_world.IsCursorEnabled ? _world.PickUnderMouse()?.Cell : null, _cursorColor);
        _island.ShowSelection(_view.SelectionMark, ColonyView.SelectionColor);
        _island.ShowOrder(_view.OrderMark);
        _signs.Show(_colony.Signs, Camera);
    }

    /// <summary>Leva a câmera atrás de alguém, a partir do lugar dele no plano, e abre a mata na frente dele.</summary>
    public void Follow(Vector2 plane, double delta)
    {
        var place = Ground.At(plane);
        Camera.Margin = MarginNow;
        Camera.Follow(place, delta);
        Models3D.SetFocus(place + Vector3.Up, _view.Arrival is not null ? 0f : Mathf.Clamp(Camera.Distance * 0.11f, 0.9f, 2.6f));
    }

    public void JumpTo(Vector2 plane)
    {
        Camera.Margin = MarginNow;
        Camera.JumpTo(Ground.At(plane));
    }

    /// <summary>Na chegada, o barco começa fora do mapa.</summary>
    private float MarginNow => _view.Arrival is null ? 0f : 20f;

    public void ShowPlace(Vector2 plane) => Camera.ShowPlace(Ground.At(plane));

    public void PullBack(Vector2 plane, float distance) => Camera.PullBack(Ground.At(plane), distance);

    /// <summary>Onde a câmera olha, no plano do jogo, para os sons virem do lado certo.</summary>
    public Vector2 Listener => Ground.PlaneOf(Camera.Focus);

    public void SetCursorColor(Color color) => _cursorColor = color;

    public void SetGhost(BuildingKind? kind, GridPosition cell, bool isAllowed) => _colony.SetGhost(kind, cell, isAllowed);

    /// <summary>O que está em um ponto da tela, ou nulo fora do mapa.</summary>
    public Pick? PickAt(Vector2 screen)
    {
        if (_shown is null)
        {
            return null;
        }

        var (from, way) = (Camera.ProjectRayOrigin(screen), Camera.ProjectRayNormal(screen));
        var ground = Ground.Hit(from, way);
        GridPosition? cell = ground is { } at ? new(Mathf.RoundToInt(at.X / Ground3D.Cell), Mathf.RoundToInt(at.Z / Ground3D.Cell)) : null;
        if (InFront(_colony.Hit(from, way, _world.IsPickable)) is { } exact)
        {
            return exact;
        }

        if ((cell is not { } place || _view.IsBare(place)) && InFront(_colony.NearHit(from, way, _world.IsPickable)) is { } near)
        {
            return near;
        }

        return cell is { } bare && _shown.Map.Contains(bare) ? new Pick(bare) : null;

        Pick? InFront((Pick Pick, float Far)? hit) =>
            hit is { } thing && (ground is not { } floor || thing.Far < from.DistanceTo(floor)) ? thing.Pick : null;
    }

    private Vector2? OnScreen(Vector2 plane, float height)
    {
        var at = Ground.At(plane, height * Colony3D.PixelHeight);
        return Camera.IsPositionBehind(at) ? null : Camera.UnprojectPosition(at);
    }
}
