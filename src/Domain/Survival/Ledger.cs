namespace NovosHorizontes.Domain.Survival;

/// <summary>Por onde um recurso entrou no estoque ou saiu dele. As entradas vêm antes de <see cref="Consumed"/>.</summary>
public enum StockFlow
{
    /// <summary>Colhido, cortado, quebrado ou tirado da água.</summary>
    Gathered,
    Fished,

    /// <summary>Carne e pele, da caça ou dos bichos abatidos.</summary>
    Butchered,
    Eggs,
    Harvested,
    Rain,

    /// <summary>Material devolvido por uma construção demolida.</summary>
    Salvaged,

    /// <summary>Comprado na banca com a caixa comum.</summary>
    Bought,

    /// <summary>Trazido no barco.</summary>
    Landed,

    /// <summary>Comida ou bebida do dia a dia.</summary>
    Consumed,
    Campfire,

    /// <summary>Lenha do fogo de cada casa.</summary>
    Hearths,
    Torches,
    Construction,
    Repairs,
    Tools,

    /// <summary>Melhorias nas barracas.</summary>
    Homes,
    Paving,
    AnimalFeed,

    /// <summary>Água da rega.</summary>
    Fields,
    Feast,

    /// <summary>Comida dada a quem pediu ou dividida com todos.</summary>
    Shared,

    /// <summary>Levado escondido por alguém daqui.</summary>
    Theft,
    Wolves,

    /// <summary>Estragado: goteira no armazém ou carne sem lugar para guardar.</summary>
    Spoiled,
}

/// <summary>Quanto de um recurso passou por um caminho em um dia.</summary>
public sealed record LedgerEntry(int Day, ResourceKind Resource, StockFlow Flow, int Amount);

/// <summary>O que entrou e o que saiu, somando todos os caminhos.</summary>
public readonly record struct StockBalance(int In, int Out)
{
    public int Net => In - Out;
}
