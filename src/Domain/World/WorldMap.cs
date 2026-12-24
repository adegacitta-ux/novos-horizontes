namespace NovosHorizontes.Domain.World;

/// <summary>Terreno do mundo em uma grade retangular.</summary>
public sealed class WorldMap
{
    private readonly TerrainType[] _terrain;

    public WorldMap(int width, int height, IReadOnlyCollection<TerrainType> terrain)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (terrain.Count != width * height)
        {
            throw new ArgumentException(
                $"Esperadas {width * height} células, recebidas {terrain.Count}.", nameof(terrain));
        }

        Width = width;
        Height = height;
        _terrain = [.. terrain];
    }

    public int Width { get; }

    public int Height { get; }

    public bool Contains(GridPosition position) =>
        position.X >= 0 && position.X < Width && position.Y >= 0 && position.Y < Height;

    public TerrainType GetTerrain(GridPosition position)
    {
        if (!Contains(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Posição fora do mapa.");
        }

        return _terrain[(position.Y * Width) + position.X];
    }

    public IEnumerable<GridPosition> Positions()
    {
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                yield return new GridPosition(x, y);
            }
        }
    }
}
