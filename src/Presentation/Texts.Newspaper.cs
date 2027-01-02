using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

/// <summary>O que leva a notícia a um lugar da tela quando o jogador clica nela.</summary>
/// <param name="PersonId">De quem ela fala.</param>
/// <param name="BusinessId">O negócio de que ela fala, que vem antes da pessoa.</param>
/// <param name="Place">Onde aconteceu, para quando não há uma pessoa que ainda viva aqui.</param>
/// <param name="AboutCoins">Se ela fala das moedas das casas.</param>
/// <param name="AboutBank">Se ela fala do banco, enquanto ele existe.</param>
public sealed record NewsItem(
    string Subject, string Sentence, int? PersonId = null, int? BusinessId = null, GridPosition? Place = null, bool AboutCoins = false, bool AboutBank = false);

/// <summary>Textos do jornal. Quem escreve é um morador: nada é dito sem um fato por trás, e ninguém é chamado de "você".</summary>
public static partial class Texts
{
    public const string NewspaperName = "O Horizonte";

    public const string BlankNews = "Aqui havia uma notícia. Ela não saiu, a pedido de quem lidera.";

    public static string NewspaperIntro(Colony colony)
    {
        var edition = colony.Editions[^1];
        return $"{NameOf(colony, edition.EditorId)} pregou no mural a primeira folha de um jornal: {NewspaperName}.\n\n" +
            NewspaperLesson;
    }

    private const string NewspaperLesson =
        "Ele só conta o que aconteceu de verdade nesta ilha. Uma folha nova sai a cada estação, e as antigas ficam guardadas. " +
        "Clique em uma notícia para ver de quem ou do que ela fala.\n\n" +
        "Os moradores leem no tempo livre. O que é bom aumenta a confiança em você; uma promessa quebrada, contada a todos, diminui.";

    public static string EditionLine(Edition edition, Colony colony) =>
        $"Folha nº {edition.Number}   Dia {edition.Day}, {Name(colony.Rules.SeasonOf(edition.Day)).ToLowerInvariant()}   Somos {edition.People}";

    /// <summary>De quando são as notícias, quem escreveu e quem já leu.</summary>
    public static string EditionNote(Edition edition, Colony colony)
    {
        var note = $"Escrita por {NameOf(colony, edition.EditorId)}, com o que houve desde o dia {edition.FromDay}.";
        if (edition != colony.Editions[^1])
        {
            return note;
        }

        var (read, total) = colony.ReadersOf(edition);
        return note + (total == 0 ? "" : read == total ? " Todos já leram." : read == 0 ? " Ninguém leu ainda." : $" Já leram: {read} de {total}.")
            + (edition.IsLeaked ? " O que faltou nela correu de boca em boca." : "");
    }

    /// <summary>As notícias da folha, com a manchete na frente.</summary>
    public static IEnumerable<NewsItem> NewsOf(Edition edition, Colony colony)
    {
        // O que faltou na folha anterior e se espalhou.
        var withheld = colony.Editions.FirstOrDefault(e => e.Number == edition.Number - 1)?.Held ?? [];
        foreach (var fact in edition.News.Select(colony.FindFact).OfType<ChronicleEntry>())
        {
            var item = Report(fact, colony);
            yield return withheld.Contains(fact.Id) ? item with { Subject = "O que faltou na última folha" } : item;
        }

        if (edition.LeaderShare is { } share)
        {
            yield return new NewsItem(
                "Moedas", $"De cada cem moedas das casas, {share} estão na casa de quem lidera.", AboutCoins: true);
        }
    }

    private static NewsItem Report(ChronicleEntry fact, Colony colony)
    {
        var (who, other) = (NameOf(colony, fact.PersonId), NameOf(colony, fact.OtherId));
        var (subject, sentence) = fact.Kind switch
        {
            ChronicleKind.Joined => ("Gente nova", $"{who} passou a morar aqui."),
            ChronicleKind.Left => ("Partida", Describe(fact, colony)),
            ChronicleKind.Died => ("Luto", Describe(fact, colony)),
            ChronicleKind.WorkerHurt => ("Acidente", Describe(fact, colony)),
            ChronicleKind.Born => ("Nascimento", Describe(fact, colony)),
            ChronicleKind.Adopted => ("Família", Describe(fact, colony)),
            ChronicleKind.Wedding => ("Casamento", Describe(fact, colony)),
            ChronicleKind.StreetNamed => ("Memória", Describe(fact, colony)),
            ChronicleKind.Couple => ("Casal", Describe(fact, colony)),
            ChronicleKind.Friends => ("Amizade", Describe(fact, colony)),
            ChronicleKind.Rivals => ("Briga", Describe(fact, colony)),
            ChronicleKind.FirstBuilding => ("Obra", Describe(fact, colony)),
            ChronicleKind.HomeRaised or ChronicleKind.HomeShared => ("Moradia", Describe(fact, colony)),
            ChronicleKind.Choice => ("Decisão", Decision(fact.Choice)),
            ChronicleKind.PromiseKept => ("Palavra cumprida", $"{NamedLeaderAt(colony, fact.Minute)} cumpriu o que prometeu a {who}: {Vow(fact.Promise!.Value)}."),
            ChronicleKind.PromiseBroken => ("Palavra quebrada", $"{NamedLeaderAt(colony, fact.Minute)} não cumpriu o que prometeu a {who}: {Vow(fact.Promise!.Value)}."),
            ChronicleKind.WinterEndured => ("Estação", Describe(fact, colony)),
            ChronicleKind.FirstTamed => ("Bichos", Describe(fact, colony)),
            ChronicleKind.Theft => ("Estoque", Describe(fact, colony)),
            ChronicleKind.Feast => ("Festa", Describe(fact, colony)),
            ChronicleKind.HeirNamed => ("Sucessão", $"Quando chegar a hora, {who} continua a gestão."),
            ChronicleKind.LeaderChanged => ("Nova liderança", Describe(fact, colony)),
            ChronicleKind.TradeStarted or ChronicleKind.TradeLearned or ChronicleKind.TradeMastered => ("Ofício", Describe(fact, colony)),
            ChronicleKind.FirstSale => ("Banca", $"{who} fez a primeira venda da ilha, para {other}."),
            ChronicleKind.BusinessOpened => ("Negócios", $"{who} abriu um negócio: {PressName(colony, fact.BusinessId)}."),
            ChronicleKind.BusinessInherited => ("Negócios", $"{who} assumiu o negócio que era de {other}: {PressName(colony, fact.BusinessId)}."),
            ChronicleKind.BusinessClosed => ("Negócios", $"Fechou: {PressName(colony, fact.BusinessId)}."),
            ChronicleKind.BankOpened or ChronicleKind.BankInherited or ChronicleKind.BankClosed or ChronicleKind.LoanLost => ("Banco", Describe(fact, colony)),
            ChronicleKind.ForestNamed or ChronicleKind.FirstSeedling => ("Mata", Describe(fact, colony)),
            ChronicleKind.FirstSowing or ChronicleKind.FirstHarvest or ChronicleKind.CropLost => ("Lavoura", Describe(fact, colony)),
            ChronicleKind.PlaceKnown or ChronicleKind.PlaceForgotten => ("Lugares", Describe(fact, colony)),
            ChronicleKind.Milestone => ("Casa cheia", "O assentamento chegou a doze moradores."),
            _ => ("Aconteceu", Describe(fact, colony)),
        };
        var isHere = fact.PersonId is { } id && colony.People.Any(p => p.Id == id && p.IsAlive);
        var built = colony.Buildings.FirstOrDefault(b => b.Id == fact.BuildingId || b.Kind == fact.Building || (fact.Kind == ChronicleKind.Feast && b.Kind == BuildingKind.Benches));
        return new NewsItem(subject, sentence, isHere ? fact.PersonId : null, fact.BusinessId, built?.Position ?? fact.Place, AboutBank: subject == "Banco" && colony.Bank is not null);
    }

    /// <summary>A decisão de quem lidera, contada por quem viu, sem conselhos para o jogador.</summary>
    private static string Decision(DilemmaChoice? choice) => choice switch
    {
        DilemmaChoice.Ration => "A comida foi repartida até o fim do inverno.",
        DilemmaChoice.EatWell => "No inverno, ninguém teve a comida cortada.",
        DilemmaChoice.ShareProvisions => "Os mantimentos do barco viraram uma refeição para todos.",
        DilemmaChoice.SaveProvisions => "Os mantimentos do barco foram poupados.",
        DilemmaChoice.Welcome => "Os náufragos que chegaram à praia foram acolhidos.",
        DilemmaChoice.GiveFood => "Os náufragos receberam comida e seguiram viagem.",
        DilemmaChoice.Refuse => "Os náufragos que chegaram à praia foram mandados embora.",
        DilemmaChoice.Punish => "Um roubo de comida foi punido na frente de todos.",
        DilemmaChoice.Forgive => "Um roubo de comida foi perdoado.",
        DilemmaChoice.OpenStore => "O estoque ficou aberto por um dia, e todos comeram à vontade.",
        DilemmaChoice.SpareForest => "A mata vai descansar: menos madeira por uns dias.",
        DilemmaChoice.CutForest => "A derrubada continua, mesmo com a mata rala.",
        DilemmaChoice.PushHarder => "O ritmo do trabalho apertou antes do inverno.",
        DilemmaChoice.KeepRest => "As folgas foram mantidas antes do inverno.",
        _ => "Quem lidera tomou uma decisão.",
    };

    private static string NamedLeaderAt(Colony colony, long minute)
    {
        var changes = colony.Chronicle.Where(e => e.Kind == ChronicleKind.LeaderChanged).ToList();
        return changes.LastOrDefault(e => e.Minute <= minute) is { } last ? NameOf(colony, last.PersonId)
            : changes.Count > 0 ? NameOf(colony, changes[0].OtherId) : colony.Founder.Name;
    }

    /// <summary>"quitanda de Ana", também quando o negócio é da casa de quem lidera.</summary>
    private static string PressName(Colony colony, int? id) => id is { } known && colony.FindBusiness(known) is { } business
        ? $"{(business.Good == ResourceKind.Food ? "quitanda" : "madeireira")} de {NameOf(colony, business.FounderId)}" : "um negócio";

    public static string PressName(Colony colony, BusinessNews news) => PressName(colony, (int?)news.BusinessId) is var name ? char.ToUpperInvariant(name[0]) + name[1..] : "";

    public static string PriceLine(PriceNews news) =>
        (news.Now == news.Before ? $"{Coins(news.Now)}, sem mudar" : $"{Coins(news.Now)}, {(news.Now > news.Before ? "subiu" : "caiu")} de {news.Before}")
        + (news.Sold == 0 ? ". Nada vendido." : news.Sold == 1 ? ". 1 vendida." : $". {news.Sold} vendidas.");

    public static string StockLine(StockNews news) => $"entraram {news.In}, saíram {news.Out}";

    public static string BusinessLine(BusinessNews news) =>
        $"{(news.Loads == 1 ? "1 carga" : $"{news.Loads} cargas")}, vendeu {news.Income} e pagou {news.Wages}";

    /// <summary>O que o clique no mural mostra.</summary>
    private static string BoardText(Colony colony) => colony.Editions.LastOrDefault() is { } edition
        ? $"Mural: folha nº {edition.Number}, do dia {edition.Day}. Clique para ler"
        : "Mural vazio: a primeira folha sai em uma das próximas manhãs, se houver o que contar";

    /// <summary>A ficha do mural: a folha que está nele, quem escreve e quem já leu.</summary>
    private static string AddBoard(Colony colony, List<SheetLine> lines, List<SheetAction> actions)
    {
        if (colony.Editions.LastOrDefault() is not { } edition)
        {
            actions.Add(new SheetAction(SheetCommand.ReadNews, "Ler a folha", Describe(CommandResult.NothingToRead)));
            return "Vazio. A primeira folha sai em uma das próximas manhãs, se houver o que contar.";
        }

        var (read, total) = colony.ReadersOf(edition);
        lines.Add(new SheetLine("Folha no mural", $"nº {edition.Number}, do dia {edition.Day}"));
        lines.Add(new SheetLine("Quem escreve", colony.Editor is { } editor ? Called(editor) : "ninguém por enquanto"));
        if (total > 0)
        {
            lines.Add(new SheetLine("Já leram", $"{read} de {total}", (float)read / total));
        }

        actions.Add(new SheetAction(SheetCommand.ReadNews, "Ler a folha"));
        return "O jornal da vila. Sai uma folha a cada estação.";
    }

    private static string EditorNote(Colony colony, Person person) =>
        colony.Editor == person && colony.Editions.Count > 0 ? " Escreve o jornal do mural." : "";

    private static string DescribeBadNews(Colony colony)
    {
        var writer = colony.People.FirstOrDefault(colony.IsWriting);
        var rule = colony.Rules.Newspaper;
        var news = colony.BadNews.Select(f => $"\"{Report(f, colony).Sentence}\"").ToList();
        if (colony.IsLeaderHoarding)
        {
            news.Add($"\"De cada cem moedas das casas, {colony.LeaderSharePercent} estão na casa de quem lidera.\"");
        }

        return $"{writer?.Name ?? "Alguém"} está diante do mural, e a próxima folha fala de você:\n{string.Join("\n", news)}\n\n" +
            "Deixar sair: quem ler confia um pouco menos em você, e quem escreve respeita a sua coragem.\n" +
            "Pedir para tirar: a folha sai com um espaço em branco, e quem escreve não esquece. " +
            $"Em {rule.LeakDays} dias a notícia pode correr assim mesmo, e aí todos confiam bem menos em você.\n\nO que você decide?";
    }
}
