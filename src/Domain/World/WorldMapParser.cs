namespace NovosHorizontes.Domain.World;

/// <summary>
/// Lê mapas em texto: uma linha por fileira e um caractere por célula.
/// ~ água, : areia, . grama, T floresta, ^ rocha, = vau.
/// </summary>
public static class WorldMapParser
{
    public static WorldMap Parse(string text)
    {
        var rows = text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        var width = rows[0].Length;
        if (width == 0)
        {
            throw new FormatException("O mapa está vazio.");
        }

        var terrain = new List<TerrainType>(width * rows.Length);
        for (var y = 0; y < rows.Length; y++)
        {
            if (rows[y].Length != width)
            {
                throw new FormatException(
                    $"Linha {y + 1}: esperadas {width} colunas, encontradas {rows[y].Length}.");
            }

            for (var x = 0; x < width; x++)
            {
                terrain.Add(ParseTerrain(rows[y][x], x, y));
            }
        }

        return new WorldMap(width, rows.Length, terrain);
    }

    private static TerrainType ParseTerrain(char symbol, int x, int y) => symbol switch
    {
        '~' => TerrainType.Water,
        ':' => TerrainType.Sand,
        '.' => TerrainType.Grass,
        'T' => TerrainType.Forest,
        '^' => TerrainType.Rock,
        '=' => TerrainType.Ford,
        _ => throw new FormatException($"Linha {y + 1}, coluna {x + 1}: terreno desconhecido '{symbol}'."),
    };
}
