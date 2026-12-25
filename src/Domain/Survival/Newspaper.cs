namespace NovosHorizontes.Domain.Survival;

/// <summary>O preço de uma mercadoria no começo e no fim do período, e quanto se vendeu.</summary>
public sealed record PriceNews(ResourceKind Good, int Before, int Now, int Sold);

/// <summary>O que entrou no estoque do grupo e saiu dele no período.</summary>
public sealed record StockNews(ResourceKind Resource, int In, int Out);

/// <summary>O movimento de um negócio no período.</summary>
public sealed record BusinessNews(int BusinessId, int Loads, int Income, int Wages);

/// <summary>
/// Uma edição do jornal. As notícias são identificadores de fatos da crônica, com a manchete na frente; os números são
/// os do dia em que ela saiu. As frases são escritas na hora de mostrar, e nada entra sem ter acontecido.
/// </summary>
/// <param name="LastFact">O último fato que existia quando ela saiu; a próxima edição começa depois dele.</param>
/// <param name="LeaderShare">A parte das moedas na casa de quem lidera, em porcentagem, quando virou notícia.</param>
public sealed record Edition(
    int Number, int Day, int FromDay, int EditorId, IReadOnlyList<int> News, int LastFact, int People,
    IReadOnlyList<PriceNews> Prices, IReadOnlyList<StockNews> Stock, IReadOnlyList<BusinessNews> Businesses, int? LeaderShare = null)
{
    /// <summary>Se quem lidera mandou tirar uma notícia, e a folha saiu com um espaço em branco.</summary>
    public bool IsCensored { get; init; }

    /// <summary>Os fatos tirados.</summary>
    public IReadOnlyList<int> Held { get; init; } = [];

    /// <summary>Se o que foi tirado se espalhou mesmo assim.</summary>
    public bool IsLeaked { get; init; }
}
