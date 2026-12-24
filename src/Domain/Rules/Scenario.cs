using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Rules;

/// <summary>Situação inicial de uma partida, lida de <c>data/scenarios</c>.</summary>
public sealed record Scenario
{
    public required string Id { get; init; }

    /// <summary>Nome do arquivo em <c>data/maps</c>.</summary>
    public required string Map { get; init; }

    public required int StartHour { get; init; }

    public required GridPosition Camp { get; init; }

    /// <summary>Caminho do barco na abertura; não afeta a simulação.</summary>
    public required ScenarioArrival Arrival { get; init; }

    public required IReadOnlyDictionary<ResourceKind, int> Stock { get; init; }

    /// <summary>A primeira pessoa é o fundador.</summary>
    public required IReadOnlyList<ScenarioPerson> People { get; init; }

    /// <summary>Fontes além das árvores, que ocupam toda célula de floresta.</summary>
    public required IReadOnlyList<ScenarioNode> Nodes { get; init; }
}

/// <summary>De onde o barco vem (pode ser fora do mapa), onde para e onde o grupo desembarca.</summary>
public sealed record ScenarioArrival(GridPosition Sea, GridPosition Mooring, GridPosition Shore);

public sealed record ScenarioPerson(string Name, int Age);

public sealed record ScenarioNode(NodeKind Kind, GridPosition Position);
