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
        ResourceKind.Stone => "Pedra",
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
        NodeKind.Boulder => "Pedras",
        NodeKind.FishSpot => "Cardume",
        _ => node.ToString(),
    };

    public static string Name(BuildingKind building) => building switch
    {
        BuildingKind.Tent => "Barraca",
        BuildingKind.Storehouse => "Armazém",
        BuildingKind.Workbench => "Bancada",
        _ => building.ToString(),
    };

    public static string Name(Assignment assignment) => assignment switch
    {
        Assignment.None => "Sem tarefa",
        Assignment.Water => "Água",
        Assignment.Food => "Comida",
        Assignment.Wood => "Madeira",
        Assignment.Build => "Construir",
        Assignment.Stone => "Pedra",
        Assignment.Fish => "Pescar",
        _ => assignment.ToString(),
    };

    public static string Name(ToolKind tool) => tool switch
    {
        ToolKind.Axe => "Machado",
        ToolKind.Hammer => "Martelo",
        ToolKind.Bucket => "Balde",
        ToolKind.Basket => "Cesto",
        ToolKind.FishingRod => "Vara de pesca",
        ToolKind.Net => "Rede de pesca",
        _ => tool.ToString(),
    };

    /// <summary>Para que serve a ferramenta.</summary>
    public static string Use(ToolKind tool) => tool switch
    {
        ToolKind.Axe => "Corta madeira duas vezes mais rápido, com menos cansaço.",
        ToolKind.Hammer => "Constrói duas vezes mais rápido, com menos cansaço.",
        ToolKind.Bucket => "Busca água duas vezes mais rápido, com menos cansaço.",
        ToolKind.Basket => "Colhe frutas duas vezes mais rápido, com menos cansaço.",
        ToolKind.FishingRod => "Permite pescar na beira do mar.",
        ToolKind.Net => "Pesca duas vezes mais rápido do que a vara, mas cansa mais.",
        _ => "",
    };

    /// <summary>Custo como "2 madeira, 3 pedra".</summary>
    public static string Cost(int wood, int stone) =>
        string.Join(", ", new[] { (wood, "madeira"), (stone, "pedra") }.Where(c => c.Item1 > 0).Select(c => $"{c.Item1} {c.Item2}"));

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
            OrderKind.Gather => person.Order.ForHome ? "Buscando madeira para a barraca" : Gathering(colony, person),
            OrderKind.Deposit => "Levando ao estoque",
            OrderKind.Build => person.Order.ForHome ? "Montando a própria barraca" : "Construindo",
            OrderKind.Craft => colony.CraftJobs.FirstOrDefault(j => j.Id == person.Order.TargetId) is { } job
                ? $"Fabricando: {Name(job.Kind).ToLowerInvariant()}"
                : "Fabricando",
            OrderKind.Rest => person.StepTarget is not null ? "Indo para a barraca"
                : colony.IsNight ? "Dormindo na barraca" : "Se aquecendo na barraca",
            _ => person.StepTarget is not null ? "Andando" : Idle(colony, person),
        };
        return activity + cargo;
    }

    private static string Gathering(Colony colony, Person person)
    {
        var action = colony.Nodes.FirstOrDefault(n => n.Id == person.Order!.TargetId)?.Kind switch
        {
            NodeKind.FreshWater => "Buscando água",
            NodeKind.BerryBush => "Colhendo frutas",
            NodeKind.Tree => "Cortando madeira",
            NodeKind.Boulder => "Quebrando pedra",
            NodeKind.FishSpot => "Pescando",
            _ => "Coletando",
        };
        return colony.ToolOf(person) is { } tool ? $"{action} com {Name(tool.Kind).ToLowerInvariant()}" : action;
    }

    public static string Describe(Alert alert, Colony colony) => alert.Kind switch
    {
        AlertKind.PersonInDanger => $"{NameOf(colony, alert.PersonId)} perde saúde: {Danger(alert.Need)}",
        AlertKind.OutOfStock => $"Acabou: {Name(alert.Resource!.Value).ToLowerInvariant()}",
        AlertKind.LowStock => $"Estoque baixo: {Name(alert.Resource!.Value).ToLowerInvariant()} ({alert.Amount})",
        AlertKind.NotEnoughShelter => alert.Amount == 1
            ? "1 pessoa ainda sem barraca"
            : $"{alert.Amount} pessoas ainda sem barraca",
        AlertKind.ToolWorn => $"Quase quebrando: {Name(alert.Tool!.Value).ToLowerInvariant()}. Faça outra em Ferramentas",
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
            Season.Winter => "Chegou o inverno: nenhuma fruta cresce, há menos peixe, e o frio e a fome dobram.",
            _ => "Chegou a primavera: a neve derrete, e as frutas voltam a crescer.",
        },
        EventKind.RainStarted => gameEvent.Season == Season.Winter
            ? "Começou a nevar. Quem fica fora da barraca esfria depressa."
            : "Começou a chover. A chuva esfria quem está fora; os moradores voltam para a barraca quando precisam. " +
                "O armazém recolhe água.",
        EventKind.FirstBreak =>
            $"{NameOf(colony, gameEvent.PersonId)} cansou e parou para descansar. O trabalho gasta o fôlego. " +
            "Uma pausa recupera um pouco, e uma noite de sono recupera tudo.",
        EventKind.CraftingLearned =>
            "O grupo aprendeu a fazer ferramentas de madeira e pedra. O machado do barco está velho: junte pedra e " +
            "abra o botão Ferramentas.",
        EventKind.ToolCrafted => $"Ferramenta pronta: {Name(gameEvent.Tool!.Value).ToLowerInvariant()}. {Use(gameEvent.Tool.Value)}",
        EventKind.ToolBroke =>
            $"Quebrou na mão de {NameOf(colony, gameEvent.PersonId)}: {Name(gameEvent.Tool!.Value).ToLowerInvariant()}. " +
            (colony.IsCraftingKnown ? "Faça outra no botão Ferramentas." : "Sem ela, o trabalho fica mais lento e cansativo."),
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
            "No inverno nenhuma fruta cresce. Escolha a tarefa Comida para mais de uma pessoa enquanto é outono. " +
            "Pescar também ajuda."),
        ObjectiveKind.GetStone => (
            $"Junte pedra para uma ferramenta: {objective.Progress} de {objective.Target}",
            "Clique em uma pedra na beira das rochas, ou escolha a tarefa Pedra para alguém."),
        ObjectiveKind.CraftAxe => (
            "Faça um machado novo",
            "Abra o botão Ferramentas, embaixo, e escolha Machado. Com ele a madeira rende o dobro."),
        ObjectiveKind.FinishCraft => (
            $"Termine a ferramenta: {Percent(objective)}%",
            "Clique no lugar da fabricação para o fundador trabalhar nela. No fim do dia, o grupo ajuda."),
        ObjectiveKind.StoneForWorkbench => (
            $"Junte pedra para a bancada: {objective.Progress} de {objective.Target}",
            "Na bancada o grupo faz ferramentas melhores, como a vara de pesca. Clique em uma pedra, ou escolha a " +
            "tarefa Pedra para alguém."),
        ObjectiveKind.WoodForWorkbench => (
            $"Junte madeira para a bancada: {objective.Progress} de {objective.Target}",
            "Clique em uma árvore, ou escolha a tarefa Madeira para alguém."),
        ObjectiveKind.PlaceWorkbench => (
            "Construa a bancada",
            "Clique no botão Bancada, embaixo, e depois em um lugar livre no chão."),
        ObjectiveKind.FinishWorkbench => (
            $"Termine a bancada: {Percent(objective)}%",
            "Clique na obra, ou escolha a tarefa Construir para alguém."),
        ObjectiveKind.CraftRod => (
            "Faça uma vara de pesca",
            "Abra o botão Ferramentas e escolha Vara de pesca. O peixe ajuda quando faltam frutas."),
        ObjectiveKind.GoFishing => (
            "Pesque na praia",
            "Escolha a tarefa Pescar para alguém, ou clique em um cardume perto da praia."),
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
        CommandResult.NotEnoughStone => "Falta pedra no estoque.",
        CommandResult.NeedsWorkbench => "Precisa da bancada.",
        CommandResult.NeedsTool => "Precisa de uma vara ou rede de pesca livre.",
        CommandResult.QueueFull => "Já há três ferramentas na fila. Termine uma primeiro.",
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
            Assignment.Stone when IsFull(ResourceKind.Stone) => "Descansando: estoque cheio",
            Assignment.Fish when IsFull(ResourceKind.Food) => "Descansando: estoque cheio",
            Assignment.Fish when !colony.Tools.Any(t => t is { HolderId: null, Kind: ToolKind.FishingRod or ToolKind.Net }) =>
                "Sem vara ou rede livre",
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
