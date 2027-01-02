using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>
/// Desenha o mapa do domínio e informa qual célula está sob o cursor. O TileMapLayer fica invisível e serve
/// só para converter coordenadas; quem pinta o terreno é o shader do nó Ground.
/// </summary>
public partial class WorldView : Node2D
{
    /// <summary>Mar desenhado além do mapa, para a borda nunca aparecer.</summary>
    private const float SeaMargin = 2400f;

    /// <summary>Pontos da textura das trilhas por célula, e meia largura da faixa em células.</summary>
    private const int TrailDetail = 8;

    /// <summary>Meia largura do caminho mais vazio e do mais cheio, em células; entre os dois, a largura acompanha o movimento.</summary>
    private const float QuietRadius = 0.32f;
    private const float BusyRadius = 0.62f;

    /// <summary>Pontos da textura da costa por célula.</summary>
    private const int ShoreDetail = 6;

    /// <summary>Quanto o barco da chegada abre na neblina, em células.</summary>
    private const float BoatOpening = 9f;

    /// <summary>Quanta terra há em um vau: um pouco menos que na margem, para a água passar rasa por cima.</summary>
    private const float FordLand = 0.43f;

    private TileMapLayer _terrain = null!;
    private Line2D _cursor = null!;
    private Polygon2D _ground = null!;
    private Polygon2D _mist = null!;
    private WorldMap? _map;
    private Image _noise = null!;
    private Pick? _hovered;
    private Colony? _trailsOf;
    private int _trailVersion;
    private int _trafficVersion;
    private Landscape? _plantsOf;
    private int _plantVersion;

    /// <summary>Disparado quando muda o que está sob o cursor; nulo quando ele sai do mapa.</summary>
    public event Action<Pick?>? HoverChanged;

    /// <summary>Área do mapa em coordenadas globais.</summary>
    public Rect2 Bounds { get; private set; }

    /// <summary>Os lugares altos do mapa.</summary>
    public IReadOnlyList<GridPosition> Hills { get; private set; } = [];

    /// <summary>Raio, em células, da encosta de um lugar alto.</summary>
    public const float HillReach = 3.7f;

    /// <summary>Se a célula sob o cursor fica em destaque.</summary>
    public bool IsCursorEnabled { get; set; } = true;

    /// <summary>Outro jeito de achar o que está em um ponto da tela, usado quando o mundo aparece em 3D.</summary>
    public Func<Vector2, Pick?>? Picker { get; set; }

    /// <summary>O desenho que está em um ponto do mundo em 2D, na frente do chão.</summary>
    public Func<Vector2, Predicate<Thing>, Pick?>? Finder { get; set; }

    /// <summary>
    /// O que responde ao cursor na frente do chão. Quem está escolhendo um lugar aponta só para o chão: árvores e paredes
    /// não atrapalham.
    /// </summary>
    public Predicate<Thing> IsPickable { get; set; } = _ => true;

    public override void _Ready()
    {
        _terrain = GetNode<TileMapLayer>("Terrain");
        _cursor = GetNode<Line2D>("Cursor");
        _ground = GetNode<Polygon2D>("Ground");
        _mist = GetNode<Polygon2D>("Mist");
    }

    /// <param name="hills">Os lugares altos, que ganham luz de um lado e sombra do outro.</param>
    public void Render(WorldMap map, IReadOnlyList<GridPosition> hills)
    {
        (_map, Hills) = (map, hills);
        _terrain.Clear();
        foreach (var position in map.Positions())
        {
            _terrain.SetCell(ToCell(position), 0, Vector2I.Zero);
        }

        Bounds = CalculateBounds(map);
        PaintGround(map);
        GetNode<GroundDetails>("Details").Show(map, ToWorld);
    }

    public override void _Process(double delta)
    {
        if (_map is null)
        {
            return;
        }

        var hovered = PickUnderMouse();
        _cursor.Visible = IsCursorEnabled && hovered is not null;
        if (hovered == _hovered)
        {
            return;
        }

        _hovered = hovered;
        if (hovered is { } current)
        {
            _cursor.Position = _terrain.MapToLocal(ToCell(current.Cell));
        }

        HoverChanged?.Invoke(hovered);
    }

    /// <summary>Centro da célula em coordenadas do mundo.</summary>
    public Vector2 ToWorld(GridPosition position) => _terrain.MapToLocal(ToCell(position));

    /// <summary>O que está sob o cursor, ou nulo fora do mapa.</summary>
    public Pick? PickUnderMouse() => PickAtScreen(GetViewport().GetMousePosition());

    /// <summary>O que está em um ponto da tela, ou nulo fora do mapa. Igual para o clique e para o cursor.</summary>
    public Pick? PickAtScreen(Vector2 point)
    {
        if (Picker is { } pick)
        {
            return pick(point);
        }

        var place = _terrain.GetGlobalTransformWithCanvas().AffineInverse() * point;
        return Finder?.Invoke(place, IsPickable) ?? (CellAt(place) is { } cell ? new Pick(cell) : null);
    }

    /// <summary>Textura ou número que o chão em 2D usa, para o 3D partir do mesmo mapa.</summary>
    public Variant GroundParameter(string name) => ((ShaderMaterial)_ground.Material).GetShaderParameter(name);

    /// <summary>Cores do terreno, de 0 a 1: folhas secas do outono e neve do inverno.</summary>
    public void SetSeason(float autumn, float snow)
    {
        var material = (ShaderMaterial)_ground.Material;
        material.SetShaderParameter("autumn", autumn);
        material.SetShaderParameter("snow", snow);
        GetNode<GroundDetails>("Details").Modulate = new Color(1f, 1f - (autumn * 0.15f), 1f - (autumn * 0.4f), 1f - (snow * 0.85f));
    }

    /// <summary>O que já se conhece da ilha, para quem desenha.</summary>
    public Veil Veil { get; } = new();

    /// <summary>Mostra a neblina desta partida, já com tudo o que se conhece aberto.</summary>
    public void ShowVeil(Colony colony)
    {
        Veil.Show(colony);
        var material = (ShaderMaterial)_mist.Material;
        material.SetShaderParameter("seen", Veil.Texture);
        material.SetShaderParameter("map_size", new Vector2(_map!.Width, _map.Height));
        material.SetShaderParameter("origin", _terrain.MapToLocal(Vector2I.Zero));
        material.SetShaderParameter("noise", GroundParameter("noise"));
        AdvanceVeil(0);
    }

    /// <summary>A neblina recua do que apareceu. <paramref name="boat"/> é o barco da chegada, que abre caminho por ela.</summary>
    public void AdvanceVeil(double delta, Vector2? boat = null)
    {
        Veil.Advance(delta);
        _mist.Visible = !Veil.IsLifted;
        if (_mist.Visible)
        {
            var material = (ShaderMaterial)_mist.Material;
            material.SetShaderParameter("beyond", Veil.Beyond);
            material.SetShaderParameter("opening", OpeningAround(boat));
        }
    }

    /// <summary>Lugar em células e raio da abertura em volta do barco; raio 0 sem ele.</summary>
    public Vector3 OpeningAround(Vector2? boat)
    {
        if (boat is not { } at)
        {
            return Vector3.Zero;
        }

        var from = at - _terrain.MapToLocal(Vector2I.Zero);
        return new Vector3((from.X / 64f) + (from.Y / 32f), (from.Y / 32f) - (from.X / 64f), BoatOpening);
    }

    /// <summary>Refaz as trilhas quando alguma surge, some ou troca de importância.</summary>
    public void ShowTrails(Colony colony)
    {
        var isSameGround = ReferenceEquals(colony, _trailsOf) && colony.TrailVersion == _trailVersion;
        if (isSameGround && colony.TrafficVersion == _trafficVersion)
        {
            return;
        }

        (_trailsOf, _trailVersion, _trafficVersion) = (colony, colony.TrailVersion, colony.TrafficVersion);
        ((ShaderMaterial)_ground.Material).SetShaderParameter("trails", PaintTrails(colony));
        if (!isSameGround)
        {
            GetNode<GroundDetails>("Details").Clear(colony.IsPaved);
        }
    }

    /// <summary>Refaz as plantas rentes ao chão quando elas mudam.</summary>
    public void ShowPlants(Landscape landscape)
    {
        if (!ReferenceEquals(landscape, _plantsOf) || landscape.Version != _plantVersion)
        {
            (_plantsOf, _plantVersion) = (landscape, landscape.Version);
            GetNode<GroundDetails>("Details").SetPlants(landscape.Plants);
        }
    }

    /// <summary>Faixa macia que liga cada célula de trilha às vizinhas; no verde, só a parte calçada; no azul, o movimento.</summary>
    private static ImageTexture PaintTrails(Colony colony)
    {
        var (width, height) = (colony.Map.Width * TrailDetail, colony.Map.Height * TrailDetail);
        var pixels = new byte[width * height * 3];
        foreach (var cell in colony.Trails)
        {
            var links = new List<Vector2> { Vector2.Zero };
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    // Na diagonal, só liga direto quando não há como passar pelas células do lado.
                    var isNeeded = dx == 0 || dy == 0
                        || (!colony.IsTrail(new(cell.X + dx, cell.Y)) && !colony.IsTrail(new(cell.X, cell.Y + dy)));
                    if (isNeeded && colony.IsTrail(new(cell.X + dx, cell.Y + dy)))
                    {
                        links.Add(new Vector2(dx, dy));
                    }
                }
            }

            var here = BusynessOf(colony, cell);
            foreach (var link in links)
            {
                var there = BusynessOf(colony, new(cell.X + (int)link.X, cell.Y + (int)link.Y));
                for (var step = 0; step <= TrailDetail / 2; step++)
                {
                    Stamp(new Vector2(cell.X + 0.5f, cell.Y + 0.5f) + (link * step / TrailDetail), colony.IsPaved(cell), Mathf.Lerp(here, there, (float)step / TrailDetail));
                }
            }
        }

        using var image = Image.CreateFromData(width, height, false, Image.Format.Rgb8, pixels);
        return ImageTexture.CreateFromImage(image);

        void Stamp(Vector2 cell, bool isPaved, float busyness)
        {
            var radius = Mathf.Lerp(QuietRadius, BusyRadius, busyness);
            var center = cell * TrailDetail;
            var reach = Mathf.CeilToInt(radius * TrailDetail) + 1;
            for (var y = (int)center.Y - reach; y <= center.Y + reach; y++)
            {
                for (var x = (int)center.X - reach; x <= center.X + reach; x++)
                {
                    var distance = new Vector2(x + 0.5f, y + 0.5f).DistanceTo(center) / TrailDetail;
                    var value = 1f - Mathf.Clamp(distance / radius, 0f, 1f);
                    if (value <= 0f || x < 0 || y < 0 || x >= width || y >= height)
                    {
                        continue;
                    }

                    var at = ((y * width) + x) * 3;
                    var strength = (byte)(value * 255f);
                    if (strength >= pixels[at])
                    {
                        (pixels[at], pixels[at + 2]) = (strength, (byte)(busyness * 255f));
                    }

                    if (isPaved && strength > pixels[at + 1])
                    {
                        pixels[at + 1] = strength;
                    }
                }
            }
        }
    }

    /// <summary>O movimento de um caminho, de 0 a 1. O de partida antiga, ainda sem medida, fica no meio.</summary>
    private static float BusynessOf(Colony colony, GridPosition cell) =>
        colony.TrafficOf(cell) is { } steps ? Mathf.Clamp(steps / (2f * colony.Rules.Trails.MainSteps), 0f, 1f) : 0.35f;

    public void SetCursorColor(Color color) => _cursor.DefaultColor = color;

    /// <summary>
    /// Quanta terra há no ponto, de 0 (água) a 1, com a mesma beira irregular que ground.gdshader desenha.
    /// A margem fica em 0,5.
    /// </summary>
    public float LandAt(Vector2 world)
    {
        var from = world - _terrain.MapToLocal(Vector2I.Zero);
        var cell = new Vector2((from.X / 64f) + (from.Y / 32f), (from.Y / 32f) - (from.X / 64f));
        var bend = new Vector2(NoiseAt(cell * 0.045f), NoiseAt((cell * 0.045f) + (Vector2.One * 0.37f))) - (Vector2.One * 0.5f);
        var ripple = new Vector2(NoiseAt((cell * 0.16f) + (Vector2.One * 0.11f)), NoiseAt((cell * 0.16f) + (Vector2.One * 0.63f))) - (Vector2.One * 0.5f);
        return Smooth(cell + (bend * 0.9f) + (ripple * 0.35f), IsLand);

        float IsLand(int x, int y) => LandIn(_map!.GetTerrain(
            new GridPosition(Math.Clamp(x, 0, _map.Width - 1), Math.Clamp(y, 0, _map.Height - 1))));
    }

    private static float LandIn(TerrainType terrain) => terrain switch { TerrainType.Water => 0f, TerrainType.Ford => FordLand, _ => 1f };

    /// <summary>Lê o ruído como a placa de vídeo: repetido e suave entre os pontos.</summary>
    private float NoiseAt(Vector2 at)
    {
        var size = _noise.GetSize();
        return Smooth((at * size) - (Vector2.One * 0.5f), (x, y) => _noise.GetPixel(Mathf.PosMod(x, size.X), Mathf.PosMod(y, size.Y)).R);
    }

    private static float Smooth(Vector2 at, Func<int, int, float> read)
    {
        var corner = at.Floor();
        var part = at - corner;
        var (x, y) = ((int)corner.X, (int)corner.Y);
        return Mathf.Lerp(Mathf.Lerp(read(x, y), read(x + 1, y), part.X), Mathf.Lerp(read(x, y + 1), read(x + 1, y + 1), part.X), part.Y);
    }

    private void PaintGround(WorldMap map)
    {
        using var cover = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgba8);
        foreach (var position in map.Positions())
        {
            var terrain = map.GetTerrain(position);
            var isGreen = terrain is TerrainType.Grass or TerrainType.Forest or TerrainType.Rock;
            cover.SetPixel(position.X, position.Y, new Color(
                LandIn(terrain),
                isGreen ? 1f : 0f,
                terrain == TerrainType.Rock ? 1f : 0f,
                terrain == TerrainType.Forest ? 1f : 0f));
        }

        // Semente fixa: a ilha tem sempre a mesma aparência.
        var noise = new FastNoiseLite { Seed = 7, Frequency = 0.02f, FractalOctaves = 4 };
        var material = (ShaderMaterial)_ground.Material;
        material.SetShaderParameter("cover", ImageTexture.CreateFromImage(cover));
        material.SetShaderParameter("shore", PaintShore(map));
        material.SetShaderParameter("edges", PaintEdges(map));
        _noise = noise.GetSeamlessImage(256, 256);
        material.SetShaderParameter("noise", ImageTexture.CreateFromImage(_noise));
        material.SetShaderParameter("map_size", new Vector2(map.Width, map.Height));
        material.SetShaderParameter("origin", _terrain.MapToLocal(Vector2I.Zero));
        material.SetShaderParameter("hill", Hills.Count > 0 ? new Vector3(Hills[0].X, Hills[0].Y, HillReach) : Vector3.Zero);

        var area = Bounds.Grow(SeaMargin);
        _ground.Polygon =
        [
            area.Position, new Vector2(area.End.X, area.Position.Y),
            area.End, new Vector2(area.Position.X, area.End.Y),
        ];
        _mist.Polygon = _ground.Polygon;
    }

    /// <summary>Quanta mata (vermelho) e quanta areia (verde) há em volta de cada célula, para uma borda entrar pela outra.</summary>
    private static ImageTexture PaintEdges(WorldMap map)
    {
        const int Reach = 2;
        using var image = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rg8);
        foreach (var cell in map.Positions())
        {
            var (forest, sand, whole) = (0f, 0f, 0f);
            for (var dy = -Reach; dy <= Reach; dy++)
            {
                for (var dx = -Reach; dx <= Reach; dx++)
                {
                    var near = new GridPosition(cell.X + dx, cell.Y + dy);
                    var weight = Mathf.Exp(-((dx * dx) + (dy * dy)) / 2.4f);
                    whole += weight;
                    if (map.Contains(near))
                    {
                        var terrain = map.GetTerrain(near);
                        forest += terrain == TerrainType.Forest ? weight : 0f;
                        sand += terrain == TerrainType.Sand ? weight : 0f;
                    }
                }
            }

            image.SetPixel(cell.X, cell.Y, new Color(forest / whole, sand / whole, 0f));
        }

        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>
    /// Média de terra em dois anéis em volta de cada ponto, para o mar clarear perto da praia. Feita uma vez aqui,
    /// poupa 16 leituras por ponto da tela a cada quadro.
    /// </summary>
    private static ImageTexture PaintShore(WorldMap map)
    {
        using var image = Image.CreateEmpty(map.Width * ShoreDetail, map.Height * ShoreDetail, false, Image.Format.R8);
        for (var y = 0; y < image.GetHeight(); y++)
        {
            for (var x = 0; x < image.GetWidth(); x++)
            {
                var cell = (new Vector2(x + 0.5f, y + 0.5f) / ShoreDetail) - new Vector2(0.5f, 0.5f);
                var land = 0f;
                for (var i = 0; i < 8; i++)
                {
                    var around = Vector2.Right.Rotated(i * Mathf.Pi / 4f);
                    land += LandAt(cell + (around * 1.3f)) + LandAt(cell + (around * 2.8f));
                }

                image.SetPixel(x, y, new Color(land / 16f, 0, 0));
            }
        }

        return ImageTexture.CreateFromImage(image);

        // Suave entre os centros das células, como a placa de vídeo lê a textura do terreno.
        float LandAt(Vector2 cell)
        {
            var corner = cell.Floor();
            var part = cell - corner;
            var (x, y) = ((int)corner.X, (int)corner.Y);
            return Mathf.Lerp(
                Mathf.Lerp(IsLand(x, y), IsLand(x + 1, y), part.X),
                Mathf.Lerp(IsLand(x, y + 1), IsLand(x + 1, y + 1), part.X),
                part.Y);
        }

        float IsLand(int x, int y) => LandIn(map.GetTerrain(
            new GridPosition(Math.Clamp(x, 0, map.Width - 1), Math.Clamp(y, 0, map.Height - 1))));
    }

    private GridPosition? CellAt(Vector2 local)
    {
        var cell = _terrain.LocalToMap(local);
        var position = new GridPosition(cell.X, cell.Y);
        return _map is not null && _map.Contains(position) ? position : null;
    }

    private Rect2 CalculateBounds(WorldMap map)
    {
        var tile = (Vector2)_terrain.TileSet.TileSize;
        var center = new Rect2(_terrain.MapToLocal(Vector2I.Zero), Vector2.Zero);
        var bounds = center
            .Expand(_terrain.MapToLocal(new Vector2I(map.Width - 1, 0)))
            .Expand(_terrain.MapToLocal(new Vector2I(0, map.Height - 1)))
            .Expand(_terrain.MapToLocal(new Vector2I(map.Width - 1, map.Height - 1)));
        return new Rect2(bounds.Position - (tile / 2), bounds.Size + tile);
    }

    private static Vector2I ToCell(GridPosition position) => new(position.X, position.Y);
}
