using System;
using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos das moedas e da banca.</summary>
public static partial class Texts
{
    public static string MarketIntro(Colony colony, int each) =>
        $"A banca está de pé. No fundo do barco havia um saco de moedas que não serviam para nada; agora cada pessoa ficou com {each}, " +
        "e uma parte foi para a caixa comum.\n\n" +
        MarketLesson +
        (colony.Founder.Cargo is null ? "Você também pode vender: colha algo, clique na banca e venda." : "Você também pode vender: clique na banca para vender o que está nas suas mãos.");

    private const string MarketLesson =
        "Com o estoque do grupo em dia, cada casa pode buscar algo por conta própria e vender. O que uma casa gasta, outra ganha. " +
        "O preço sobe quando alguém fica sem comprar e cai quando sobra mercadoria.\n\n" +
        "Ninguém depende de dinheiro para viver: o estoque do grupo continua servindo a todos. ";

    public static string Coins(int amount) => amount == 1 ? "1 moeda" : $"{amount} moedas";

    /// <summary>"Ana e Pedro", "Ana e 1 criança", "Você".</summary>
    public static string Name(House house, Colony colony)
    {
        var partner = colony.PartnerOf(house.Head);
        var names = house.Members.Where(m => m == house.Head || m == partner).Select(m => m.IsFounder ? "Você" : m.Name).ToList();
        var children = house.Members.Count - names.Count;
        return JoinNames(children == 0 ? names : names.Append(children == 1 ? "1 criança" : $"{children} crianças"));
    }

    /// <summary>As moedas da casa e o que ela tem à venda; vazio antes de haver moedas.</summary>
    public static string PurseNote(Colony colony, Person person)
    {
        if (!colony.AreCoinsKnown || person.IsVisitor || !person.IsAlive)
        {
            return "";
        }

        var house = colony.HouseOf(person);
        var onSale = colony.OnSaleFrom(house);
        return $"{(house.Members.Count > 1 ? "A casa tem" : "Tem")} {Coins(house.Coins)}" + (onSale > 0 ? $" e {onSale} à venda na banca." : ".")
            + JobNote(colony, person) + BankNote(colony, person) + EditorNote(colony, person);
    }

    /// <summary>O que há na banca e o que o clique faz.</summary>
    private static string MarketText(Colony colony)
    {
        var goods = string.Join(", ", colony.Goods.Select(g => $"{colony.OnSale(g)} de {Name(g).ToLowerInvariant()} a {Coins(colony.PriceOf(g))}"));
        var rule = colony.Rules.Market;
        var hint = colony.Founder.Cargo is { } cargo && colony.Goods.Contains(cargo.Resource) && cargo.Hides == 0 ? "Clique para ver e vender o que você leva"
            : colony.OnSale(ResourceKind.Food) == 0 ? ""
            : colony.Founder.GetNeed(NeedKind.Food).Value < rule.MealBelow ? "Clique para ver e comprar uma refeição" : "";
        return $"Banca: {goods}" + (hint == "" ? "" : $". {hint}");
    }

    /// <summary>O preço de hoje e o que o fez mudar no último fechamento.</summary>
    public static string PriceNote(Colony colony, ResourceKind good)
    {
        var closed = colony.MarketDays.LastOrDefault(d => d.Good == good && d.Price != colony.PriceOf(good));
        return closed is null ? "Preço parado."
            : colony.PriceOf(good) > closed.Price
                ? $"Subiu: {(closed.Missed == 1 ? "1 casa ficou" : $"{closed.Missed} casas ficaram")} sem comprar no dia {closed.Day}."
                : $"Caiu: sobrou mercadoria no dia {closed.Day}.";
    }

    public static string PriceTooltip(MarketDay day) =>
        $"Dia {day.Day}: {Coins(day.Price)}. Chegaram {day.Brought}, venderam {day.Sold}" +
        (day.Missed > 0 ? $", {(day.Missed == 1 ? "1 casa ficou" : $"{day.Missed} casas ficaram")} sem" : "");

    public static string ChestNote(Colony colony) =>
        $"Caixa comum: {Coins(colony.Chest)}. Ela só compra na banca quando o estoque do grupo não chega ao fim do dia.";

    /// <summary>O que a pessoa faz por conta própria, com moedas ou para ganhá-las; nulo se é outra coisa.</summary>
    private static string? Dealing(Colony colony, Person person)
    {
        if (Working(colony, person) is { } job)
        {
            return job;
        }

        var isServed = person.StoringMinutes > 0;
        if (person.Order is { Kind: OrderKind.Shop, Good: { } good } order)
        {
            return order.ForGroup
                ? $"{(isServed ? "Comprando" : "Indo comprar")} {Name(good).ToLowerInvariant()} para o grupo\nMotivo: o estoque não chega ao fim do dia"
                : good == ResourceKind.Food ? isServed ? "Comprando uma refeição na banca" : "Indo comprar uma refeição na banca"
                : isServed ? "Comprando madeira para a casa" : "Indo comprar madeira para a casa";
        }

        var isGathering = person.Order?.Kind == OrderKind.Gather;
        return person.Cargo switch
        {
            { Use: CargoUse.ForSale } load when !isGathering || load.Amount >= colony.Rules.CarryCapacity =>
                isServed ? "Pondo à venda na banca" : "Levando à banca para vender",
            { Use: CargoUse.ForHouse } => isServed ? "Guardando a madeira em casa" : "Levando para casa o que comprou",
            { Use: CargoUse.Bought } => isServed ? "Guardando no estoque o que comprou para o grupo" : "Levando ao estoque o que comprou para o grupo",
            _ => person.Order is { Kind: OrderKind.Gather, ForSale: true } ? $"{Gathering(colony, person)}\nMotivo: vender na banca" : null,
        };
    }

    private static string DescribeFirstSale(Colony colony, int? sellerId, int? buyerId, ResourceKind? good) =>
        $"{NameOf(colony, sellerId)} fez a primeira venda da ilha: {(good == ResourceKind.Wood ? "madeira" : "comida")} para {NameOf(colony, buyerId)}.";
}
