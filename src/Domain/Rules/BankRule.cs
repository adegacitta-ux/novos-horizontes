namespace NovosHorizontes.Domain.Rules;

/// <summary>O primeiro banco: um cofre de uma casa, que guarda moedas dos outros e empresta a quem tem ou quer abrir um negócio.</summary>
public sealed record BankRule
{
    public required int StartDay { get; init; }

    /// <summary>Negócios que já abriram: sem eles, não há a quem emprestar.</summary>
    public required int MinBusinesses { get; init; }

    /// <summary>Moedas da casa que abre: o material pago à caixa comum e o mínimo e o máximo que ela põe no cofre.</summary>
    public required int MaterialCoins { get; init; }

    public required int CapitalCoins { get; init; }

    public required int MaxCapitalCoins { get; init; }

    /// <summary>Dias, no mínimo, entre o fim de um banco e outro.</summary>
    public required int DaysBetween { get; init; }

    /// <summary>Minutos de conversa e conta no balcão.</summary>
    public required int ServeMinutes { get; init; }

    /// <summary>Uma casa guarda o que passa disto por adulto, e tira quando tem menos do que <see cref="WithdrawBelow"/>.</summary>
    public required int DepositAbove { get; init; }

    public required int WithdrawBelow { get; init; }

    /// <summary>Parte do que está guardado que nunca é emprestada.</summary>
    public required int ReservePercent { get; init; }

    public required int MaxLoan { get; init; }

    public required int InterestPercent { get; init; }

    /// <summary>Prestações, uma por dia, a partir do dia seguinte.</summary>
    public required int Installments { get; init; }

    /// <summary>O próprio dinheiro que quem pede precisa ter, em parte do que pede.</summary>
    public required int OwnPercent { get; init; }

    /// <summary>Dias seguidos sem pagar nada até o banco desistir de receber.</summary>
    public required int LateDays { get; init; }

    /// <summary>Dias até pedir de novo depois de um não.</summary>
    public required int AskAgainDays { get; init; }

    /// <summary>Parte dos juros que vai para quem guardou, a cada estação.</summary>
    public required int SaversPercent { get; init; }

    /// <summary>Moedas que quem lidera guarda ou tira de cada vez.</summary>
    public required int Step { get; init; }

    public int OpenCoins => MaterialCoins + CapitalCoins;

    internal void Validate()
    {
        if (StartDay < 1 || MinBusinesses < 1 || MaterialCoins < 0 || CapitalCoins < 1 || MaxCapitalCoins < CapitalCoins || DaysBetween < 1 || ServeMinutes < 1 || WithdrawBelow < 0
            || DepositAbove <= WithdrawBelow || ReservePercent is < 0 or > 100 || MaxLoan < 1 || InterestPercent is < 0 or > 100 || Installments < 1
            || OwnPercent is < 0 or > 100 || LateDays < 1 || AskAgainDays < 1 || SaversPercent is < 0 or > 100 || Step < 1)
        {
            throw new InvalidDataException("Regras do banco inválidas.");
        }
    }
}
