using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos das contas do estoque.</summary>
public static partial class Texts
{
    /// <summary>Mais longe do que isto, dizer em quantos dias o estoque acaba só assustaria.</summary>
    private const int FarDays = 12;

    public static string LedgerIntro =>
        "Com mais bocas e mais obras, já não dá para saber de cabeça o que o grupo gasta. A partir de hoje, tudo o que entra e sai do estoque fica anotado.\n\n" +
        LedgerLesson;

    private const string LedgerLesson =
        "Armazém, embaixo, mostra de onde veio e para onde foi cada coisa, e em quantos dias ela acaba nesse ritmo.\n\n" +
        "Ali você também pode guardar material para uma obra: o grupo busca mais e deixa de gastar com enfeites e calçamento.";

    public static string Name(StockFlow flow, ResourceKind resource) => flow switch
    {
        StockFlow.Gathered => resource switch
        {
            ResourceKind.Water => "Tirada da lagoa",
            ResourceKind.Wood => "Cortada na mata",
            ResourceKind.Stone => "Tirada das rochas",
            _ => "Frutas colhidas",
        },
        StockFlow.Fished => "Pesca",
        StockFlow.Butchered => "Caça e abate",
        StockFlow.Eggs => "Ovos",
        StockFlow.Harvested => "Colheita",
        StockFlow.Rain => "Chuva",
        StockFlow.Salvaged => "Demolição",
        StockFlow.Bought => "Comprada na banca",
        StockFlow.Landed => "Trazida no barco",
        StockFlow.Consumed => resource == ResourceKind.Water ? "O grupo bebeu" : "O grupo comeu",
        StockFlow.Campfire => "Fogueira",
        StockFlow.Hearths => "Fogo nas casas",
        StockFlow.Torches => "Tochas",
        StockFlow.Construction => "Construções",
        StockFlow.Repairs => "Consertos",
        StockFlow.Tools => resource == ResourceKind.Hide ? "Roupas" : "Ferramentas",
        StockFlow.Homes => "Melhorias nas moradias",
        StockFlow.Paving => "Calçamento",
        StockFlow.AnimalFeed => "Trato dos bichos",
        StockFlow.Fields => "Rega da lavoura",
        StockFlow.Feast => "Festas",
        StockFlow.Shared => "Dividida ou dada",
        StockFlow.Theft => "Levada escondido",
        StockFlow.Wolves => "Levada pelos lobos",
        StockFlow.Spoiled => "Estragou",
        _ => flow.ToString(),
    };

    /// <summary>O ritmo do estoque em uma ou duas frases.</summary>
    public static string Pace(Colony colony, ResourceKind resource)
    {
        if (colony.AveragedDays == 0)
        {
            return "As anotações começaram agora. Amanhã dá para dizer o ritmo do estoque.";
        }

        var balance = colony.RecentBalance(resource);
        if (balance is { In: 0, Out: 0 })
        {
            return "Nada entrou nem saiu nos últimos dias.";
        }

        var when = colony.AveragedDays == 1 ? "Ontem" : $"Nos {colony.AveragedDays} dias anteriores";
        var text = $"{when}, {(colony.AveragedDays == 1 ? "" : "por dia, ")}entraram {PerDay(balance.In, colony.AveragedDays)} e saíram {PerDay(balance.Out, colony.AveragedDays)}. ";
        return text + colony.DaysUntilEmpty(resource) switch
        {
            0 => "Nesse ritmo, acaba hoje.",
            1 => "Nesse ritmo, acaba amanhã.",
            { } days and <= FarDays => $"Nesse ritmo, acaba em {days} dias.",
            not null => "Está diminuindo devagar.",
            null when balance.Net == 0 => "Entra o mesmo que sai.",
            null => colony.Stock[resource] >= colony.StorageCapacity ? "O lugar está cheio." : "Está sobrando.",
        };
    }

    public static string DayTooltip(int day, StockBalance balance, bool isWhole) =>
        $"Dia {day}{(isWhole ? "" : ", incompleto")}: entraram {balance.In}, saíram {balance.Out}";

    /// <summary>O andamento do material guardado para uma obra.</summary>
    public static string Savings(Colony colony)
    {
        if (colony.SavingFor is not { } kind)
        {
            return "Escolha uma obra, e o grupo busca material a mais para ela.";
        }

        var parts = new[] { ResourceKind.Wood, ResourceKind.Stone }.Where(r => colony.ReservedOf(r) > 0)
            .Select(r => $"{Math.Min(colony.Stock[r], colony.ReservedOf(r))} de {colony.ReservedOf(r)} de {Name(r).ToLowerInvariant()}");
        var stopped = new[] { (Goal.Wood, ResourceKind.Wood), (Goal.Stone, ResourceKind.Stone) }
            .Where(g => colony.Stock[g.Item2] < colony.ReservedOf(g.Item2) && colony.Priorities[g.Item1] == PriorityLevel.Stopped)
            .Select(g => Name(g.Item2).ToLowerInvariant()).ToList();
        return $"{Name(kind)}: {JoinNames(parts)}. "
            + (colony.AreSavingsReady ? "Já dá para construir."
                : stopped.Count > 0 ? $"Ninguém busca {JoinNames(stopped)}: a prioridade está em Parar."
                : "Fogueira, consertos e ferramentas ainda podem usar esse material.");
    }

    /// <summary>O gasto que mais pesa, para completar o aviso de que algo está acabando.</summary>
    private static string SpendingNote(Colony colony, ResourceKind resource) =>
        colony.IsLedgerKnown && colony.NotableSpending(resource) is { } spending
            ? $". {Name(spending.Flow, resource)}: {spending.Percent}% do que saiu"
            : "";

    private static string PerDay(int total, int days)
    {
        var tenths = ((10 * total) + (days / 2)) / days;
        return tenths % 10 == 0 || tenths >= 100 ? $"{(tenths + (tenths >= 100 ? 5 : 0)) / 10}" : $"{tenths / 10},{tenths % 10}";
    }
}
