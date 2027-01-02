using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Por que alguém está parado: a causa na primeira linha e, quando há solução, o que fazer na segunda.</summary>
public static partial class Texts
{
    public static string Describe(IdleCause cause, Colony colony)
    {
        var (why, what) = cause.Kind switch
        {
            IdleKind.NoTask => ("Sem tarefa", "Escolha uma ao lado do nome"),
            IdleKind.Stopped => ($"Parado: {Name(cause.Goal!.Value)} está em Parar", $"{Waiting(cause.Work)}. Mude em Prioridades"),
            IdleKind.ForestFallow => ("Parado: as matas com madeira estão em pousio", "Clique numa árvore para voltar a coletar nela"),
            IdleKind.TreesGrowing => ("Parado: as árvores que restam são jovens", "Espere crescerem, ou clique em uma para o fundador cortar"),
            IdleKind.NoTool => ($"Parado: falta {ToolNeeded(cause)}", "Fabrique em Ferramentas"),
            IdleKind.ToolInUse => (cause.Count == 1
                ? $"Parado: a única {Tool(cause)} está em uso"
                : "Parado: todas as " + (cause.Work == Assignment.Fish ? "varas e redes" : "lanças e facas") + " em uso", "Fabrique mais em Ferramentas"),
            IdleKind.NoMaterial => ($"Conserto parado: há {cause.Count} de {cause.Target} de madeira", "Aumente Madeira em Prioridades"),
            IdleKind.StockFull => ("Descansando: estoque cheio", colony.IsSettlement ? "" : "Mude a tarefa ou aumente o armazém"),
            IdleKind.NoPlaceForTent => ("Parado: não há chão para a barraca", "Abra espaço perto do acampamento"),
            IdleKind.Unreachable => ($"Parado: não há caminho até {PlaceOf(cause.Work)}", "Demolir algo pode abrir passagem"),
            IdleKind.NothingToBuild => ("Parado: não há obras", "Construa algo ou mude a tarefa"),
            IdleKind.SourceEmpty => ("Parado: " + Exhausted(cause.Work), cause.Work switch
            {
                Assignment.Food when colony.Season == Season.Winter => "No inverno, só caça e pesca",
                Assignment.Food or Assignment.Fish => "Volta com os dias",
                _ => "",
            }),
            IdleKind.NotFoundYet => ($"Parado: ninguém achou {PlaceOf(cause.Work)} ainda", "De dia alguém sai para procurar. Andar pela parte coberta também descobre"),
            IdleKind.ShoalsThin => ("Parado: os cardumes estão ralos", "O grupo espera que se recuperem. Busque outra comida"),
            IdleKind.TooFewAnimals => ("Parado: só restam os últimos animais", "Espera que tenham filhotes"),
            IdleKind.EnoughHands => ($"Tempo livre: {Others(cause)}", "Por ora, quem está lá dá conta"),
            IdleKind.GoalsMet => ("Tempo livre: metas cumpridas", "Volta quando algo faltar"),
            IdleKind.StoppedEarly => ("Parou mais cedo: acordou sem ânimo", "Nada falta para a noite"),
            IdleKind.Recovering => ("Tempo livre: se recupera de um ferimento", "Volta ao serviço pesado quando sarar"),
            IdleKind.Wary => ("Parado: espera o perigo passar", "Levou um susto. Veja a causa na ficha da pessoa"),
            IdleKind.DidTheirTurn => ("Tempo livre: já fez a sua vez", "No rodízio, agora é a vez de outra pessoa"),
            IdleKind.AfterWatch => ("Dorme: passou a noite de vigia", $"Volta ao serviço às {colony.Rules.Chores.SleepUntilHour}h"),
            IdleKind.Deciding => ("Escolhendo o que fazer", ""),
            _ => ("Tempo livre", "Motivo: não há mais o que fazer pelas prioridades"),
        };
        return what.Length == 0 ? why : $"{why}\n{what}";
    }

    /// <summary>A linha de baixo do fundador: até onde vai o corte ou por que ele parou.</summary>
    private static string Cutting(Colony colony, Person person) =>
        person is { Order: null, CuttingHalt: { } halt } ? "\n" + CuttingHalt(halt)
        : person.Order?.Cutting is not null && colony.Priorities[Goal.Wood] != PriorityLevel.Stopped
            && colony.ProgressOf(Goal.Wood) < colony.TargetOf(Goal.Wood)
                ? $"\nSegue até a meta: {colony.ProgressOf(Goal.Wood)} de {colony.TargetOf(Goal.Wood)} de madeira" : "";

    /// <summary>Sem ordem, quanto falta para quem lidera ir ajudar ou por que não achou o que fazer.</summary>
    private static string Waiting(Colony colony, Person person) =>
        !person.IsFounder || person is not { Order: null, StepTarget: null, CuttingHalt: null } ? ""
        : colony.MinutesUntilHelp is { } minutes ? $"\nSem ordem, vai ajudar em {minutes} min"
        : colony.WhyIdle(person) is { Kind: not (IdleKind.Deciding or IdleKind.Unknown) } cause
            ? $"\nMotivo: {LowerFirst(Describe(cause, colony).Split('\n')[0].Split(": ")[^1])}" : "";

    private static string CuttingHalt(IdleCause cause) => "Motivo: " + (cause.Kind switch
    {
        IdleKind.GoalsMet => "a meta de madeira está cumprida",
        IdleKind.Stopped => "Madeira está em Parar",
        IdleKind.Nightfall => "anoiteceu; volta ao corte de manhã",
        IdleKind.StockFull => "o estoque de madeira está cheio",
        IdleKind.NoTool or IdleKind.ToolInUse => "falta machado livre",
        IdleKind.SourceEmpty => "não há árvore para cortar",
        IdleKind.NotFoundYet => "ninguém achou outra mata ainda",
        IdleKind.ForestFallow => "as matas com madeira estão em pousio",
        IdleKind.TreesGrowing => "as árvores que restam são jovens",
        IdleKind.EnoughHands => "já há gente nas árvores que restam",
        IdleKind.Unreachable => "não há caminho até as árvores",
        _ => "parou de cortar",
    });

    private static string Tool(IdleCause cause) => cause.Tool is { } tool ? Name(tool).ToLowerInvariant() : "ferramenta";

    private static string ToolNeeded(IdleCause cause) => cause.Work switch
    {
        Assignment.Hunt => "lança ou faca",
        Assignment.Fish => "vara ou rede",
        _ => Tool(cause),
    };

    private static string Waiting(Assignment work) => work switch
    {
        Assignment.Water => "Há água para buscar",
        Assignment.Food => "Há frutas para colher",
        Assignment.Fish => "Há peixe para pescar",
        Assignment.Hunt => "Há bichos para caçar",
        Assignment.Wood => "Há árvores para cortar",
        Assignment.Stone => "Há pedra para quebrar",
        Assignment.Tend => "Os bichos esperam alguém",
        Assignment.Farm => "A lavoura espera alguém",
        Assignment.Clean => "Há sujeira para varrer",
        _ => "Há obra ou conserto",
    };

    private static string PlaceOf(Assignment work) => work switch
    {
        Assignment.Water => "a água",
        Assignment.Food => "as frutas",
        Assignment.Fish => "os peixes",
        Assignment.Wood => "as árvores",
        Assignment.Stone => "a pedra",
        Assignment.Farm => "a lavoura",
        Assignment.Clean => "a sujeira",
        Assignment.Hunt => "caça",
        _ => "a obra",
    };

    private static string Exhausted(Assignment work) => work switch
    {
        Assignment.Food => "as frutas ainda não cresceram",
        Assignment.Fish => "os peixes ainda não voltaram",
        Assignment.Wood => "não há árvore para cortar",
        Assignment.Stone => "a pedra acabou por ora",
        _ => "a fonte secou",
    };

    private static string Others(IdleCause cause)
    {
        var (one, many) = cause.Work switch
        {
            Assignment.Water => ("busca água", "buscam água"),
            Assignment.Food => ("colhe frutas", "colhem frutas"),
            Assignment.Fish => ("pesca", "pescam"),
            Assignment.Hunt => ("caça", "caçam"),
            Assignment.Wood => ("corta madeira", "cortam madeira"),
            Assignment.Stone => ("quebra pedra", "quebram pedra"),
            Assignment.Tend => ("cuida dos bichos", "cuidam dos bichos"),
            Assignment.Farm => ("cuida da lavoura", "cuidam da lavoura"),
            Assignment.Clean => ("varre a vila", "varrem a vila"),
            _ => ("cuida das obras", "cuidam das obras"),
        };
        return cause.Count == 1 ? $"1 pessoa já {one}" : $"{cause.Count} pessoas já {many}";
    }
}
