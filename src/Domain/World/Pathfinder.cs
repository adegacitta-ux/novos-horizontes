namespace NovosHorizontes.Domain.World;

/// <summary>Caminhos por terra em oito direções, sem cortar quinas intransitáveis.</summary>
public static class Pathfinder
{
    private const int StraightCost = 2;
    private const int DiagonalCost = 3;

    private static readonly GridPosition[] Directions =
    [
        new(1, 0), new(0, 1), new(-1, 0), new(0, -1),
        new(1, 1), new(-1, 1), new(-1, -1), new(1, -1),
    ];

    public static bool IsWalkable(WorldMap map, GridPosition position) =>
        map.Contains(position) && map.GetTerrain(position) is not (TerrainType.Water or TerrainType.Rock);

    public static bool CanStep(WorldMap map, GridPosition from, GridPosition to) =>
        IsWalkable(map, to)
        && IsWalkable(map, new GridPosition(from.X, to.Y))
        && IsWalkable(map, new GridPosition(to.X, from.Y));

    /// <summary>Custo relativo de um passo entre células vizinhas; diagonais são mais longas.</summary>
    public static int StepCost(GridPosition from, GridPosition to) =>
        from.X != to.X && from.Y != to.Y ? DiagonalCost : StraightCost;

    /// <summary>
    /// Células do caminho mais curto até a primeira que satisfaz <paramref name="isGoal"/>, sem a origem.
    /// Nulo quando nenhuma é alcançável.
    /// </summary>
    public static List<GridPosition>? Find(WorldMap map, GridPosition start, Func<GridPosition, bool> isGoal)
    {
        var costs = new Dictionary<GridPosition, int> { [start] = 0 };
        var previous = new Dictionary<GridPosition, GridPosition>();
        var frontier = new PriorityQueue<GridPosition, (int Cost, int Order)>();
        var order = 0;
        frontier.Enqueue(start, (0, order));

        while (frontier.TryDequeue(out var current, out var priority))
        {
            if (priority.Cost > costs[current])
            {
                continue;
            }

            if (isGoal(current))
            {
                return BuildPath(previous, start, current);
            }

            foreach (var direction in Directions)
            {
                var next = new GridPosition(current.X + direction.X, current.Y + direction.Y);
                if (!CanStep(map, current, next))
                {
                    continue;
                }

                var cost = priority.Cost + StepCost(current, next);
                if (!costs.TryGetValue(next, out var known) || cost < known)
                {
                    costs[next] = cost;
                    previous[next] = current;

                    // A ordem de chegada desempata, para o resultado ser sempre o mesmo.
                    frontier.Enqueue(next, (cost, ++order));
                }
            }
        }

        return null;
    }

    private static List<GridPosition> BuildPath(
        Dictionary<GridPosition, GridPosition> previous, GridPosition start, GridPosition end)
    {
        var path = new List<GridPosition>();
        for (var cell = end; cell != start; cell = previous[cell])
        {
            path.Add(cell);
        }

        path.Reverse();
        return path;
    }
}
