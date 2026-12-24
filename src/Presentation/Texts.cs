using System.Linq;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>Textos em português para os conceitos do domínio.</summary>
public static class Texts
{
    public const string Intro =
        "Você e mais três sobreviventes chegaram a uma ilha desconhecida.\n\n" +
        "O primeiro desafio é a água. Ela fica no lago ao sul do acampamento.\n" +
        "Clique no lago para o fundador coletar, ou escolha a tarefa Água para alguém do grupo.\n\n" +
        "Outros desafios chegam aos poucos, e o jogo avisa antes de cada um.";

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
        BuildingKind.Shelter => "Abrigo",
        BuildingKind.Storehouse => "Depósito",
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

    /// <summary>O que a pessoa está fazendo agora.</summary>
    public static string Activity(Colony colony, Person person)
    {
        if (person.DeathCause is { } cause)
        {
            return $"Morreu de {Name(cause).ToLowerInvariant()}";
        }

        var cargo = person.Cargo is { } load ? $" ({load.Amount} {Name(load.Resource).ToLowerInvariant()})" : "";
        var activity = person.Order?.Kind switch
        {
            OrderKind.Move => "Andando",
            OrderKind.Gather => "Coletando",
            OrderKind.Deposit => "Levando ao estoque",
            OrderKind.Build => "Construindo",
            OrderKind.Rest => "No abrigo",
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
            ? "Falta lugar em abrigo para 1 pessoa"
            : $"Falta lugar em abrigo para {alert.Amount} pessoas",
        AlertKind.StorageFull => $"Estoque cheio: {Name(alert.Resource!.Value).ToLowerInvariant()}",
        _ => alert.Kind.ToString(),
    };

    public static string Describe(GameEvent gameEvent, Colony colony) => gameEvent.Kind switch
    {
        EventKind.ChallengeAnnounced => gameEvent.Need switch
        {
            NeedKind.Food => "Os mantimentos não vão durar. Amanhã a fome começa: procure os arbustos de frutas.",
            NeedKind.Shelter =>
                "O tempo está virando. Amanhã as noites serão frias: junte madeira e construa abrigos para todos.",
            _ => "Um novo desafio começa amanhã.",
        },
        EventKind.ChallengeStarted => gameEvent.Need switch
        {
            NeedKind.Water => "O grupo precisa de água doce para sobreviver.",
            NeedKind.Food => "A fome chegou. Mantenha comida no estoque.",
            NeedKind.Shelter => "As noites agora são frias. Quem dormir fora do abrigo perde calor.",
            _ => "Um novo desafio começou.",
        },
        EventKind.PersonDied =>
            $"{NameOf(colony, gameEvent.PersonId)} morreu de {Name(gameEvent.Need!.Value).ToLowerInvariant()}: " +
            $"{Danger(gameEvent.Need)}.",
        EventKind.BuildingCompleted => $"Construção pronta: {Name(gameEvent.Building!.Value).ToLowerInvariant()}.",
        EventKind.NodeDepleted => $"Esgotado por enquanto: {Name(gameEvent.Node!.Value).ToLowerInvariant()}.",
        _ => gameEvent.Kind.ToString(),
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
        CommandResult.ShelterFull => "Este abrigo está cheio.",
        CommandResult.InvalidTarget => "Alvo inválido.",
        _ => result.ToString(),
    };

    public static string DescribeCell(Colony colony, GridPosition cell)
    {
        if (cell == colony.Camp)
        {
            return "Acampamento: guarda o estoque do grupo";
        }

        if (colony.BuildingAt(cell) is { } building)
        {
            var rule = colony.Rules.Buildings[building.Kind];
            return building.IsComplete
                ? Name(building.Kind)
                : $"{Name(building.Kind)} em obra: {100 * building.WorkDone / rule.WorkMinutes}%";
        }

        if (colony.NodeAt(cell) is { } node)
        {
            return colony.IsInfinite(node)
                ? Name(node.Kind)
                : $"{Name(node.Kind)}: {node.Amount} de {colony.Rules.Nodes[node.Kind].Capacity}";
        }

        return Name(colony.Map.GetTerrain(cell));
    }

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
        NeedKind.Shelter => "passou noites frias sem abrigo",
        _ => "necessidade não atendida",
    };

    private static string NameOf(Colony colony, int? personId) =>
        colony.People.FirstOrDefault(p => p.Id == personId)?.Name ?? "Alguém";
}
