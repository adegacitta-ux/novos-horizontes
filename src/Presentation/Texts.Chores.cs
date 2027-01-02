using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>O serviço de que ninguém gosta: quem faz, quem se queixa e como a vila divide.</summary>
public static partial class Texts
{
    public static string Name(ChoreShare share) => share switch
    {
        ChoreShare.Volunteers => "Quem quiser",
        ChoreShare.Turns => "Rodízio",
        _ => "Recompensa",
    };

    /// <summary>O que cada escolha dá e o que ela custa.</summary>
    public static string Describe(ChoreShare share, Colony colony) => share switch
    {
        ChoreShare.Volunteers => "Faz quem tem mais jeito. Anda depressa, mas recai sempre sobre os mesmos, e eles se queixam.",
        ChoreShare.Turns => "Cada adulto na sua vez. Quase ninguém se queixa, mas quem não tem jeito demora mais.",
        _ => $"Quem faz come uma porção a mais ({colony.Rules.Chores.RewardFood} de comida por pessoa, por dia) e não se queixa. Se a comida faltar, a porção não sai.",
    };

    public static string WatchNote(Colony colony) => !colony.KeepsWatch ? "Ninguém vigia: todos dormem, e os lobos chegam sem aviso."
        : !colony.AreWolvesKnown ? "Por enquanto, não há do que vigiar à noite."
        : colony.Watcher is { } watcher ? $"{watcher.Name} está de vigia junto do fogo."
        : "Uma pessoa passa a noite junto do fogo, espanta os lobos e dorme de manhã.";

    /// <summary>Quem se queixa agora, e de quê; vazio se ninguém.</summary>
    public static string ResentSummary(Colony colony)
    {
        var upset = colony.People.Where(p => p.IsAlive && p.Resents is not null).ToList();
        return upset.Count == 0 ? "" : $"Se queixa{(upset.Count == 1 ? "" : "m")} do serviço ruim: {JoinNames(upset.Select(p => $"{p.Name}, de {Doing(p.Resents!.Value)}"))}.";
    }

    /// <summary>Na ficha: o que a pessoa tem feito do serviço ruim e o que sente; vazio se nada pesa.</summary>
    public static string ChoreNote(Colony colony, Person person)
    {
        if (!colony.AreChoresKnown || !person.IsAlive || person.IsVisitor)
        {
            return "";
        }

        return person.Resents is { } upset ? $"Cansou de {Doing(upset)}: faz muito mais do que os outros. {Relief(colony.ChoreShare)}"
            : colony.Watcher == person ? "Passa a noite de vigia e vai dormir de manhã."
            : colony.IsSleepingAfterWatch(person) ? $"Passou a noite de vigia. Dorme até as {colony.Rules.Chores.SleepUntilHour}h."
            : person.RewardedDay == colony.Time.Day ? "Ganhou uma porção a mais pelo serviço que ninguém quer."
            : "";
    }

    private static string Doing(ChoreKind chore) => chore switch
    {
        ChoreKind.Cleaning => "varrer a vila",
        ChoreKind.Stone => "carregar pedra",
        _ => "vigiar à noite",
    };

    private static string Relief(ChoreShare share) => share switch
    {
        ChoreShare.Volunteers => "O rodízio ou a recompensa, em Trabalho, na página Prioridades, resolvem.",
        ChoreShare.Turns => "Com o rodízio, passa em alguns dias.",
        _ => "A recompensa não saiu: falta comida para ela.",
    };

    private static string DescribeChore(Colony colony, GameEvent happened)
    {
        var who = NameOf(colony, happened.PersonId);
        if (happened.Kind == EventKind.WatchDroveWolves)
        {
            return $"{who} gritou, ergueu a tocha e os lobos recuaram. Os bichos estão a salvo.";
        }

        var others = happened.Amount > 1 ? $" {(happened.Amount == 2 ? "Outra pessoa pensa" : $"Outras {happened.Amount - 1} pessoas pensam")} o mesmo." : "";
        return $"{who} reclama: {Complaint(happened.Chore!.Value)}{others} {Relief(colony.ChoreShare)}";
    }

    private static string Complaint(ChoreKind chore) => chore switch
    {
        ChoreKind.Cleaning => "“Por que sou sempre eu que varro?”",
        ChoreKind.Stone => "“A pedra sobra sempre para mim.”",
        _ => "“Faz dias que eu não durmo de noite.”",
    };

    private static string DirtyAlert(Alert alert) => "A vila está suja, e isso pesa no humor de todos. " + alert.Cause switch
    {
        ShortageCause.Stopped => "Limpeza está em Parar. Aumente em Prioridades",
        ShortageCause.BeingSolved => "Já há gente varrendo",
        _ => "Ninguém livre para varrer. Aumente Limpeza em Prioridades",
    };

    private const string ChoresLearned =
        "Há serviço que ninguém quer: varrer a vila, carregar pedra e vigiar à noite. Quem faz sempre vai reclamar. Em Trabalho, na página Prioridades, escolha como dividir.";

    private static string ChoresLesson(Colony colony) =>
        "A vila grande suja o chão todo dia, a pedra pesa e, com lobos por perto, alguém precisa passar a noite acordado. Ninguém gosta desses serviços. " +
        "Quem faz muito mais do que os outros se cansa disso e reclama.\n\n" +
        $"Em Trabalho, na página Prioridades, você escolhe como dividir. {Name(ChoreShare.Volunteers)}: {LowerFirst(Describe(ChoreShare.Volunteers, colony))} " +
        $"{Name(ChoreShare.Turns)}: {LowerFirst(Describe(ChoreShare.Turns, colony))} {Name(ChoreShare.Reward)}: {LowerFirst(Describe(ChoreShare.Reward, colony))}\n\n" +
        "Sujeira demais incomoda todo mundo. Limpeza também tem prioridade própria.\n\n" +
        $"Quem vigia fica junto do fogo, com uma tocha, e espanta os lobos que chegam perto dos bichos. Dorme até as {colony.Rules.Chores.SleepUntilHour}h do dia seguinte. " +
        "Dá para dispensar a vigia, e então os bichos ficam por conta das tochas e da sorte.\n\n" +
        "Quem vive da pedra não reclama dela: é o seu ofício.";
}
