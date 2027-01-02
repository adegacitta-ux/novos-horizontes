using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>Capim, flores, pedrinhas e as plantas rentes ao chão de <see cref="Landscape"/>. É só decoração: cada pedaço do mapa se desenha uma vez e some com a câmera longe.</summary>
public partial class GroundDetails : Node2D
{
    /// <summary>Aproximação da câmera em que os detalhes somem e em que aparecem por inteiro.</summary>
    private const float HiddenZoom = 0.6f;
    private const float FullZoom = 0.9f;

    /// <summary>Lado, em células, de cada pedaço do chão; o Godot só envia à placa de vídeo os que aparecem na tela.</summary>
    private const int ChunkSize = 6;

    /// <summary>Cor que o shader do vento reconhece como o que não balança.</summary>
    private static readonly Color Still = new(1, 1, 0);

    private static readonly string[] StillOnes = ["pebbles", "mushrooms", "wrack", "driftwood"];

    public void Show(WorldMap map, Func<GridPosition, Vector2> toWorld)
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _strength = -1f;
        foreach (var old in GetChildren())
        {
            old.QueueFree();
        }

        foreach (var cells in map.Positions().GroupBy(p => (p.X / ChunkSize, p.Y / ChunkSize)))
        {
            var chunk = new Node2D { UseParentMaterial = true };
            chunk.Draw += () => DrawDetails(chunk, map, cells, toWorld);
            AddChild(chunk);
        }
    }

    private float _strength = -1f;
    private Func<GridPosition, bool> _isPaved = _ => false;
    private ILookup<GridPosition, Plant> _plants = Array.Empty<Plant>().ToLookup(p => p.Cell);

    /// <summary>Redesenha sem mato as células calçadas.</summary>
    public void Clear(Func<GridPosition, bool> isPaved)
    {
        _isPaved = isPaved;
        Redraw();
    }

    /// <summary>Troca as samambaias, os cogumelos e o capim de duna.</summary>
    public void SetPlants(IEnumerable<Plant> plants)
    {
        _plants = plants.Where(p => p.IsLow).ToLookup(p => p.Cell);
        Redraw();
    }

    private void Redraw()
    {
        foreach (var chunk in GetChildren().OfType<Node2D>())
        {
            chunk.QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        var strength = Mathf.Clamp(Mathf.InverseLerp(HiddenZoom, FullZoom, GetCanvasTransform().Scale.X), 0f, 1f);
        Visible = strength > 0f;
        if (strength == _strength)
        {
            return;
        }

        _strength = strength;
        foreach (var chunk in GetChildren().OfType<Node2D>())
        {
            chunk.SelfModulate = new Color(1, 1, 1, strength);
        }
    }

    private void DrawDetails(Node2D chunk, WorldMap map, IEnumerable<GridPosition> cells, Func<GridPosition, Vector2> toWorld)
    {
        var details = new List<(string Name, Vector2 At, float Size, bool IsTurned)>();
        foreach (var cell in cells.Where(c => !_isPaved(c)))
        {
            for (var i = 0; i < 5; i++)
            {
                if (DetailFor(map.GetTerrain(cell), Sprites.Vary(cell.X, cell.Y, 10 + i, 40)) is not { } name)
                {
                    continue;
                }

                var offset = new Vector2(
                    Sprites.Vary(cell.X, cell.Y, 20 + i, 33) - 16, Sprites.Vary(cell.X, cell.Y, 30 + i, 15) - 7);
                details.Add((name, toWorld(cell) + offset, 1f, false));
            }

            foreach (var plant in _plants[cell])
            {
                var aside = plant.At - new Vector2(cell.X, cell.Y);
                details.Add((plant.Model, toWorld(cell) + new Vector2((aside.X - aside.Y) * 32f, (aside.X + aside.Y) * 16f), plant.Size, IsTurned(plant)));
            }
        }

        // Desenhos iguais em seguida formam um só lote na placa de vídeo.
        foreach (var (name, at, size, isTurned) in details.OrderBy(d => d.Name, StringComparer.Ordinal))
        {
            var sprite = Sprites.Get(name);
            var place = sprite.At(at, size);
            if (isTurned)
            {
                // Largura negativa espelha o desenho; o ponto do chão continua no mesmo lugar.
                place = new Rect2((2f * at.X) - place.End.X, place.Position.Y, -place.Size.X, place.Size.Y);
            }

            chunk.DrawTextureRect(sprite.Texture, place, false, StillOnes.Any(still => name.StartsWith(still, StringComparison.Ordinal)) ? Still : Colors.White);
        }
    }

    /// <summary>O que é comprido acompanha a praia: espelhado, o desenho feito ao longo de um eixo do mapa fica ao longo do outro.</summary>
    private static bool IsTurned(Plant plant) =>
        (plant.Model.StartsWith("wrack", StringComparison.Ordinal) || plant.Model.StartsWith("driftwood", StringComparison.Ordinal)) && Mathf.Abs(Mathf.Sin(plant.Yaw)) > 0.707f;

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
