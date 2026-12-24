using System;
using Godot;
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

    private TileMapLayer _terrain = null!;
    private Line2D _cursor = null!;
    private Polygon2D _ground = null!;
    private WorldMap? _map;
    private GridPosition? _hovered;

    /// <summary>Disparado quando a célula sob o cursor muda; nulo quando ele sai do mapa.</summary>
    public event Action<GridPosition?>? HoveredCellChanged;

    /// <summary>Área do mapa em coordenadas globais.</summary>
    public Rect2 Bounds { get; private set; }

    /// <summary>Se a célula sob o cursor fica em destaque.</summary>
    public bool IsCursorEnabled { get; set; } = true;

    public override void _Ready()
    {
        _terrain = GetNode<TileMapLayer>("Terrain");
        _cursor = GetNode<Line2D>("Cursor");
        _ground = GetNode<Polygon2D>("Ground");
    }

    public void Render(WorldMap map)
    {
        _map = map;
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

        var hovered = CellUnderMouse();
        _cursor.Visible = IsCursorEnabled && hovered is not null;
        if (hovered == _hovered)
        {
            return;
        }

        _hovered = hovered;
        if (hovered is { } current)
        {
            _cursor.Position = _terrain.MapToLocal(ToCell(current));
        }

        HoveredCellChanged?.Invoke(hovered);
    }

    /// <summary>Centro da célula em coordenadas do mundo.</summary>
    public Vector2 ToWorld(GridPosition position) => _terrain.MapToLocal(ToCell(position));

    /// <summary>Célula sob o cursor, ou nulo fora do mapa.</summary>
    public GridPosition? CellUnderMouse() => CellAt(_terrain.GetLocalMousePosition());

    /// <summary>Célula em um ponto da tela, ou nulo fora do mapa.</summary>
    public GridPosition? CellAtScreen(Vector2 point) =>
        CellAt(_terrain.GetGlobalTransformWithCanvas().AffineInverse() * point);

    /// <summary>Cores do terreno, de 0 a 1: folhas secas do outono e neve do inverno.</summary>
    public void SetSeason(float autumn, float snow)
    {
        var material = (ShaderMaterial)_ground.Material;
        material.SetShaderParameter("autumn", autumn);
        material.SetShaderParameter("snow", snow);
        GetNode<GroundDetails>("Details").Modulate = new Color(1f, 1f - (autumn * 0.15f), 1f - (autumn * 0.4f), 1f - (snow * 0.85f));
    }

    public void SetCursorColor(Color color) => _cursor.DefaultColor = color;

    private void PaintGround(WorldMap map)
    {
        var cover = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgba8);
        foreach (var position in map.Positions())
        {
            var terrain = map.GetTerrain(position);
            var isGreen = terrain is TerrainType.Grass or TerrainType.Forest or TerrainType.Rock;
            cover.SetPixel(position.X, position.Y, new Color(
                terrain == TerrainType.Water ? 0f : 1f,
                isGreen ? 1f : 0f,
                terrain == TerrainType.Rock ? 1f : 0f,
                terrain == TerrainType.Forest ? 1f : 0f));
        }

        // Semente fixa: a ilha tem sempre a mesma aparência.
        var noise = new FastNoiseLite { Seed = 7, Frequency = 0.02f, FractalOctaves = 4 };
        var material = (ShaderMaterial)_ground.Material;
        material.SetShaderParameter("cover", ImageTexture.CreateFromImage(cover));
        material.SetShaderParameter("noise", ImageTexture.CreateFromImage(noise.GetSeamlessImage(256, 256)));
        material.SetShaderParameter("map_size", new Vector2(map.Width, map.Height));
        material.SetShaderParameter("origin", _terrain.MapToLocal(Vector2I.Zero));

        var area = Bounds.Grow(SeaMargin);
        _ground.Polygon =
        [
            area.Position, new Vector2(area.End.X, area.Position.Y),
            area.End, new Vector2(area.Position.X, area.End.Y),
        ];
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
