using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A ilha começa coberta: só se vê a praia do desembarque, e o resto aparece por onde alguém daqui passa. O que já foi visto
/// não se cobre de novo. Ninguém busca, caça nem constrói onde não se viu; quando falta uma fonte conhecida, alguém sai para
/// procurar. Partidas que não começam na praia, e as gravadas antes desta regra, têm a ilha inteira à vista.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Uma marca por célula, linha a linha; nulo com a ilha inteira à vista.</summary>
    private bool[]? _revealed;

    /// <summary>De onde cada pessoa olhou por último: quem não saiu do lugar não vê nada novo.</summary>
    private readonly Dictionary<int, GridPosition> _lookouts = [];

    /// <summary>As células de água que se veem junto com cada ponto da costa.</summary>
    private Dictionary<GridPosition, List<GridPosition>>? _waters;

    private int _land;
    private int _landSeen;

    /// <summary>Muda sempre que mais um pedaço da ilha aparece, para quem desenha saber quando refazer.</summary>
    public int RevealVersion { get; private set; }

    /// <summary>Se ainda há parte da ilha que ninguém viu.</summary>
    public bool HasUnseenLand => _revealed is not null;

    /// <summary>De cada cem células de terra, quantas alguém já viu.</summary>
    public int ExploredPercent => _revealed is null ? 100 : _landSeen * 100 / Math.Max(1, _land);

    /// <summary>Se alguém daqui já viu este ponto. Fora do mapa vale o ponto mais perto dele.</summary>
    public bool IsRevealed(GridPosition cell) =>
        _revealed is null || _revealed[(Math.Clamp(cell.Y, 0, Map.Height - 1) * Map.Width) + Math.Clamp(cell.X, 0, Map.Width - 1)];

    private void CoverIsland()
    {
        _revealed = new bool[Map.Width * Map.Height];
        _land = Map.Positions().Count(c => Map.GetTerrain(c) != TerrainType.Water);
        LookFromEveryone();
    }

    /// <summary>Quem mora aqui e mudou de lugar vê o que há em volta.</summary>
    private void LookFromEveryone()
    {
        if (_revealed is null)
        {
            return;
        }

        foreach (var person in _people.Where(p => p.IsAlive))
        {
            if (!_lookouts.TryGetValue(person.Id, out var last) || last != person.Position)
            {
                _lookouts[person.Id] = person.Position;
                LookFrom(person);
            }
        }

        if (_landSeen == _land)
        {
            _revealed = null;
            RevealVersion++;
        }
    }

    /// <summary>Os lugares altos que alguém já viu.</summary>
    public IEnumerable<GridPosition> Overlooks => _scenario?.Overlooks.Where(IsRevealed) ?? [];

    private void LookFrom(Person person)
    {
        var known = Overlooks.Count();
        var isHigh = _scenario?.Overlooks.Contains(person.Position) == true;
        var isNew = Uncover(person.Position, isHigh ? Rules.Exploration.OverlookRange : Rules.FirstMission.SightRange);
        if (isHigh && isNew)
        {
            Report(new GameEvent(EventKind.IslandOverlooked, Time.TotalMinutes, person.Id, Amount: ExploredPercent, Place: person.Position));
        }
        else if (Overlooks.Count() > known)
        {
            Report(new GameEvent(EventKind.OverlookSighted, Time.TotalMinutes, person.Id, Place: Overlooks.Last()));
        }
    }

    /// <summary>Verdadeiro se apareceu algo que ninguém tinha visto.</summary>
    private bool Uncover(GridPosition eye, int range)
    {
        var isNew = false;
        for (var y = -range; y <= range; y++)
        {
            for (var x = -range; x <= range; x++)
            {
                // Um círculo sem pontas soltas nos quatro lados.
                if ((x * x) + (y * y) <= range * (range + 1))
                {
                    isNew |= Mark(new GridPosition(eye.X + x, eye.Y + y));
                }
            }
        }

        RevealVersion += isNew ? 1 : 0;
        return isNew;
    }

    private bool Mark(GridPosition cell)
    {
        if (!Map.Contains(cell) || _revealed![(cell.Y * Map.Width) + cell.X])
        {
            return false;
        }

        _revealed[(cell.Y * Map.Width) + cell.X] = true;
        if (Map.GetTerrain(cell) == TerrainType.Water)
        {
            return true;
        }

        _landSeen++;
        foreach (var water in (_waters ??= FindWaters()).GetValueOrDefault(cell) ?? [])
        {
            _revealed[(water.Y * Map.Width) + water.X] = true;
        }

        return true;
    }

    /// <summary>Da costa se vê o mar até o horizonte: cada ponto de água aparece com a terra mais perto dele.</summary>
    private Dictionary<GridPosition, List<GridPosition>> FindWaters()
    {
        var nearest = Map.Positions().Where(c => Map.GetTerrain(c) != TerrainType.Water).ToDictionary(c => c, c => c);
        var frontier = new Queue<GridPosition>(nearest.Keys);
        var waters = new Dictionary<GridPosition, List<GridPosition>>();
        while (frontier.TryDequeue(out var cell))
        {
            foreach (var next in Neighbors(cell).Where(n => Map.Contains(n) && !nearest.ContainsKey(n)))
            {
                var shore = nearest[next] = nearest[cell];
                (waters.TryGetValue(shore, out var seen) ? seen : waters[shore] = []).Add(next);
                frontier.Enqueue(next);
            }
        }

        return waters;
    }

    /// <summary>
    /// Sem nenhuma fonte conhecida do que precisa, uma pessoa de cada vez sai de dia para procurar, enquanto houver uma por
    /// achar. Vai à parte coberta mais perto dela; o que aparece no caminho decide o resto.
    /// </summary>
    private Order? ChooseScouting(Person person, Assignment sought)
    {
        if (!CanScout(person, sought))
        {
            return null;
        }

        var path = Pathfinder.Find(Map, person.Position, c => !IsRevealed(c), IsTrail, IsAvoided);
        return path is { Count: > 0 } ? new Order(OrderKind.Explore, path[^1], Sought: sought) : null;
    }

    private bool CanScout(Person person, Assignment sought) =>
        IsStillUnseen(sought) && !person.IsFounder && !person.IsVisitor
        && (sought != Assignment.None || (Mission == MissionStage.Over && FirstNight is not null && Time.Day is >= 8 and <= 11
            && person.Assignment == Assignment.None
            && _stock[ResourceKind.Food] >= WinterFoodTarget
            && _stock[ResourceKind.Wood] >= WinterWoodTarget))
        && !IsNight && Time.Hour < Rules.NightStartHour - Rules.Exploration.HoursBeforeNight
        && !_people.Exists(p => p != person && p.IsAlive && p.Order is { Kind: OrderKind.Explore } order && order.Sought == sought);

    /// <summary>Se nada do que serve a este trabalho foi visto ainda, e há o que achar na parte coberta.</summary>
    private bool IsStillUnseen(Assignment sought)
    {
        if (_revealed is null)
        {
            return false;
        }

        if (sought == Assignment.None)
        {
            return Map.Positions().Any(c => Map.GetTerrain(c) != TerrainType.Water && !IsRevealed(c));
        }

        if (sought == Assignment.Hunt)
        {
            var prey = _animals.Where(a => a.PenId is null && Rules.Animals[a.Kind].CatchMinutes > 0 && IsPlentiful(a.Kind)).ToList();
            return prey.Count > 0 && !prey.Exists(a => IsRevealed(a.Position));
        }

        var isHidden = false;
        foreach (var node in _nodes.Where(n => SearchFor(n.Kind) == sought && !IsEmpty(n) && CanGatherAutomatically(n)))
        {
            if (IsRevealed(node.Position))
            {
                return false;
            }

            isHidden = true;
        }

        return isHidden;
    }

    private static Assignment SearchFor(NodeKind kind) => kind switch
    {
        NodeKind.FreshWater => Assignment.Water,
        NodeKind.BerryBush => Assignment.Food,
        NodeKind.Tree => Assignment.Wood,
        NodeKind.Boulder => Assignment.Stone,
        NodeKind.FishSpot => Assignment.Fish,
        _ => Assignment.None,
    };

    /// <summary>Anda até ver o ponto que procurava, ou até aparecer o que veio buscar.</summary>
    private bool Explore(Person person, Order order) =>
        order is { Cell: { } cell, Sought: { } sought } && !IsRevealed(cell) && IsStillUnseen(sought)
        && TravelTo(person, cell, 0) == Travel.OnTheWay;

    /// <summary>
    /// Quem lidera anda para onde ainda não se vê: até o ponto apontado, ou o mais perto dele a que dá para chegar. O jogador
    /// não tem como saber se ali é mar ou pedra.
    /// </summary>
    private GridPosition NearestReachable(GridPosition cell)
    {
        var steps = StepsFrom(Founder.StepTarget ?? Founder.Position);
        return steps.ContainsKey(cell) ? cell
            : steps.Keys.OrderBy(c => ((c.X - cell.X) * (c.X - cell.X)) + ((c.Y - cell.Y) * (c.Y - cell.Y))).ThenBy(c => steps[c]).First();
    }

    /// <summary>As marcas em um texto curto, um bit por célula; nulo com a ilha inteira à vista.</summary>
    private string? SaveRevealed()
    {
        if (_revealed is null)
        {
            return null;
        }

        var bytes = new byte[(_revealed.Length + 7) / 8];
        for (var i = 0; i < _revealed.Length; i++)
        {
            bytes[i / 8] |= (byte)(_revealed[i] ? 1 << (i % 8) : 0);
        }

        return Convert.ToBase64String(bytes);
    }

    private void LoadRevealed(string? saved)
    {
        if (saved is null)
        {
            return;
        }

        var cells = Map.Width * Map.Height;
        var bytes = new byte[(cells + 7) / 8];
        if (!Convert.TryFromBase64String(saved, bytes, out var written) || written != bytes.Length)
        {
            throw new FormatException("Partida salva inválida: a parte já vista não é deste mapa.");
        }

        _revealed = [.. Enumerable.Range(0, cells).Select(i => (bytes[i / 8] & (1 << (i % 8))) != 0)];
        var land = Map.Positions().Where(c => Map.GetTerrain(c) != TerrainType.Water).ToList();
        (_land, _landSeen) = (land.Count, land.Count(IsRevealed));
        LookFromEveryone();
    }
}
