namespace NovosHorizontes.Domain.Rules;

/// <summary>Os primeiros negócios: quem vive bem de um ofício abre uma oficina, contrata e paga por carga entregue.</summary>
public sealed record BusinessRule
{
    /// <summary>Dia a partir do qual uma casa pode abrir um negócio.</summary>
    public required int StartDay { get; init; }

    /// <summary>Hora em que se decide abrir e contratar.</summary>
    public required int Hour { get; init; }

    /// <summary>Dias, no mínimo, entre a abertura de dois negócios pelos moradores.</summary>
    public required int DaysBetween { get; init; }

    /// <summary>Os moradores abrem um negócio para cada tantas pessoas.</summary>
    public required int PeoplePerBusiness { get; init; }

    /// <summary>Moedas que a casa precisa juntar para abrir.</summary>
    public required int OpenCoins { get; init; }

    /// <summary>Parte delas que paga ao grupo o material da oficina; o resto fica no caixa do negócio.</summary>
    public required int MaterialCoins { get; init; }

    /// <summary>Unidades a mais que rende uma carga inteira preparada na oficina.</summary>
    public required int ExtraPerLoad { get; init; }

    /// <summary>Minutos na oficina para preparar uma carga.</summary>
    public required int PrepareMinutes { get; init; }

    public required int PrepareEffort { get; init; }

    /// <summary>Cargas que cada pessoa do negócio faz por dia; o resto do dia é do grupo.</summary>
    public required int LoadsPerDay { get; init; }

    /// <summary>Quantos trabalham no negócio, contando os donos.</summary>
    public required int MaxWorkers { get; init; }

    /// <summary>Moedas por carga entregue, no dia da abertura.</summary>
    public required int StartWage { get; init; }

    public required int MinWage { get; init; }

    public required int MaxWage { get; init; }

    /// <summary>Parte do valor de uma carga, no preço do dia, que quem é dono aceita pagar a quem a fez.</summary>
    public required int WagePercent { get; init; }

    /// <summary>Quem é dono revê o pagamento a cada tantos dias.</summary>
    public required int WageDays { get; init; }

    /// <summary>Moedas que ficam no caixa; o que passa disso vai para a casa de quem é dono.</summary>
    public required int KeepCoins { get; init; }

    /// <summary>Dias seguidos com salário faltando até a pessoa deixar o emprego.</summary>
    public required int UnpaidDays { get; init; }

    /// <summary>Dias seguidos sem produzir até a dispensa.</summary>
    public required int IdleDays { get; init; }

    /// <summary>Dias seguidos sem produzir nem vender até o negócio fechar.</summary>
    public required int CloseDays { get; init; }

    /// <summary>Com mais do que esta parte das moedas das casas, a casa de quem lidera pesa no humor dos outros.</summary>
    public required int HoardPercent { get; init; }

    /// <summary>Moedas para cada adulto das outras casas quando o jogador divide.</summary>
    public required int SharePerAdult { get; init; }

    /// <summary>Dias de contas guardados.</summary>
    public required int KeepDays { get; init; }

    internal void Validate()
    {
        if (StartDay < 1 || DaysBetween < 1 || PeoplePerBusiness < 1 || MaterialCoins < 0 || OpenCoins <= MaterialCoins || ExtraPerLoad < 0
            || PrepareMinutes < 1 || LoadsPerDay < 1 || MaxWorkers is < 1 or > 3 || MinWage < 1 || StartWage < MinWage || StartWage > MaxWage
            || WageDays < 1 || WagePercent is < 1 or > 100 || UnpaidDays < 1 || IdleDays < 1 || CloseDays <= IdleDays || KeepDays < WageDays
            || HoardPercent is < 1 or > 100 || SharePerAdult < 1)
        {
            throw new InvalidDataException("Regras dos negócios inválidas.");
        }
    }
}
