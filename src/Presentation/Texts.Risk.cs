using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O perigo do serviço pesado, o ferimento e a recuperação, sempre com a causa e o que fazer.</summary>
public static partial class Texts
{
    /// <summary>Na ficha: o ferimento, o perigo de agora ou o susto recente; vazio quando não há nada a dizer.</summary>
    public static string RiskNote(Colony colony, Person person)
    {
        if (!colony.IsRiskKnown || !person.IsAlive || person.IsVisitor)
        {
            return "";
        }

        var danger = DangerNote(colony, person);
        if (person.Wound is not { } wound)
        {
            return danger != "" ? danger : !colony.IsWary(person) ? ""
                : colony.IsStubborn(person) ? "Escapou por pouco há poucos dias e não ligou: continua no serviço pesado, com perigo ou sem."
                : "Escapou por pouco há poucos dias. Por prudência, deixa o serviço pesado quando há perigo.";
        }

        var state = $"{(wound.IsGrave ? "Ferimento grave" : "Ferimento leve")} no serviço de {Doing(wound.Goal)}: {colony.RecoveryOf(person)}% de recuperação.";
        var care = System.Enum.GetValues<NeedKind>().Any(n => person.GetNeed(n).Value == 0) ? "Com fome, sede ou frio, não sara."
            : colony.CarerOf(person) is { } carer ? $"{carer.Name} está por perto e cuida: sara mais depressa."
            : wound.IsGrave ? "Em casa, com alguém da família ou de confiança por perto, sara mais depressa." : "Descansar em casa ajuda a sarar.";
        return danger != "" ? $"{state} {danger}" : $"{state} {care}";
    }

    private static string DangerNote(Colony colony, Person person)
    {
        if (colony.HeavyWorkOf(person) is not { } goal || colony.RiskCausesOf(person, goal) is not { Count: > 0 } causes)
        {
            return "";
        }

        var why = Causes(causes);
        return !colony.IsDangerous(person, goal) ? $"Atenção no serviço: {why}. Se outro problema se juntar, pode haver um acidente."
            : causes.Contains(RiskCause.Hurt) ? $"Perigo de morte: {why}. Pare o serviço pesado até sarar."
            : $"Perigo agora: {why}. {Remedy(causes)}";
    }

    private static string Causes(IReadOnlyList<RiskCause> causes) =>
        LowerFirst(causes.Count == 1 ? Name(causes[0]) : string.Join(", ", causes.SkipLast(1).Select(c => LowerFirst(Name(c)))) + " e " + LowerFirst(Name(causes[^1])));

    private static string Name(RiskCause cause) => cause switch
    {
        RiskCause.Novice => "Não sabe o serviço e não há quem ensine por perto",
        RiskCause.Tired => "Está sem fôlego",
        RiskCause.LowSpirits => "Acordou sem ânimo",
        RiskCause.Wet => "Está tudo molhado e escorregadio",
        RiskCause.WornTool => "A ferramenta está no fim",
        RiskCause.Unwell => "A saúde está fraca",
        _ => "Está com um ferimento",
    };

    /// <summary>O que resolve primeiro: basta tirar uma causa para o perigo passar.</summary>
    private static string Remedy(IReadOnlyList<RiskCause> causes) => causes.Select(c => c switch
    {
        RiskCause.Tired => "Uma pausa já diminui o perigo.",
        RiskCause.WornTool => "Conserte a ferramenta na bancada ou faça outra.",
        RiskCause.Novice => "Trabalhar ao lado de quem sabe diminui o perigo.",
        RiskCause.Unwell => "Comida, água e calor recuperam a saúde.",
        RiskCause.Wet => "Espere o tempo firmar.",
        _ => "",
    }).FirstOrDefault(t => t != "") ?? "";

    private static string DescribeRisk(Colony colony, GameEvent happened)
    {
        var who = NameOf(colony, happened.PersonId);
        var causes = happened.Risks is { Count: > 0 } risks ? $" Por quê: {Causes(risks)}." : "";
        return happened.Kind switch
        {
            EventKind.WorkScare => $"Foi por pouco: {Close(happened.Goal!.Value, who)}.{causes} Na próxima, alguém pode se ferir. " +
                (happened.Risks is { } r ? Remedy(r) : ""),
            EventKind.WorkerHurt when happened.Amount > 0 =>
                $"Acidente grave: {who} se feriu no serviço de {Doing(happened.Goal!.Value)}.{causes} Precisa ficar em casa até sarar. Trabalhar assim pode matar.",
            EventKind.WorkerHurt =>
                $"{who} se machucou no serviço de {Doing(happened.Goal!.Value)}.{causes} Vai render menos por uns dias. Longe do serviço pesado, sara; insistir pode acabar mal.",
            _ => $"{who} já sarou do ferimento e pode voltar ao serviço pesado.",
        };
    }

    private static string Close(Goal goal, string who) => goal switch
    {
        Goal.Wood => $"a árvore caiu para o lado errado, bem perto de {who}",
        Goal.Stone => $"uma pedra rolou e quase pegou {who}",
        _ => $"uma viga escapou e quase acertou {who}",
    };

    /// <summary>De que a pessoa morreu, no serviço; vazio se não foi acidente.</summary>
    private static string AccidentAt(Goal goal) => $"em um acidente no serviço de {Doing(goal)}";

    private static string RiskLesson(Colony colony) =>
        "Cortar árvore, quebrar pedra e levantar obra pedem atenção. Nenhum acidente vem de um problema só: é preciso juntar dois ou mais, " +
        "como cansaço, chuva, ferramenta no fim, pouca prática, saúde fraca ou um dia sem ânimo. A pedra é a mais perigosa.\n\n" +
        $"Primeiro vem um susto, e o aviso diz a causa. Por {colony.Rules.Risk.WaryDays} dias a pessoa deixa o serviço quando há perigo. Os teimosos continuam, e podem se ferir. " +
        "Quem lidera segue as suas ordens: decidir parar é com você.\n\n" +
        "O ferimento leve atrapalha por uns dias. O grave deixa a pessoa em casa, e sara mais depressa com comida, calor e alguém de confiança por perto. " +
        "Insistir no serviço pesado com um ferimento pode matar.\n\n" +
        "Prioridade alta faz todos arriscarem mais, menos quem está de cama. A ficha de cada pessoa mostra o perigo de agora e a recuperação.";
}
