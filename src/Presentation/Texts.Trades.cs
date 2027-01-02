using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos dos ofícios.</summary>
public static partial class Texts
{
    /// <summary>A falta que já aparece no painel, em porcentagem do que leva uma casa a se dedicar.</summary>
    private const int VisibleNeed = 50;

    /// <summary>O ofício em poucas palavras, para completar "vive".</summary>
    public static string TradeOf(Goal goal) => goal switch
    {
        Goal.Water => "da água",
        Goal.Food => "da comida",
        Goal.Wood => "da madeira",
        Goal.Stone => "da pedra",
        Goal.Works => "das obras",
        Goal.Animals => "dos bichos",
        Goal.Fields => "da lavoura",
        Goal.Cleaning => "da limpeza",
        _ => Name(goal).ToLowerInvariant(),
    };

    public static string TradesIntro(Colony colony, GameEvent first)
    {
        var goal = first.Goal!.Value;
        return $"{NameOf(colony, first.PersonId)} reparou que {Lacking(goal)} e decidiu viver {TradeOf(goal)}. É o primeiro ofício daqui.\n\n" +
            TradesLesson;
    }

    private const string TradesLesson =
        "Quem tem um ofício cuida dele antes do resto e melhora com o tempo. A placa na entrada da moradia mostra do que a casa vive, " +
        "e os filhos podem seguir o mesmo caminho.\n\n" +
        "Você não escolhe por ninguém. Mas o que ficar em prioridade alta em Trabalho, na página Prioridades chama mais gente para esse ofício.";

    /// <summary>Ofício, desde quando e o que ele muda; vazio para quem faz de tudo.</summary>
    public static string TradeNote(Colony colony, Person person)
    {
        if (person.Trade is not { } trade)
        {
            return "";
        }

        var level = colony.TradeLevelOf(person);
        var rule = colony.Rules.Trades;
        var mastery = level switch
        {
            TradeLevel.Master => "É mestre no que faz",
            TradeLevel.Skilled => "Já tem boa prática",
            _ => "Ainda está começando",
        };
        return $"Vive {TradeOf(trade.Goal)} desde o dia {trade.SinceDay}. {mastery}: rende {rule.WorkPercent[level] - 100}% a mais nisso."
            + (trade.IdleDays > 1 ? $" Está sem serviço há {trade.IdleDays} dias." : "");
    }

    /// <summary>Quem vive de quê e o que mais tem faltado, para o painel de prioridades.</summary>
    public static string TradeSummary(Colony colony)
    {
        var goals = Enum.GetValues<Goal>();
        var held = goals.Select(g => (Goal: g, People: colony.TradersOf(g))).Where(t => t.People.Count > 0)
            .Select(t => $"{TradeOf(t.Goal)}, {JoinNames(t.People.Select(p => p.Name))}").ToList();
        var lacking = goals.Where(g => colony.TradeNeedPercent(g) >= VisibleNeed).Select(g => Name(g).ToLowerInvariant()).ToList();
        return (held.Count > 0 ? $"Ofícios: vivem {string.Join("; ", held)}." : "Ninguém tem um ofício ainda.")
            + (lacking.Count > 0 ? $" Falta gente para {JoinNames(lacking)}: alguma casa pode se dedicar a isso." : "");
    }

    private static string Lacking(Goal goal) => goal switch
    {
        Goal.Works => "sempre há obra e conserto esperando",
        Goal.Animals => "os bichos precisam de alguém todo dia",
        Goal.Fields => "a lavoura precisa de alguém todo dia",
        _ => $"vive faltando {Name(goal).ToLowerInvariant()}",
    };

    private static string JoinNames(IEnumerable<string> names)
    {
        var all = names.ToList();
        return all.Count < 2 ? string.Join("", all) : $"{string.Join(", ", all.SkipLast(1))} e {all[^1]}";
    }

    private static string DescribeTradeStart(Colony colony, int? personId, int? partnerId, Goal goal) => partnerId is null
        ? $"{NameOf(colony, personId)} decidiu viver {TradeOf(goal)}."
        : $"{NameOf(colony, personId)} e {NameOf(colony, partnerId)} decidiram viver {TradeOf(goal)}.";

    private static string DescribeTradeLesson(Colony colony, int? personId, int? teacherId, Goal goal) =>
        $"{NameOf(colony, personId)} vai seguir o ofício {TradeOf(goal)}, com {NameOf(colony, teacherId)}.";
}
