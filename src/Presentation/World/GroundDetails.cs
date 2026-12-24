using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>Capim, flores e pedrinhas. É só decoração: cada pedaço do mapa se desenha uma vez e some com a câmera longe.</summary>
public partial class GroundDetails : Node2D
{
    /// <summary>Aproximação da câmera em que os detalhes somem e em que aparecem por inteiro.</summary>
    private const float HiddenZoom = 0.6f;
    private const float FullZoom = 0.9f;

    /// <summary>Lado, em células, de cada pedaço do chão; o Godot só envia à placa de vídeo os que aparecem na tela.</summary>
    private const int ChunkSize = 6;

    public void Show(WorldMap map, Func<GridPosition, Vector2> toWorld)
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        foreach (var old in GetChildren())
        {
            old.QueueFree();
        }

        foreach (var cells in map.Positions().GroupBy(p => (p.X / ChunkSize, p.Y / ChunkSize)))
        {
            var chunk = new Node2D();
            chunk.Draw += () => DrawDetails(chunk, map, cells, toWorld);
            AddChild(chunk);
        }
    }

    public override void _Process(double delta)
    {
        var strength = Mathf.Clamp(Mathf.InverseLerp(HiddenZoom, FullZoom, GetCanvasTransform().Scale.X), 0f, 1f);
        Visible = strength > 0f;
        foreach (var chunk in GetChildren().OfType<Node2D>())
        {
            chunk.SelfModulate = new Color(1, 1, 1, strength);
        }
    }

    private static void DrawDetails(Node2D chunk, WorldMap map, IEnumerable<GridPosition> cells, Func<GridPosition, Vector2> toWorld)
    {
        foreach (var cell in cells)
        {
            for (var i = 0; i < 5; i++)
            {
                if (DetailFor(map.GetTerrain(cell), Sprites.Vary(cell.X, cell.Y, 10 + i, 40)) is not { } name)
                {
                    continue;
                }

                var offset = new Vector2(
                    Sprites.Vary(cell.X, cell.Y, 20 + i, 33) - 16, Sprites.Vary(cell.X, cell.Y, 30 + i, 15) - 7);
                var sprite = Sprites.Get(name);
                chunk.DrawTextureRect(sprite.Texture, sprite.At(toWorld(cell) + offset), false);
            }
        }
    }

    private static string? DetailFor(TerrainType terrain, int roll) => (terrain, roll) switch
    {
        (TerrainType.Grass, < 11) => "tuft_a",
        (TerrainType.Grass, < 20) => "tuft_b",
        (TerrainType.Grass, 20) => "flowers_a",
        (TerrainType.Grass, 21) => "flowers_b",
        (TerrainType.Grass, 22 or 23) => "pebbles",
        (TerrainType.Forest, < 18) => "tuft_a",
        (TerrainType.Sand, < 2) => "pebbles",
        _ => null,
    };
}
