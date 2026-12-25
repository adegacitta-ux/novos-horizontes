namespace NovosHorizontes.Domain.Survival;

/// <summary>Mercadoria de uma casa na banca. Sem dono, o dinheiro da venda vai para a caixa comum; sendo de um negócio, vai para o caixa dele.</summary>
public sealed record MarketLot(int? SellerId, ResourceKind Good, int Amount, FoodSource? Source = null, int? BusinessId = null);

/// <summary>O movimento de uma mercadoria em um dia; <paramref name="Missed"/> são as casas que queriam comprar e não acharam.</summary>
public sealed record MarketDay(int Day, ResourceKind Good, int Price, int Brought = 0, int Sold = 0, int Left = 0, int Missed = 0);

/// <summary>Quem mora e gasta junto: uma pessoa ou um casal, com os filhos menores.</summary>
public sealed record House(IReadOnlyList<Person> Members, int Coins)
{
    public Person Head => Members[0];
}
