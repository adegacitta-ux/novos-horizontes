using System;
using System.Linq;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>Textos em português para os conceitos do domínio.</summary>
public static class Texts
{
    public const string Intro =
        "Você e mais três sobreviventes chegaram a uma ilha desconhecida.\n\n" +
        "O primeiro desafio é a água. Os outros chegam aos poucos.\n\n" +
        "Siga o quadro Próximo passo, à direita, e a seta amarela no mapa: eles mostram o que fazer.";

    public static readonly string[] ArrivalCaptions =
    [
        "Depois de dias à deriva, quatro sobreviventes avistam terra.",
        "A ilha parece deserta. É aqui que tudo recomeça.",
    ];

    public const string SkipArrival = "Clique ou pressione uma tecla para pular";

    public const string Menu = "NOVOS HORIZONTES\n\nHá uma partida salva. O que você quer fazer?";

    public const string Help =
        "WASD ou setas: andar   |   Clique: ir, coletar, construir   |   Espaço: pausar   |   1, 2, 3: velocidade\n" +
        "Roda do mouse: zoom   |   Botão do meio: arrastar a câmera   |   F5: salvar   |   F9: carregar";

    public static string Name(TerrainType terrain) => terrain switch
    {
        TerrainType.Water => "Mar",
        TerrainType.Sand => "Areia",
        TerrainType.Grass => "Grama",
        TerrainType.Forest => "Floresta",
        TerrainType.Rock => "Rocha",
        _ => terrain.ToString(),
    };

    public static string Name(ResourceKind resource) => resource switch
    {
        ResourceKind.Water => "Água",
        ResourceKind.Food => "Comida",
        ResourceKind.Wood => "Madeira",
        _ => resource.ToString(),
    };

    public static string Name(NeedKind need) => need switch
    {
        NeedKind.Water => "Sede",
        NeedKind.Food => "Fome",
        NeedKind.Shelter => "Frio",
        _ => need.ToString(),
    };

    public static string Name(NodeKind node) => node switch
    {
        NodeKind.FreshWater => "Água doce",
        NodeKind.BerryBush => "Arbusto de frutas",
        NodeKind.Tree => "Árvore",
        _ => node.ToString(),
    };

    public static string Name(BuildingKind building) => building switch
    {
        BuildingKind.Tent => "Barraca",
        BuildingKind.Storehouse => "Armazém",
        _ => building.ToString(),
    };

    public static string Name(Assignment assignment) => assignment switch
    {
        Assignment.None => "Sem tarefa",
        Assignment.Water => "Água",
        Assignment.Food => "Comida",
        Assignment.Wood => "Madeira",
        Assignment.Build => "Construir",
        _ => assignment.ToString(),
    };

    public static string Name(Season season) => season switch
    {
        Season.Spring => "Primavera",
        Season.Summer => "Verão",
        Season.Autumn => "Outono",
        Season.Winter => "Inverno",
        _ => season.ToString(),
    };

    /// <summary>Estação e tempo de agora, como "Outono, chuva".</summary>
    public static string Sky(Colony colony) =>
        $"{Name(colony.Season)}, {(colony.IsSnowing ? "neve" : colony.IsRaining ? "chuva" : colony.IsNight ? "noite" : "dia claro")}";

    /// <summary>O que a pessoa está fazendo agora.</summary>
    public static string Activity(Colony colony, Person person)
    {
        if (person.DeathCause is { } cause)
        {
            return $"Morreu de {Name(cause).ToLowerInvariant()}";
        }

        var cargo = person.Cargo is { } load ? $" ({load.Amount} {Name(load.Resource).ToLowerInvariant()})" : "";
        if (person.IsTakingBreak)
        {
            return "Recuperando o fôlego" + cargo;
        }

        var activity = person.Order?.Kind switch
        {
            OrderKind.Move => "Andando",
            OrderKind.Gather => person.Order.ForHome ? "Buscando madeira para a barraca" : "Coletando",
            OrderKind.Deposit => "Levando ao estoque",
            OrderKind.Build => person.Order.ForHome ? "Montando a própria barraca" : "Construindo",
            OrderKind.Rest => person.StepTarget is not null ? "Indo para a barraca"
                : colony.IsNight ? "Dormindo na barraca" : "Se aquecendo na barraca",
            _ => person.StepTarget is not null ? "Andando" : Idle(colony, person),
        };
        return activity + cargo;
    }

    public static string Describe(Alert alert, Colony colony) => alert.Kind switch
    {
        AlertKind.PersonInDanger => $"{NameOf(colony, alert.PersonId)} perde saúde: {Danger(alert.Need)}",
        AlertKind.OutOfStock => $"Acabou: {Name(alert.Resource!.Value).ToLowerInvariant()}",
        AlertKind.LowStock => $"Estoque baixo: {Name(alert.Resource!.Value).ToLowerInvariant()} ({alert.Amount})",
        AlertKind.NotEnoughShelter => alert.Amount == 1
            ? "1 pessoa ainda sem barraca"
            : $"{alert.Amount} pessoas ainda sem barraca",
        AlertKind.StorageFull => $"Estoque cheio: {Name(alert.Resource!.Value).ToLowerInvariant()}" +
            (colony.IsAvailable(BuildingKind.Storehouse) && colony.Buildings.All(b => b.Kind != BuildingKind.Storehouse)
                ? ". Construa o armazém"
                : ""),
        _ => alert.Kind.ToString(),
    };

    public static string Describe(GameEvent gameEvent, Colony colony) => gameEvent.Kind switch
    {
        EventKind.ChallengeAnnounced => gameEvent.Need switch
        {
            NeedKind.Food => "Os mantimentos não vão durar. Amanhã a fome começa: procure os arbustos de frutas.",
            NeedKind.Shelter =>
                "O tempo está virando. Amanhã as noites serão frias. Cada um vai montar a própria barraca no tempo livre. " +
                "Monte a sua também.",
            _ => "Um novo desafio começa amanhã.",
        },
        EventKind.ChallengeStarted => gameEvent.Need switch
        {
            NeedKind.Water => "O grupo precisa de água doce para sobreviver.",
            NeedKind.Food => "A fome chegou. Mantenha comida no estoque. Com madeira, um armazém central permite guardar mais.",
            NeedKind.Shelter => "As noites agora são frias. Quem dormir fora da barraca perde calor.",
            _ => "Um novo desafio começou.",
        },
        EventKind.PersonDied =>
            $"{NameOf(colony, gameEvent.PersonId)} morreu de {Name(gameEvent.Need!.Value).ToLowerInvariant()}: " +
            $"{Danger(gameEvent.Need)}.",
        EventKind.BuildingCompleted when gameEvent.PersonId is not null =>
            $"{NameOf(colony, gameEvent.PersonId)} terminou a própria barraca.",
        EventKind.BuildingCompleted => $"Construção pronta: {Name(gameEvent.Building!.Value).ToLowerInvariant()}.",
        EventKind.SeasonStarted => gameEvent.Season switch
        {
            Season.Summer => "Chegou o verão: chove menos, e as noites são mais amenas.",
            Season.Autumn => "Chegou o outono: as frutas crescem devagar. O inverno vem depois, então encha o armazém de comida.",
            Season.Winter => "Chegou o inverno: nenhuma fruta cresce, e o frio e a fome dobram.",
            _ => "Chegou a primavera: a neve derrete, e as frutas voltam a crescer.",
        },
        EventKind.RainStarted => gameEvent.Season == Season.Winter
            ? "Começou a nevar. Quem fica fora da barraca esfria depressa."
            : "Começou a chover. A chuva esfria quem está fora; os moradores voltam para a barraca quando precisam. " +
                "O armazém recolhe água.",
        EventKind.FirstBreak =>
            $"{NameOf(colony, gameEvent.PersonId)} cansou e parou para descansar. O trabalho gasta o fôlego. " +
            "Uma pausa recupera um pouco, e uma noite de sono recupera tudo.",
        EventKind.NodeDepleted => $"Esgotado por enquanto: {Name(gameEvent.Node!.Value).ToLowerInvariant()}.",
        _ => gameEvent.Kind.ToString(),
    };

    /// <summary>Título e instrução do passo que o jogo está ensinando.</summary>
    public static (string Title, string HowTo) Describe(Objective objective) => objective.Kind switch
    {
        ObjectiveKind.GetWater => (
            "Garanta água",
            "Clique no lago para o fundador coletar. Para não precisar cuidar disso sempre, escolha a tarefa Água " +
            "para alguém no painel do grupo."),
        ObjectiveKind.GetFood => (
            "Garanta comida",
            "Escolha a tarefa Comida para alguém no painel do grupo, ou clique em um arbusto com frutas."),
        ObjectiveKind.WoodForTent => (
            $"Junte madeira para a sua barraca: {objective.Progress} de {objective.Target}",
            "Clique em uma árvore, ou escolha a tarefa Madeira para alguém. Os outros montam as próprias barracas."),
        ObjectiveKind.PlaceTent => (
            "Monte a sua barraca",
            "Clique no botão Sua barraca, embaixo, e depois em um lugar livre no chão."),
        ObjectiveKind.FinishTent => (
            $"Termine a sua barraca: {Percent(objective)}%",
            "Clique na obra para o fundador trabalhar nela. No fim do dia, o grupo ajuda."),
        ObjectiveKind.WoodForWarehouse => (
            $"Junte madeira para o armazém: {objective.Progress} de {objective.Target}",
            "O armazém central guarda mais do que o acampamento. Clique em uma árvore, ou escolha a tarefa Madeira " +
            "para alguém."),
        ObjectiveKind.PlaceWarehouse => (
            "Construa o armazém central",
            "Clique no botão Armazém central, embaixo, e depois em um lugar livre no chão."),
        ObjectiveKind.FinishWarehouse => (
            $"Termine o armazém: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém. No fim do dia, o grupo ajuda."),
        ObjectiveKind.WarmUp => (
            "Aqueça o fundador",
            "Ele está com frio. Clique na sua barraca para ele entrar e se aquecer."),
        ObjectiveKind.StoreFoodForWinter => (
            $"Guarde comida para o inverno: {objective.Progress} de {objective.Target}",
            "No inverno nenhuma fruta cresce. Escolha a tarefa Comida para mais de uma pessoa enquanto é outono."),
        _ => (objective.Kind.ToString(), ""),
    };

    /// <summary>Explica por que um comando foi recusado; nulo quando deu certo.</summary>
    public static string? Describe(CommandResult result) => result switch
    {
        CommandResult.Ok => null,
        CommandResult.GameOver => "A partida terminou.",
        CommandResult.NotAvailableYet => "Ainda não disponível.",
        CommandResult.InvalidPlace => "Não dá para construir aqui.",
        CommandResult.NotEnoughWood => "Falta madeira no estoque.",
        CommandResult.Unreachable => "Não há caminho até lá.",
        CommandResult.NothingToDo => "Não há nada para coletar aqui agora.",
        CommandResult.AlreadyBuilt => "O grupo já tem essa construção.",
        CommandResult.NotYours => "Esta barraca é de outra pessoa.",
        CommandResult.InvalidTarget => "Alvo inválido.",
        _ => result.ToString(),
    };

    public static string DescribeCell(Colony colony, GridPosition cell)
    {
        if (cell == colony.Camp)
        {
            return $"Acampamento: {StockText(colony)}";
        }

        if (colony.BuildingAt(cell) is { } building)
        {
            var rule = colony.Rules.Buildings[building.Kind];
            return building.IsComplete
                ? building.Kind == BuildingKind.Storehouse ? $"Armazém: {StockText(colony)}" : BuildingName(colony, building)
                : $"{BuildingName(colony, building)} em obra: {100 * building.WorkDone / rule.WorkMinutes}%";
        }

        if (colony.NodeAt(cell) is { } node)
        {
            return colony.IsInfinite(node)
                ? Name(node.Kind)
                : $"{Name(node.Kind)}: {node.Amount} de {colony.Rules.Nodes[node.Kind].Capacity}";
        }

        return Name(colony.Map.GetTerrain(cell));
    }

    private static string BuildingName(Colony colony, Building building) =>
        building.OwnerId is not { } owner ? Name(building.Kind)
        : owner == colony.Founder.Id ? "Sua barraca"
        : $"{Name(building.Kind)} de {NameOf(colony, owner)}";

    private static string StockText(Colony colony) =>
        "estoque do grupo com " + string.Join(", ", colony.Stock
            .Where(s => s.Value > 0)
            .Select(s => $"{s.Value} de {Name(s.Key).ToLowerInvariant()}")
            .DefaultIfEmpty("nada guardado"));

    private static int Percent(Objective objective) => 100 * objective.Progress / Math.Max(1, objective.Target);

    private static string Idle(Colony colony, Person person)
    {
        if (person.IsFounder)
        {
            return "Aguardando você";
        }

        if (colony.IsNight)
        {
            return "Dormindo ao relento";
        }

        return person.Assignment switch
        {
            Assignment.None => "Parado",
            Assignment.Build => colony.Buildings.All(b => b.IsComplete) ? "Sem obras" : "Parado",
            _ when person.Cargo is not null => "Esperando espaço no estoque",
            Assignment.Water when IsFull(ResourceKind.Water) => "Descansando: estoque cheio",
            Assignment.Food when IsFull(ResourceKind.Food) => "Descansando: estoque cheio",
            Assignment.Wood when IsFull(ResourceKind.Wood) => "Descansando: estoque cheio",
            _ => "Sem fonte disponível",
        };

        bool IsFull(ResourceKind resource) => colony.Stock[resource] >= colony.StorageCapacity;
    }

    private static string Danger(NeedKind? need) => need switch
    {
        NeedKind.Water => "faltou água no estoque",
        NeedKind.Food => "faltou comida no estoque",
        NeedKind.Shelter => "passou noites frias sem barraca",
        _ => "necessidade não atendida",
    };

    private static string NameOf(Colony colony, int? personId) =>
        colony.People.FirstOrDefault(p => p.Id == personId)?.Name ?? "Alguém";
}
