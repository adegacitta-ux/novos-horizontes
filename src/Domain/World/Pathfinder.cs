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

    [ThreadStatic]
    private static Search? _search;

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
        if (!map.Contains(start))
        {
            return null;
        }

        // Quem está em uso sai da prateleira: uma pergunta feita no meio da busca pode começar outra.
        var search = _search ?? new Search();
        _search = null;
        var path = Find(search, map, start, isGoal, isTrail, isAvoided);
        _search = search;
        return path;
    }

    private static List<GridPosition>? Find(
        Search search, WorldMap map, GridPosition start, Func<GridPosition, bool> isGoal, Func<GridPosition, bool>? isTrail,
        Func<GridPosition, bool>? isAvoided)
    {
        search.Begin(map.Width * map.Height);
        var order = 0;
        search.Reach(IndexOf(start), 0, -1);
        search.Frontier.Enqueue(start, (0, order));

        while (search.Frontier.TryDequeue(out var current, out var priority))
        {
            var here = IndexOf(current);
            if (priority.Cost > search.CostOf(here))
            {
                continue;
            }

            if (isGoal(current))
            {
                return BuildPath(search, map.Width, here);
            }

            var isHereOnTrail = isTrail is not null && isTrail(current);
            foreach (var direction in Directions)
            {
                var next = new GridPosition(current.X + direction.X, current.Y + direction.Y);
                if (!CanStep(map, current, next))
                {
                    continue;
                }

                // Perguntar pela trilha e pelas construções custa caro: só quando o passo mais barato possível ainda serve.
                var index = IndexOf(next);
                var known = search.CostOf(index);
                var length = StepCost(current, next);
                if (priority.Cost + (length * TrailWeight) >= known)
                {
                    continue;
                }

                var cost = priority.Cost + (length * (isAvoided is not null && isAvoided(next) ? AvoidedWeight
                    : isHereOnTrail && isTrail!(next) ? TrailWeight : GroundWeight));
                if (cost < known)
                {
                    search.Reach(index, cost, here);

                    // A ordem de chegada desempata, para o resultado ser sempre o mesmo.
                    search.Frontier.Enqueue(next, (cost, ++order));
                }
            }
        }

        return null;

        int IndexOf(GridPosition cell) => (cell.Y * map.Width) + cell.X;
    }

    private static List<GridPosition> BuildPath(Search search, int width, int end)
    {
        var path = new List<GridPosition>();
        for (var cell = end; search.PreviousOf(cell) is >= 0 and var previous; cell = previous)
        {
            path.Add(new GridPosition(cell % width, cell / width));
        }

        path.Reverse();
        return path;
    }

    /// <summary>As anotações de uma busca, reaproveitadas pela seguinte: uma vila grande procura caminho o tempo todo.</summary>
    private sealed class Search
    {
        private int[] _costs = [];
        private int[] _previous = [];
        private int[] _seenIn = [];
        private int _number;

        public PriorityQueue<GridPosition, (int Cost, int Order)> Frontier { get; } = new();

        public void Begin(int cells)
        {
            if (_costs.Length < cells || _number == int.MaxValue)
            {
                (_costs, _previous, _seenIn, _number) = (new int[cells], new int[cells], new int[cells], 0);
            }

            _number++;
            Frontier.Clear();
        }

        public int CostOf(int cell) => _seenIn[cell] == _number ? _costs[cell] : int.MaxValue;

        public int PreviousOf(int cell) => _previous[cell];

        public void Reach(int cell, int cost, int previous) => (_costs[cell], _previous[cell], _seenIn[cell]) = (cost, previous, _number);
    }
}
