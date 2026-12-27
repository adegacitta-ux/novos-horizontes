namespace NovosHorizontes.Domain.World;

/// <summary>Água cercada de terra, que não alcança o mar.</summary>
public static class Lagoons
{
    private static readonly GridPosition[] Sides = [new(1, 0), new(0, 1), new(-1, 0), new(0, -1)];

    /// <summary>As células de cada lagoa, na ordem do mapa. A água que toca a borda do mapa é mar.</summary>
    public static IReadOnlyList<IReadOnlyList<GridPosition>> Of(WorldMap map)
    {
        var seen = new HashSet<GridPosition>();
        var lagoons = new List<IReadOnlyList<GridPosition>>();
        foreach (var start in map.Positions().Where(p => IsWater(map, p)))
        {
            if (!seen.Add(start))
            {
                continue;
            }

            var isSea = false;
            var body = new List<GridPosition> { start };
            for (var i = 0; i < body.Count; i++)
            {
                foreach (var next in NeighborsOf(body[i]))
                {
                    isSea |= !map.Contains(next);
                    if (IsWater(map, next) && seen.Add(next))
                    {
                        body.Add(next);
                    }
                }
            }

            if (!isSea)
            {
                lagoons.Add(body);
            }
        }

        return lagoons;
    }

    /// <summary>As quatro células que dividem um lado com esta, dentro ou fora do mapa.</summary>
    public static IEnumerable<GridPosition> NeighborsOf(GridPosition cell) => Sides.Select(s => new GridPosition(cell.X + s.X, cell.Y + s.Y));

    private static bool IsWater(WorldMap map, GridPosition cell) => map.Contains(cell) && map.GetTerrain(cell) == TerrainType.Water;
}
