using Godot;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation;

/// <summary>Cena de entrada: carrega o mapa e liga mundo, câmera e interface.</summary>
public partial class Main : Node
{
    private WorldMap _map = null!;
    private Label _cellInfo = null!;

    [Export(PropertyHint.File, "*.txt")]
    public string MapPath { get; set; } = "res://data/maps/prototype_island.txt";

    public override void _Ready()
    {
        _cellInfo = GetNode<Label>("%CellInfo");
        _map = WorldMapParser.Parse(ReadText(MapPath));

        var world = GetNode<WorldView>("World");
        world.HoveredCellChanged += ShowCellInfo;
        world.Render(_map);
        GetNode<CameraController>("Camera").Frame(world.Bounds);

        ShowCellInfo(null);
        GD.Print($"Mapa carregado: {_map.Width}x{_map.Height}");
    }

    private static string ReadText(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read)
            ?? throw new System.IO.IOException($"Não foi possível abrir {path}: {FileAccess.GetOpenError()}");
        return file.GetAsText();
    }

    private void ShowCellInfo(GridPosition? position) =>
        _cellInfo.Text = position is { } cell
            ? $"{TerrainName(_map.GetTerrain(cell))}  ({cell.X}, {cell.Y})"
            : "Fora do mapa";

    private static string TerrainName(TerrainType terrain) => terrain switch
    {
        TerrainType.Water => "Água",
        TerrainType.Sand => "Areia",
        TerrainType.Grass => "Grama",
        TerrainType.Forest => "Floresta",
        TerrainType.Rock => "Rocha",
        _ => terrain.ToString(),
    };
}
