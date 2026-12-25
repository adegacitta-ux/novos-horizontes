using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>As moedas e a banca, onde as casas trocam o que sobra pelo que falta.</summary>
public sealed record MarketRule
{
    /// <summary>Moedas para cada morador, criança ou adulto, no dia em que a banca abre.</summary>
    public required int CoinsPerPerson { get; init; }

    /// <summary>Moedas que ficam na caixa comum, por morador daquele dia.</summary>
    public required int ChestPerPerson { get; init; }

    /// <summary>Moedas que traz quem chega de fora para ficar.</summary>
    public required int NewcomerCoins { get; init; }

    /// <summary>O que se vende na banca e o preço do primeiro dia.</summary>
    public required IReadOnlyDictionary<ResourceKind, int> Prices { get; init; }

    public required int MinPrice { get; init; }

    public required int MaxPrice { get; init; }

    /// <summary>Quanto cabe na banca de cada mercadoria.</summary>
    public required int Capacity { get; init; }

    /// <summary>Minutos diante do balcão para pôr à venda ou comprar.</summary>
    public required int ServeMinutes { get; init; }

    public required int OpensHour { get; init; }

    public required int ClosesHour { get; init; }

    /// <summary>Fome a partir da qual uma refeição da banca cai bem; acima do ponto em que se come do estoque.</summary>
    public required int MealBelow { get; init; }

    /// <summary>Com menos moedas do que isto por adulto, a casa procura algo para vender.</summary>
    public required int ComfortableCoins { get; init; }

    /// <summary>Dias de movimento guardados, contando o de hoje.</summary>
    public required int KeepDays { get; init; }

    internal void Validate()
    {
        if (CoinsPerPerson < 1 || ChestPerPerson < 0 || NewcomerCoins < 0 || MinPrice < 1 || MaxPrice < MinPrice || Capacity < 1 || ServeMinutes < 1 || KeepDays < 2
            || OpensHour >= ClosesHour || Prices.Count == 0
            || Prices.Any(p => p.Key is not (ResourceKind.Food or ResourceKind.Wood) || p.Value < MinPrice || p.Value > MaxPrice))
        {
            throw new InvalidDataException("Regras da banca inválidas.");
        }
    }
}
