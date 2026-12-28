using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>
/// Como cada um acorda. Os pesos são pontos percentuais: somados, dizem quanto a pessoa rende e quanto o trabalho cansa.
/// </summary>
public sealed record DispositionRule
{
    /// <summary>Minutos de sono a partir dos quais a noite foi boa.</summary>
    public required int SleptWellFrom { get; init; }

    /// <summary>Minutos de sono abaixo dos quais a noite foi curta.</summary>
    public required int SleptLittleBelow { get; init; }

    /// <summary>Cada tanto de sono que falta, em minutos, pesa mais uma vez <see cref="DispositionCause.SleptLittle"/>.</summary>
    public required int LostSleepStep { get; init; }

    public required int HungryBelow { get; init; }

    public required int ThirstyBelow { get; init; }

    public required int ColdBelow { get; init; }

    public required int UnwellBelow { get; init; }

    /// <summary>Esforço de um dia a partir do qual o corpo dói na manhã seguinte.</summary>
    public required int SoreFrom { get; init; }

    /// <summary>Esforço de um dia a partir do qual dói em dobro.</summary>
    public required int VerySoreFrom { get; init; }

    /// <summary>O quanto o dia de cada um varia sem outra causa, para mais ou para menos.</summary>
    public required int OwnVariation { get; init; }

    /// <summary>Variação própria menor do que isto não vira assunto.</summary>
    public required int NoticedFrom { get; init; }

    public required int MinPercent { get; init; }

    public required int MaxPercent { get; init; }

    public required int LowBelow { get; init; }

    public required int HighFrom { get; init; }

    /// <summary>Fôlego a mais que sobra, por ponto abaixo de 100, quando a pessoa para para descansar.</summary>
    public required int RestPerPoint { get; init; }

    /// <summary>Minutos antes do fim do trabalho em que a pessoa larga o serviço, por ponto abaixo de 100.</summary>
    public required int StopMinutesPerPoint { get; init; }

    public required IReadOnlyDictionary<DispositionCause, int> Weights { get; init; }

    internal bool IsValid => SleptLittleBelow > 0 && SleptWellFrom > SleptLittleBelow && LostSleepStep > 0
        && SoreFrom > 0 && VerySoreFrom > SoreFrom
        && OwnVariation >= NoticedFrom && NoticedFrom > 0 && MinPercent > 0 && MinPercent < LowBelow && LowBelow < 100
        && HighFrom > 100 && HighFrom <= MaxPercent && RestPerPoint >= 0 && StopMinutesPerPoint >= 0
        && Enum.GetValues<DispositionCause>().All(c => c is DispositionCause.GoodDay or DispositionCause.BadDay || Weights.ContainsKey(c));
}
