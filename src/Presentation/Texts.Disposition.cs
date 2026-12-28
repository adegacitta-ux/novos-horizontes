using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Como cada um acordou, por quê e o que isso muda no dia.</summary>
public static partial class Texts
{
    private static readonly string[] GoodDays = ["Acordou com o pé direito", "Um dia bom, sem explicação", "O corpo amanheceu leve", "Acordou cantarolando"];

    private static readonly string[] BadDays = ["Acordou com o pé esquerdo", "Um dia ruim, sem explicação", "O corpo amanheceu pesado", "Acordou de poucas palavras"];

    /// <summary>A disposição em poucas palavras e o que ela muda hoje; vazio para quem ainda não tem uma.</summary>
    public static string DispositionNote(Colony colony, Person person)
    {
        if (!colony.HasDisposition(person))
        {
            return "";
        }

        var today = person.Disposition!;
        var level = colony.DispositionLevelOf(person) switch
        {
            DispositionLevel.High => "Com disposição de sobra",
            DispositionLevel.Low => "Sem ânimo",
            _ => "Como em um dia comum",
        };
        var work = today.WorkPercent - 100;
        var breath = today.BreathPercent - 100;
        string[] effects =
        [
            work == 0 ? "" : $"rende {(work > 0 ? $"{work}% a mais" : $"{-work}% a menos")}",
            breath == 0 ? "" : breath > 0 ? "cansa menos" : "cansa mais",
            colony.DispositionLevelOf(person) == DispositionLevel.Low && !person.IsFounder ? "para mais cedo, se nada faltar" : "",
        ];
        var said = effects.Where(e => e != "").ToList();
        return said.Count == 0 ? $"{level}."
            : $"{level}: {(said.Count == 1 ? said[0] : string.Join(", ", said.SkipLast(1)) + " e " + said[^1])}.";
    }

    public static string Describe(DispositionFactor factor, Person person) => factor.Cause switch
    {
        DispositionCause.SleptWell => "Dormiu bem",
        DispositionCause.SleptLittle => "Dormiu pouco",
        DispositionCause.DarkHome => "Dormiu em casa sem fogo",
        DispositionCause.WokeHungry => "Acordou com fome",
        DispositionCause.WokeThirsty => "Acordou com sede",
        DispositionCause.GoodMeal => "Comeu bem na véspera",
        DispositionCause.WokeCold => "Passou frio à noite",
        DispositionCause.Sore => "O corpo ainda dói do trabalho de ontem",
        DispositionCause.Unwell => "Saúde fraca",
        DispositionCause.OldAge => "O peso da idade",
        DispositionCause.NearBirth => "O bebê está para nascer",
        DispositionCause.GoodMood => "Está de bem com a vida",
        DispositionCause.BadMood => "Anda com a cabeça cheia",
        DispositionCause.GoodDay => GoodDays[(person.Id + person.Disposition!.Day) % GoodDays.Length],
        _ => BadDays[(person.Id + person.Disposition!.Day) % BadDays.Length],
    };

    private const string DispositionLesson =
        "Ninguém acorda igual todo dia. O sono, a comida, o frio, a saúde, a idade, o humor e o cansaço da véspera mudam quanto cada um rende, quanto cansa e quando para. " +
        "Há também dias bons e ruins sem explicação, como na vida.\n\n" +
        "Clique em uma pessoa e veja Como acordou hoje, com as causas. Quem acorda sem ânimo larga o serviço mais cedo, mas só quando há água, comida e lenha para a noite.\n\n" +
        "Lenha em casa, comida guardada e uma noite inteira de sono resolvem quase tudo. Vale também para o fundador: cansado, ele para antes, mas nunca deixa de obedecer.";
}
