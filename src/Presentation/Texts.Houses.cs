using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos do clima de cada casa e das mágoas de onde nascem as rivalidades.</summary>
public static partial class Texts
{
    /// <summary>"Ana e Bento": quem mora na casa. Com muita gente, os dois primeiros e quantos mais.</summary>
    public static string NameOf(House house)
    {
        var names = house.Members.OrderBy(m => m == house.Head ? 0 : 1).Select(Called).ToList();
        return names.Count <= 3 ? JoinNames(names) : $"{names[0]}, {names[1]} e mais {names.Count - 2}";
    }

    /// <summary>"Ana, Bento…", para a lista, em que o número de moradores já vem ao lado.</summary>
    public static string ShortNameOf(House house) =>
        house.Members.Count <= 3 ? NameOf(house) : string.Join(", ", house.Members.OrderBy(m => m == house.Head ? 0 : 1).Take(2).Select(Called)) + "…";

    /// <summary>"Tensa: o pagamento não veio, desde o dia 14 (Bento)". A falta grave aparece antes do humor.</summary>
    public static string ClimateLine(HouseClimate climate, Colony colony)
    {
        var who = climate.House.Members.Count > 1 ? $" ({climate.Person.Name})" : "";
        var trouble = climate.Trouble is { } wrong ? $"{Name(wrong)}{who}. " : "";
        if (climate.Level is not { } level)
        {
            return trouble != "" ? trouble.TrimEnd() : "O humor de quem lidera é você quem decide.";
        }

        if (climate.Feeling is not { Cause: { } cause } feeling)
        {
            return $"{trouble}{Climate(level)}.";
        }

        // A fome e o luto já estão ditos na frente; repetir a causa só cansa.
        var isSaid = climate.Trouble is HouseTrouble.Hunger && cause == MoodCause.Hunger || climate.Trouble is HouseTrouble.Thirst && cause == MoodCause.Thirst
            || climate.Trouble is HouseTrouble.Cold && cause == MoodCause.Cold || climate.Trouble is HouseTrouble.Hurt && cause == MoodCause.Hurt;
        var since = SinceDay(feeling.Since, colony);
        return isSaid ? $"{Name(climate.Trouble!.Value)}, {since}{who}. {Climate(level)}."
            : $"{trouble}{Climate(level)}: {LowerFirst(Describe(new MoodFactor(cause, 0, feeling.PersonId), colony))}, {since}{(trouble == "" ? who : "")}.";
    }

    /// <summary>"Bento ficou com o único machado": o fato de onde a mágoa nasceu.</summary>
    public static string Describe(Grievance fact, Colony colony) => $"{NameOf(colony, fact.ById)} " + fact.Kind switch
    {
        GrievanceKind.BrokenTool => $"quebrou {TheTool(fact.Tool)} de todos",
        GrievanceKind.KeptTool => $"ficou com {TheTool(fact.Tool, "únic")}, e o trabalho foi à mão",
        GrievanceKind.RestedInNeed => $"descansou quando faltava {Name(fact.Goal ?? Goal.Food).ToLowerInvariant()}",
        GrievanceKind.AteWhileHungry => "tinha comido, e o outro prato estava vazio",
        GrievanceKind.Theft => "tirou comida do armazém escondido",
        GrievanceKind.Unpaid => "não pagou o combinado",
        _ => "não devolveu o que o banco emprestou",
    };

    /// <summary>"No dia 14, Bento ficou com o único machado."</summary>
    public static string GrievanceNote(Grievance? fact, Colony colony) =>
        fact is null ? "" : $" No dia {new GameTime(fact.Minute).Day}, {Describe(fact, colony)}.";

    /// <summary>As mágoas que ainda não viraram rivalidade: é o aviso antes da briga.</summary>
    public static IEnumerable<string> Grudges(Colony colony, Person person) => colony.GrudgesOf(person).Select(b =>
        (b.Grievance!.ById == person.Id ? $"{NameOf(colony, b.Other(person.Id))} guarda uma mágoa." : $"Guarda uma mágoa de {NameOf(colony, b.Other(person.Id))}.")
        + GrievanceNote(b.Grievance, colony));

    private static string SinceDay(long minute, Colony colony)
    {
        var day = new GameTime(minute).Day;
        return day == colony.Time.Day ? "desde hoje" : $"desde o dia {day}";
    }

    private static string Climate(MoodLevel level) => level switch
    {
        MoodLevel.Content => "De bem com a vida",
        MoodLevel.Calm => "Tranquila",
        MoodLevel.Tense => "Tensa",
        _ => "No limite",
    };

    private static string Name(HouseTrouble trouble) => trouble switch
    {
        HouseTrouble.Hunger => "Passa fome",
        HouseTrouble.Thirst => "Passa sede",
        HouseTrouble.Cold => "Passa frio",
        HouseTrouble.Leaving => "Pensa em ir embora",
        HouseTrouble.Hurt => "Saúde fraca",
        _ => "Em luto",
    };

    /// <summary>"o machado", "a única lança".</summary>
    private static string TheTool(ToolKind? tool, string adjective = "")
    {
        var kind = tool ?? ToolKind.Axe;
        var letter = kind is ToolKind.Knife or ToolKind.Spear or ToolKind.FishingRod or ToolKind.Net or ToolKind.Coat ? "a" : "o";
        return $"{letter} {(adjective == "" ? "" : $"{adjective}{letter} ")}{Name(kind).ToLowerInvariant()}";
    }
}
