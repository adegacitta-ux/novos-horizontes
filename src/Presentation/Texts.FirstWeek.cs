using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>Os dias 2 a 7: objetivos, a escolha dos mantimentos, as histórias e o balanço da semana.</summary>
public static partial class Texts
{
    /// <summary>O nome de cada dia da primeira semana.</summary>
    public static string WeekTitle(int day) => day switch
    {
        2 => "Dia 2: a primeira refeição",
        3 => "Dia 3: ninguém sobrevive sozinho",
        4 => "Dia 4: o acampamento cresce",
        5 => "Dia 5: a terra tem seus perigos",
        6 => "Dia 6: em volta da fogueira",
        _ => "Dia 7: o primeiro passo para o futuro",
    };

    public static string Describe(WeekTask task, Colony colony)
    {
        var name = NameOf(colony, task.PersonId);
        var text = task.Goal switch
        {
            WeekGoal.Provisions => "Decidir sobre os mantimentos",
            WeekGoal.Water => "Guardar água",
            WeekGoal.Food => "Guardar comida",
            WeekGoal.GiveTasks => "Dar uma tarefa a cada um",
            WeekGoal.Storehouse => "Erguer o armazém",
            WeekGoal.Tents => "Uma barraca para cada um",
            WeekGoal.FirstTool => "Fabricar a primeira ferramenta",
            WeekGoal.Firewood => "Juntar lenha para duas noites",
            WeekGoal.KeepFire => "Manter a fogueira acesa",
            WeekGoal.WinterFood => "Guardar comida para o inverno",
            _ => $"Desejo de {name}: {Name(colony.WishOf(colony.FindPerson(task.PersonId!.Value)!)!)}",
        };
        return $"{(task.IsDone ? "✓" : "•")} {text}{(task.Target > 1 && !task.IsDone ? $": {task.Progress} de {task.Target}" : "")}"
            + (task.IsLate ? " (de antes)" : "");
    }

    private static string Name(Wish wish) => wish.Kind switch
    {
        WishKind.Workbench => "uma bancada",
        WishKind.FoodStock => $"{wish.Amount} de comida guardada",
        _ => "roupa de pele para todos",
    };

    private static string DescribeProvisions(Colony colony)
    {
        var (food, rule) = (colony.Stock[ResourceKind.Food], colony.Rules.FirstWeek);
        return $"OS MANTIMENTOS DO BARCO\n\nRestam {food} de comida, e ninguém comeu direito desde a travessia. O grupo olha para você.\n\n"
            + $"Comer bem hoje: gasta {colony.ProvisionsMeal} de comida agora. Todos se fartam e, por {rule.ProvisionsDays} dias, o trabalho cansa menos.\n\n"
            + $"Poupar: por {rule.ProvisionsDays} dias cada um come pouco mais da metade. A comida dura mais, mas o corpo se recupera devagar, e as pausas aumentam.\n\nO que o grupo faz?";
    }

    /// <summary>A história de alguém, o que essa pessoa quer e no que ela é boa.</summary>
    public static string StoryText(Colony colony, Person person)
    {
        var wish = colony.WishOf(person) is not { } wanted ? "" : "\n\n" + (
            colony.IsWishGranted(person) || colony.ProgressOf(wanted).Progress >= colony.ProgressOf(wanted).Target
                ? wanted.Kind switch
                {
                    WishKind.Workbench => $"{person.Name} já tem a bancada que queria. O desejo foi atendido.",
                    WishKind.FoodStock => $"Já há {colony.ProgressOf(wanted).Progress} de {wanted.Amount} de comida guardada. {person.Name} pode sossegar: o desejo foi atendido.",
                    _ => $"{person.Name} já tem roupa de pele para todos. O desejo foi atendido.",
                }
                : wanted.Kind switch
                {
                    WishKind.Workbench => $"{person.Name} gostaria de ter uma bancada aqui.",
                    WishKind.FoodStock => $"{person.Name} só vai sossegar quando houver {wanted.Amount} de comida guardada.",
                    _ => $"{person.Name} quer ver cada um com a sua roupa de pele antes do inverno.",
                } + $" Se isso acontecer, vai trabalhar com mais vontade: {colony.Rules.FirstWeek.GrantedWorkPercent - 100}% a mais.");
        var talent = colony.TalentOf(person) is { } skill ? $"\n\nEntre todos, destaca-se por {Talent(skill)}." : "";
        return $"JUNTO DO FOGO, {person.Name.ToUpperInvariant()} CONTA DE ONDE VEIO\n\n“{colony.PastOf(person)}”{wish}{talent}";
    }

    /// <summary>A história e o desejo, para reler no painel da pessoa; vazio antes de ela contar.</summary>
    public static string PastNote(Colony colony, Person person) => colony.PastOf(person) is not { } past ? ""
        : $"“{past}”" + (colony.WishOf(person) is { } wish
            ? $"\n\nDesejo: {Name(wish)}{(colony.IsWishGranted(person) ? ". Já se cumpriu." : ".")}" : "");

    /// <summary>A semana como ela foi, só com o que existe de verdade no acampamento.</summary>
    public static string FirstWeekSummary(Colony colony)
    {
        var living = colony.People.Where(p => p.IsAlive).ToList();
        var sheltered = living.Count(p => colony.TentOf(p) is { IsComplete: true });
        var lost = colony.People.Where(p => !p.IsAlive).Select(p => p.Name).ToList();
        var built = colony.Buildings.Where(b => b.IsComplete && b.Kind != BuildingKind.Tent).Select(b => Name(b.Kind).ToLowerInvariant()).Distinct().ToList();
        var granted = living.Where(colony.IsWishGranted).Select(p => p.Name).ToList();
        var waiting = living.Where(p => colony.WishOf(p) is not null && !colony.IsWishGranted(p)).ToList();
        var parts = new List<string>
        {
            "A PRIMEIRA SEMANA",
            lost.Count == 0
                ? $"{(living.Count == 1 ? "Uma pessoa continua" : $"{living.Count} pessoas continuam")} de pé, e {(sheltered == living.Count ? "todas têm" : $"{sheltered} têm")} onde dormir."
                : $"{Join(lost)} não {(lost.Count == 1 ? "chegou" : "chegaram")} até aqui. {living.Count} continuam, e {sheltered} têm onde dormir.",
            (built.Count > 0 ? $"Já estão de pé: {Join(built)}. " : "Ainda não há nada além das barracas. ")
                + $"No estoque há {colony.Stock[ResourceKind.Water]} de água, {colony.Stock[ResourceKind.Food]} de comida e {colony.Stock[ResourceKind.Wood]} de madeira.",
        };
        if (granted.Count > 0)
        {
            parts.Add($"{Join(granted)} {(granted.Count == 1 ? "teve" : "tiveram")} o desejo atendido.");
        }

        if (waiting.Count > 0)
        {
            parts.Add($"Ainda esperam: {Join([.. waiting.Select(p => $"{p.Name}, por {Name(colony.WishOf(p)!)}")])}. Isso continua valendo.");
        }

        var winter = (colony.Rules.DaysPerSeason * 3) + 1;
        parts.Add($"O inverno chega no dia {winter}, e pede {colony.WinterFoodTarget} de comida e {colony.WinterWoodTarget} de madeira. Daqui em diante, a ordem das coisas é você quem escolhe.");
        return string.Join("\n\n", parts);
    }
}
