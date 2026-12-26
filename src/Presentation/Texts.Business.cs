using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation;

/// <summary>Textos dos negócios.</summary>
public static partial class Texts
{
    public static string BusinessIntro(Colony colony) =>
        "Algumas casas já juntaram moedas e sabem bem o seu ofício. A partir de agora, elas podem abrir um negócio por conta própria.\n\n" +
        BusinessLesson(colony);

    private static string BusinessLesson(Colony colony)
    {
        var rule = colony.Rules.Businesses;
        return $"Um negócio tem uma oficina. Lá, uma carga de {colony.Rules.CarryCapacity} rende {colony.BusinessLoad}, e o que ele faz sai primeiro da banca. " +
            "Quem é dono contrata, paga por carga e guarda o que sobra. Se a venda não paga o serviço, dispensa gente e pode fechar.\n\n" +
            $"A sua casa também pode: construa uma oficina com {Coins(rule.OpenCoins)}. Mas atenção: se quase todo o dinheiro parar na casa de quem lidera, os outros se ressentem.";
    }

    /// <summary>"Quitanda de Ana", "Sua madeireira". O nome é de quem abriu, mesmo quando outra pessoa assume.</summary>
    public static string Name(Business business, Colony colony)
    {
        var trade = business.Good == ResourceKind.Food ? "quitanda" : "madeireira";
        return IsOurs(business, colony) ? $"Sua {trade}" : $"{char.ToUpperInvariant(trade[0])}{trade[1..]} de {NameOf(colony, business.FounderId)}";
    }

    private static bool IsOurs(Business business, Colony colony) =>
        business.OwnerId == colony.Founder.Id || colony.PartnerOf(colony.Founder)?.Id == business.OwnerId;

    /// <summary>"na quitanda de Ana", "na sua madeireira".</summary>
    private static string AtBusiness(Colony colony, int? id) =>
        id is { } known && colony.FindBusiness(known) is { } business ? $"na {LowerFirst(Name(business, colony))}" : "no negócio";

    /// <summary>De quem é e quem trabalha nele.</summary>
    public static string Crew(Business business, Colony colony)
    {
        var owner = IsOurs(business, colony) ? "É da sua casa" : business.OwnerId == business.FounderId ? $"{NameOf(colony, business.OwnerId)} é quem manda"
            : $"Quem manda agora é {NameOf(colony, business.OwnerId)}";
        var names = business.Employees.Select(e => NameOf(colony, e.PersonId)).ToList();
        return names.Count == 0 ? $"{owner}. Sem ninguém contratado." : $"{owner}. {JoinNames(names)} {(names.Count == 1 ? "trabalha" : "trabalham")} por carga.";
    }

    public static string Accounts(Business business)
    {
        var (days, income, wages, loads) = (business.Days.Count, business.Days.Sum(d => d.Income), business.Days.Sum(d => d.Wages), business.Days.Sum(d => d.Loads));
        return days == 0 ? $"Caixa: {Coins(business.Coins)}."
            : $"Caixa: {Coins(business.Coins)}. Desde o dia {business.Days[0].Day}: {(loads == 1 ? "1 carga" : $"{loads} cargas")}, {income} de vendas e {wages} de pagamento.";
    }

    /// <summary>Por que ele está assim e o que quem é dono decidiu.</summary>
    public static string Reason(Business business, Colony colony)
    {
        var worth = colony.PriceOf(business.Good) * colony.BusinessLoad;
        var isOurs = IsOurs(business, colony);
        return colony.StateOf(business) switch
        {
            BusinessState.UnderConstruction => "A oficina está em obra.",
            BusinessState.GroupComesFirst => "Parado agora: falta algo no estoque do grupo, e isso vem antes.",
            BusinessState.StallFull => "Parado agora: a banca está cheia. Volta quando venderem.",
            BusinessState.PayTooHigh => $"Quem foi contratado está parado: uma carga vale {Coins(worth)}, menos do que o pagamento.",
            _ when business.Employees.Count == 0 && !colony.IsSellingWell(business.Good) => "Só contrata quando a banca vende bem de um dia para o outro.",
            _ when business.Employees.Count == 0 => $"Procura quem aceite {Coins(business.Wage)} por carga. Pagar mais atrai mais gente.",
            _ when !isOurs && colony.FindPerson(business.OwnerId) is { } owner && colony.LivesOffBusiness(owner) =>
                $"Uma carga vale {Coins(worth)}. A casa já tem o bastante e deixa quase tudo com quem faz o serviço.",
            _ => $"Uma carga vale {Coins(worth)}, e quem a faz recebe {business.Wage}.",
        };
    }

    public static string ClosedNote(Business business, Colony colony) =>
        $"{Name(business, colony)}, dias {business.OpenedDay} a {business.ClosedDay}: {EndOf(business.End)}.";

    private static string EndOf(BusinessEnd? end) => end switch
    {
        BusinessEnd.NoWork => "dias sem produzir nem vender",
        BusinessEnd.NoHeir => "quem era dono morreu, e ninguém da família pôde assumir",
        BusinessEnd.OwnerLeft => "quem era dono foi embora",
        _ => "a oficina foi desmontada",
    };

    public static string ShareNote(Colony colony)
    {
        var note = $"A sua casa tem {colony.LeaderSharePercent}% das moedas das casas.";
        return colony.IsLeaderHoarding ? $"{note} Os outros se ressentem disso." : note;
    }

    public static string ShareTooltip(Colony colony) =>
        $"{Coins(colony.Rules.Businesses.SharePerAdult)} para cada adulto das outras casas: {colony.CostToShare} ao todo.";

    /// <summary>Onde a pessoa trabalha, para a ficha dela; vazio se só trabalha para o grupo.</summary>
    private static string JobNote(Colony colony, Person person)
    {
        if (colony.JobOf(person) is not { } business)
        {
            return "";
        }

        return business.Employees.Any(e => e.PersonId == person.Id)
            ? $" Trabalha {AtBusiness(colony, business.Id)} e recebe {business.Wage} por carga."
            : business.OwnerId == person.Id ? $" Dirige a {LowerFirst(Name(business, colony))}."
            : $" Ajuda {AtBusiness(colony, business.Id)}.";
    }

    /// <summary>O que a pessoa faz pelo negócio; nulo se a carga não é dele.</summary>
    private static string? Working(Colony colony, Person person)
    {
        var id = person.Cargo is { BusinessId: { } cargo } ? cargo : person.Cargo is null ? person.Order?.BusinessId : null;
        if (id is null)
        {
            return null;
        }

        var reason = $"\nMotivo: trabalho {AtBusiness(colony, id)}";
        return colony.IsPreparing(person)
                ? (person.Cargo?.Resource == ResourceKind.Wood ? "Rachando e separando a lenha" : "Limpando e separando a comida") + reason
            : person.Cargo is { IsPrepared: true } ? (person.StoringMinutes > 0 ? "Pondo à venda na banca" : "Levando à banca o que ficou pronto") + reason
            : person.Order?.Kind == OrderKind.Gather && (person.Cargo?.Amount ?? 0) < colony.Rules.CarryCapacity ? Gathering(colony, person) + reason
            : "Levando a carga à oficina" + reason;
    }

    private static string BusinessIn(Colony colony, int? id) =>
        id is { } known && colony.FindBusiness(known) is { } business ? LowerFirst(Name(business, colony)) : "um negócio";

    private static string WorkshopText(Colony colony, Building workshop)
    {
        if (colony.BusinessIn(workshop) is not { } business)
        {
            return "Oficina vazia" + (colony.FounderBusiness is null ? $": clique para ver e abrir o seu negócio com {Coins(colony.Rules.Businesses.OpenCoins)}" : ": outra casa pode ocupá-la");
        }

        var canWork = IsOurs(business, colony) && colony.Founder.Cargo is { Hides: 0 } cargo && cargo.Resource == business.Good;
        return $"{Name(business, colony)}. {Reason(business, colony)}" + (canWork ? " Clique para ver e preparar o que você leva" : "");
    }

    private static string DescribeBusiness(Colony colony, GameEvent happened)
    {
        var who = NameOf(colony, happened.PersonId);
        var name = happened.BusinessId is { } id && colony.FindBusiness(id) is { } business ? Name(business, colony) : "O negócio";
        return happened.Kind switch
        {
            EventKind.BusinessPlanned => $"{who} juntou moedas e marcou o lugar de uma oficina. Vem aí: {LowerFirst(name)}.",
            EventKind.BusinessOpened => $"Abriu a {LowerFirst(name)}.",
            EventKind.WorkerHired => $"{who} foi trabalhar {AtBusiness(colony, happened.BusinessId)}, a {Coins(happened.Amount)} por carga.",
            EventKind.WorkerLeft => $"{who} não trabalha mais {AtBusiness(colony, happened.BusinessId)}: " + (JobEnd)happened.Amount switch
            {
                JobEnd.Unpaid => "o pagamento não veio.",
                JobEnd.Rivalry => $"não se dá mais com {NameOf(colony, happened.OtherId)}.",
                _ => "faltou serviço.",
            },
            EventKind.BusinessInherited => $"{who} assumiu o negócio que era de {NameOf(colony, happened.OtherId)}.",
            _ => $"Fechou a {LowerFirst(name)}: {EndOf((BusinessEnd)happened.Amount)}.",
        };
    }
}
