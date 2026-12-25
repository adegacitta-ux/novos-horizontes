namespace NovosHorizontes.Domain.World;

/// <summary>Caminhos por terra em oito direções, sem cortar quinas intransitáveis.</summary>
public static class Pathfinder
{
    private const int StraightCost = 2;
    private const int DiagonalCost = 3;

    /// <summary>Custo de um passo fora da trilha para cada unidade; na trilha, <see cref="TrailWeight"/>.</summary>
    private const int GroundWeight = 3;
    private const int TrailWeight = 2;

    /// <summary>Entrar onde se deve evitar custa como uma volta de várias células.</summary>
    private const int AvoidedWeight = 30;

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
    /// Nulo quando nenhuma é alcançável. Com <paramref name="isTrail"/>, prefere as trilhas, em que se anda mais depressa;
    /// com <paramref name="isAvoided"/>, dá a volta pelas construções quando pode.
    /// </summary>
    public static List<GridPosition>? Find(
        WorldMap map, GridPosition start, Func<GridPosition, bool> isGoal, Func<GridPosition, bool>? isTrail = null,
        Func<GridPosition, bool>? isAvoided = null)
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

                var isOnTrail = isTrail is not null && isTrail(current) && isTrail(next);
                var cost = priority.Cost + (StepCost(current, next) * (isAvoided is not null && isAvoided(next) ? AvoidedWeight
                    : isOnTrail ? TrailWeight : GroundWeight));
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
