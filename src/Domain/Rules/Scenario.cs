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

    /// <summary>Se a partida começa na praia, com a primeira missão, em vez de já no acampamento.</summary>
    public bool FirstMission { get; init; }

    /// <summary>Caminho do barco na abertura e lugar dos barcos de passagem.</summary>
    public required ScenarioArrival Arrival { get; init; }

    public required IReadOnlyDictionary<ResourceKind, int> Stock { get; init; }

    /// <summary>A primeira pessoa é o fundador.</summary>
    public required IReadOnlyList<ScenarioPerson> People { get; init; }

    /// <summary>Náufragos que pedem abrigo mais tarde e chegam pela mesma praia.</summary>
    public IReadOnlyList<ScenarioPerson> Castaways { get; init; } = [];

    /// <summary>De onde vem a história que a vila descobre aos poucos; nulo em cenários sem ela.</summary>
    public ScenarioPast? Past { get; init; }

    /// <summary>Quem pode aparecer de visita, na ordem em que chega pela primeira vez.</summary>
    public IReadOnlyList<ScenarioPerson> Visitors { get; init; } = [];

    /// <summary>Nomes para os desconhecidos que chegam depois que todos os visitantes já vieram.</summary>
    public NamePool TravelerNames { get; init; } = new([], []);

    /// <summary>Nomes para quem nasce aqui.</summary>
    public NamePool ChildNames { get; init; } = new([], []);

    /// <summary>Se é nome de mulher, para quem está no cenário ou nas listas; nulo para um nome desconhecido.</summary>
    public bool? IsWomanNamed(string name) =>
        People.Concat(Castaways).Concat(Visitors).FirstOrDefault(p => p.Name == name)?.IsWoman
        ?? (TravelerNames.Women.Contains(name) || ChildNames.Women.Contains(name) ? true
            : TravelerNames.Men.Contains(name) || ChildNames.Men.Contains(name) ? false : null);

    /// <summary>Ferramentas que vieram no barco, já gastas.</summary>
    public required IReadOnlyList<ScenarioTool> Tools { get; init; }

    /// <summary>Animais soltos no começo; cada um vive em volta da sua posição.</summary>
    public required IReadOnlyList<ScenarioAnimal> Animals { get; init; }

    /// <summary>Quantos bichos de cada espécie cabem nesta ilha, quando não vale o número comum das regras.</summary>
    public IReadOnlyDictionary<AnimalKind, int> AnimalRoom { get; init; } = new Dictionary<AnimalKind, int>();

    /// <summary>Lugares altos, de onde se vê longe.</summary>
    public IReadOnlyList<GridPosition> Overlooks { get; init; } = [];

    /// <summary>Onde aparecem, mais tarde, as galinhas soltas.</summary>
    public IReadOnlyList<GridPosition> LooseHens { get; init; } = [];

    /// <summary>Fontes além das árvores, em toda célula de floresta, e das pedras, na beira das rochas.</summary>
    public required IReadOnlyList<ScenarioNode> Nodes { get; init; }
}

/// <summary>
/// De onde o barco vem (pode ser fora do mapa), onde para e onde o grupo desembarca. Os barcos de passagem param ao
/// lado, em <paramref name="VisitorMooring"/>, e deixam os visitantes em <paramref name="VisitorShore"/>. Em um naufrágio
/// (<paramref name="IsWreck"/>), o casco fica onde o barco parou.
/// </summary>
public sealed record ScenarioArrival(
    GridPosition Sea, GridPosition Mooring, GridPosition Shore, GridPosition VisitorMooring, GridPosition VisitorShore,
    bool IsWreck = false);

/// <summary>Nomes de mulher e de homem, para quem ainda não tem um.</summary>
public sealed record NamePool(IReadOnlyList<string> Women, IReadOnlyList<string> Men)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public int Count => Women.Count + Men.Count;

    public IReadOnlyList<string> For(bool isWoman) => isWoman ? Women : Men;
}

public sealed record ScenarioPerson(string Name, int Age)
{
    public bool IsWoman { get; init; }

    /// <summary>Pontos percentuais acima ou abaixo do comum.</summary>
    public IReadOnlyDictionary<SkillKind, int> Aptitudes { get; init; } = new Dictionary<SkillKind, int>();

    /// <summary>Uma frase sobre a pessoa, para o jogador saber quem está chegando.</summary>
    public string? Story { get; init; }

    /// <summary>A partir de que dia a pessoa conta a história junto do fogo, na primeira semana.</summary>
    public int StoryDay { get; init; }

    /// <summary>O que ela confessa querer ao contar.</summary>
    public Wish? Wish { get; init; }

    /// <summary>O que ela faz sem perceber, por causa do que viveu.</summary>
    public GestureKind? Gesture { get; init; }
}

/// <summary>Quem está ligado ao segredo do barco e a quem viveu na ilha antes.</summary>
/// <param name="Loader">Quem carregou os caixotes no porto e calou que estavam vazios.</param>
/// <param name="Seeker">O visitante que procura alguém que embarcou anos antes.</param>
/// <param name="Names">Os nomes gravados na tábua antiga.</param>
/// <param name="Sought">Qual desses nomes é o de quem ele procura.</param>
public sealed record ScenarioPast(string Loader, string Seeker, IReadOnlyList<string> Names, string Sought);

/// <summary>Algo que alguém gostaria de ver no acampamento.</summary>
public enum WishKind
{
    Workbench,

    /// <summary>Uma quantidade de comida guardada.</summary>
    FoodStock,

    /// <summary>Roupa de pele para cada um.</summary>
    Coats,
}

public sealed record Wish(WishKind Kind, int Amount = 0);

public sealed record ScenarioTool(ToolKind Kind, int Uses);

public sealed record ScenarioAnimal(AnimalKind Kind, GridPosition Position);

public sealed record ScenarioNode(NodeKind Kind, GridPosition Position);
