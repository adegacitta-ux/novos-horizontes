using System;
using Godot;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>Desenha o mapa do domínio e informa qual célula está sob o cursor.</summary>
public partial class WorldView : Node2D
{
    private TileMapLayer _terrain = null!;
    private Line2D _cursor = null!;
    private WorldMap? _map;
    private GridPosition? _hovered;

    /// <summary>Disparado quando a célula sob o cursor muda; nulo quando ele sai do mapa.</summary>
    public event Action<GridPosition?>? HoveredCellChanged;

    /// <summary>Área do mapa em coordenadas globais.</summary>
    public Rect2 Bounds { get; private set; }

    public override void _Ready()
    {
        _terrain = GetNode<TileMapLayer>("Terrain");
        _cursor = GetNode<Line2D>("Cursor");
    }

    public void Render(WorldMap map)
    {
        _map = map;
        _terrain.Clear();
        foreach (var position in map.Positions())
        {
            _terrain.SetCell(ToCell(position), 0, AtlasCoords(map.GetTerrain(position)));
        }

        Bounds = CalculateBounds(map);
    }

    public override void _Process(double delta)
    {
        if (_map is null)
        {
            return;
        }

        var cell = _terrain.LocalToMap(_terrain.GetLocalMousePosition());
        var position = new GridPosition(cell.X, cell.Y);
        GridPosition? hovered = _map.Contains(position) ? position : null;
        if (hovered == _hovered)
        {
            return;
        }

        _hovered = hovered;
        _cursor.Visible = hovered is not null;
        if (hovered is { } current)
        {
            _cursor.Position = _terrain.MapToLocal(ToCell(current));
        }

        HoveredCellChanged?.Invoke(hovered);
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

    private static Vector2I AtlasCoords(TerrainType terrain) => terrain switch
    {
        TerrainType.Water => new Vector2I(0, 0),
        TerrainType.Sand => new Vector2I(1, 0),
        TerrainType.Grass => new Vector2I(2, 0),
        TerrainType.Forest => new Vector2I(3, 0),
        TerrainType.Rock => new Vector2I(4, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "Terreno sem imagem."),
    };
}
