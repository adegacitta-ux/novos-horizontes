using System;
using Godot;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>Capim, flores e pedrinhas. É só decoração e só se desenha uma vez.</summary>
public partial class GroundDetails : Node2D
{
    private WorldMap? _map;
    private Func<GridPosition, Vector2> _toWorld = _ => Vector2.Zero;

    public void Show(WorldMap map, Func<GridPosition, Vector2> toWorld)
    {
        _map = map;
        _toWorld = toWorld;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_map is null)
        {
            return;
        }

        foreach (var cell in _map.Positions())
        {
            for (var i = 0; i < 2; i++)
            {
                if (DetailFor(_map.GetTerrain(cell), Sprites.Vary(cell.X, cell.Y, 10 + i, 20)) is not { } name)
                {
                    continue;
                }

                var offset = new Vector2(
                    Sprites.Vary(cell.X, cell.Y, 20 + i, 33) - 16, Sprites.Vary(cell.X, cell.Y, 30 + i, 15) - 7);
                var sprite = Sprites.Get(name);
                DrawTextureRect(sprite.Texture, sprite.At(_toWorld(cell) + offset), false);
            }
        }
    }

    private static string? DetailFor(TerrainType terrain, int roll) => (terrain, roll) switch
    {
        (TerrainType.Grass, < 4) => "tuft_a",
        (TerrainType.Grass, < 8) => "tuft_b",
        (TerrainType.Grass, 8) => "flowers_a",
        (TerrainType.Grass, 9) => "flowers_b",
        (TerrainType.Grass, 10) => "pebbles",
        (TerrainType.Forest, < 9) => "tuft_a",
        (TerrainType.Sand, < 2) => "pebbles",
        _ => null,
    };
}
