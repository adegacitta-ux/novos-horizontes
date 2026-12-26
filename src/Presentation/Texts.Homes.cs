using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos da moradia que cresce: barraca, cabana, casa e a casa de quem se casa.</summary>
public static partial class Texts
{
    public static string Name(HomeStage stage) => stage switch
    {
        HomeStage.House => "Casa",
        HomeStage.Cabin => "Cabana",
        _ => "Barraca",
    };

    /// <summary>"Barraca de Ana", "Casa de Ana e Bento", "Sua cabana".</summary>
    private static string HomeName(Colony colony, Building home)
    {
        var (owner, partner) = (home.OwnerId, home.PartnerId);
        var stage = Name(home.Stage);
        if (owner is null)
        {
            return $"{stage} vazia";
        }

        return owner != colony.Founder.Id && partner != colony.Founder.Id
            ? $"{stage} de {NameOf(colony, owner)}{(partner is null ? "" : $" e {NameOf(colony, partner)}")}"
            : partner is null ? $"Sua {stage.ToLowerInvariant()}"
            : $"Sua {stage.ToLowerInvariant()}, com {NameOf(colony, owner == colony.Founder.Id ? partner : owner)}";
    }

    /// <summary>O nome sem a companhia de quem lidera, para caber no meio da frase.</summary>
    private static string HomeShortName(Colony colony, Building home) => HomeName(colony, home).Split(',')[0];

    /// <summary>"a sua cabana", "a casa de Ana e Bento": a moradia de uma pessoa no meio da frase.</summary>
    private static string HomeOf(Colony colony, int? personId) =>
        colony.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Tent && personId is { } id && b.Shelters(id)) is { } home
            ? $"a {LowerFirst(HomeShortName(colony, home))}" : personId == colony.Founder.Id ? "a sua barraca" : $"a barraca de {NameOf(colony, personId)}";

    /// <summary>"barraca", "cabana" ou "casa", conforme onde a pessoa dorme.</summary>
    private static string HomeWord(Colony colony, Person person) => Name(colony.TentOf(person)?.Stage ?? HomeStage.Tent).ToLowerInvariant();

    /// <summary>De quem é a obra ou a casa: "Ana e Bento", "Ana".</summary>
    private static string Dwellers(Colony colony, int? one, int? other) =>
        other is null ? NameOf(colony, one) : $"{NameOf(colony, one)} e {NameOf(colony, other)}";

    private static string DescribeHomeStarted(GameEvent happened, Colony colony) => happened.OtherId is not null
        ? $"{Dwellers(colony, happened.PersonId, happened.OtherId)} começaram a casa dos dois. Até ela ficar pronta, continuam dormindo onde estão."
        : $"Começou a obra: a moradia de {NameOf(colony, happened.PersonId)} vai virar {Name(happened.Stage!.Value).ToLowerInvariant()}, no mesmo lugar.";

    private static string DescribeHomeRaised(int? one, int? other, HomeStage stage, IReadOnlyList<int> builders, Colony colony)
    {
        var hands = builders.Count == 0 ? "" : $" Ergueram: {JoinNames([.. builders.Select(id => NameOf(colony, id))])}.";
        return other is not null
            ? $"Ficou pronta a casa de {Dwellers(colony, one, other)}.{hands}"
            : $"A moradia de {NameOf(colony, one)} virou {Name(stage).ToLowerInvariant()}{(stage == HomeStage.Cabin ? " de madeira" : " de madeira e pedra")}.{hands}";
    }

    private static IReadOnlyList<int> BuildersOf(Colony colony, int? buildingId, HomeStage? stage) =>
        buildingId is { } id && colony.RecordOf(id)?.Steps?.LastOrDefault(s => s.Stage == stage) is { } step ? step.Builders : [];

    /// <summary>A próxima etapa, no painel da moradia: o que falta para ela, ou como vai a obra.</summary>
    private static void AddHomeWork(Colony colony, Building home, List<SheetLine> lines, List<SheetAction> actions)
    {
        if (home.Rebuild is { } next)
        {
            var rule = colony.WorkRuleOf(home);
            var share = (float)home.WorkDone / rule.WorkMinutes;
            lines.Add(new SheetLine($"Virando {Name(next).ToLowerInvariant()}", $"{100 * home.WorkDone / rule.WorkMinutes}%", share));
            var hands = colony.People.Where(p => p is { IsAlive: true, Order.Kind: OrderKind.Build } && p.Order.TargetId == home.Id).Select(Called).ToList();
            lines.Add(new SheetLine("   Na obra", hands.Count == 0 ? "ninguém agora" : JoinNames(hands)));
            if (colony.MissingAt(home) is > 0 and var missing)
            {
                lines.Add(new SheetLine("   Falta chegar", $"{missing} de material"));
            }

            actions.Add(new SheetAction(SheetCommand.Use, colony.IsNight && colony.TentOf(colony.Founder) == home ? "Entrar e dormir" : "Ajudar na obra"));
            return;
        }

        if (Colony.NextStageOf(home) is not { } stage || !colony.IsSettlement)
        {
            return;
        }

        var work = colony.Rules.Homes.RuleFor(stage, home.Stage);
        var result = colony.CanRaiseHome(home.Id);
        lines.Add(new SheetLine($"Para virar {Name(stage).ToLowerInvariant()}", Cost(work.WoodCost, work.StoneCost)));
        actions.Add(new SheetAction(SheetCommand.RaiseHome, $"Erguer a {Name(stage).ToLowerInvariant()}", result switch
        {
            CommandResult.Ok => null,
            CommandResult.NeedsCare when colony.NeedsRepair(home) => "Antes, conserte o telhado.",
            CommandResult.NeedsCare => $"Antes, falta ajeitar: {NextComfort(home)}. Quem mora aqui faz isso no tempo livre.",
            _ => Describe(result),
        }));
    }

    private static string HomesLesson(HomeRule rule) =>
        "Uma barraca bem cuidada, com tapete, varal e canteiro e sem goteira, pode virar uma cabana de madeira e, depois, uma casa de madeira e pedra, no mesmo lugar. " +
        $"A cabana usa {rule.Cabin.WoodCost} de madeira; a casa, mais {rule.House.WoodCost} de madeira e {rule.House.StoneCost} de pedra.\n\n" +
        "Cada etapa protege mais do frio e se gasta menos com a chuva. Durante a obra, quem mora ali continua dormindo na barraca.\n\n" +
        "Os moradores começam sozinhos quando sobra material, menos no inverno. A sua, só quando você mandar: clique nela.\n\n" +
        "Quem forma um casal ergue logo a casa dos dois. A outra barraca é desmontada quando a casa fica pronta.";
}
