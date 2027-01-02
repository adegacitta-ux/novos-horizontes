using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O que cada um sabe fazer, o que está aprendendo e com quem.</summary>
public static partial class Texts
{
    /// <summary>O serviço como coisa que se sabe fazer.</summary>
    public static string Doing(Goal goal) => goal switch
    {
        Goal.Wood => "cortar madeira",
        Goal.Stone => "quebrar pedra",
        Goal.Food => "conseguir comida na mata e no mar",
        Goal.Works => "construir e consertar",
        Goal.Animals => "cuidar dos bichos",
        Goal.Fields => "cuidar da lavoura",
        Goal.Cleaning => "varrer a vila",
        _ => Name(goal).ToLowerInvariant(),
    };

    /// <summary>O que quem aprende faz agora e o que isso custa; vazio para quem já sabe.</summary>
    public static string LearningNote(Colony colony, Person person)
    {
        if (!colony.IsLearningKnown || !colony.IsNoviceNow(person))
        {
            return "";
        }

        var goal = colony.CraftNowOf(person)!.Value;
        var cost = goal == Goal.Works ? "gasta mais a ferramenta e pode estragar madeira" : "gasta mais a ferramenta";
        var knowledge = colony.KnowledgeOf(person, goal);
        var start = $"Aprendendo a {Doing(goal)}: {(knowledge == 0 ? "está no começo" : $"já sabe {knowledge}%")}.";
        return colony.TeacherOf(person) is { } teacher ? $"{start} {teacher.Name} está ao lado e ensina." : $"{start} Sem ninguém que ensine por perto, demora mais, {cost}.";
    }

    /// <summary>Na ficha: o que a pessoa está aprendendo e o que pode ensinar.</summary>
    private static string KnowledgeNote(Colony colony, Person person)
    {
        if (!colony.IsLearningKnown || person.IsVisitor)
        {
            return "";
        }

        var learning = colony.LearningOf(person).Select(g => $"{Doing(g)} ({colony.KnowledgeOf(person, g)}%)").ToList();
        var teaching = Colony.LearnableGoals.Where(g => colony.Teaches(person, g)).Select(Doing).ToList();
        return string.Join("\n", new[]
        {
            learning.Count == 0 ? "" : $"Ainda aprende a {string.Join(", ", learning)}.",
            teaching.Count == 0 ? "" : $"Pode ensinar a {string.Join(", ", teaching)}.",
        }.Where(t => t != ""));
    }

    private static string LearningLesson(Colony colony)
    {
        var rule = colony.Rules.Learning;
        return $"Ninguém nasce sabendo. Quem começa um serviço rende {rule.NovicePercent}% do comum, gasta mais a ferramenta e, nas obras, às vezes estraga madeira. " +
            "Com a prática, isso passa.\n\n" +
            $"Ao lado de quem já tem prática, no mesmo serviço, aprende {rule.TaughtPercent / 100} vezes mais depressa e não estraga nada. Rivais não se ensinam. " +
            "Quem ainda não sabe procura sozinho um serviço em que haja quem ensine, e também aprende nas horas livres.\n\n" +
            "Na ficha de cada pessoa, em Vida, Aptidões mostra o que ela aprende e o que pode ensinar. " +
            "A força muda muito de uma pessoa para outra, e quase tudo se ganha com prática: nenhum serviço é de homem ou de mulher.";
    }
}
