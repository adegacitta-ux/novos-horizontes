namespace NovosHorizontes.Domain.Rules;

/// <summary>
/// Temperatura e neve no chão. As temperaturas são em décimos de °C, e a neve vai de 0, chão limpo, a <see cref="FullSnow"/>.
/// O frio que as pessoas sentem continua nas regras de cada estação.
/// </summary>
public sealed record ClimateRule
{
    public const int FullSnow = 1000;

    /// <summary>Hora mais fria e hora mais quente do dia.</summary>
    public required int ColdestHour { get; init; }

    public required int WarmestHour { get; init; }

    /// <summary>Quanto o dia sobe e a noite desce em relação à média.</summary>
    public required int DailySwing { get; init; }

    /// <summary>Quanto um dia pode ser mais quente ou mais frio do que o esperado.</summary>
    public required int DayVariation { get; init; }

    /// <summary>Quanto esfria depois de <see cref="RainCoolingMinutes"/> de chuva ou neve.</summary>
    public required int RainCooling { get; init; }

    public required int RainCoolingMinutes { get; init; }

    /// <summary>Até esta temperatura, o que cai do céu é neve.</summary>
    public required int SnowBelow { get; init; }

    /// <summary>Neve que se junta em uma hora nevando.</summary>
    public required int SnowPerHour { get; init; }

    /// <summary>Acima desta temperatura a neve derrete, por hora e por grau.</summary>
    public required int MeltAbove { get; init; }

    public required int MeltPerHourPerDegree { get; init; }

    /// <summary>Mudança em uma hora a partir da qual a temperatura está subindo ou caindo.</summary>
    public required int TrendPerHour { get; init; }
}
