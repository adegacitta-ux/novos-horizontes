using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>O serviço ruim: limpar, carregar pedra e vigiar à noite. Quem faz sempre se cansa disso e reclama.</summary>
public sealed record ChoreRule
{
    /// <summary>Alguns dias depois do risco, para uma novidade não atropelar a outra.</summary>
    public required int StartDay { get; init; }

    /// <summary>Com menos gente do que isto, cada um limpa o seu canto e ninguém sente a diferença.</summary>
    public required int MinPeople { get; init; }

    /// <summary>Quantas pessoas fazem um monte de sujeira por dia.</summary>
    public required int PeoplePerLitter { get; init; }

    public required int LitterMinutes { get; init; }

    public required int CleaningEffort { get; init; }

    /// <summary>A vila está suja quando há esta quantidade de montes para cada dez moradores.</summary>
    public required int DirtyPerTen { get; init; }

    /// <summary>Quantos montes uma pessoa dá conta de limpar em um dia.</summary>
    public required int LittersPerWorker { get; init; }

    /// <summary>Quanto do que cada um fez ainda pesa no dia seguinte.</summary>
    public required int KeptPercent { get; init; }

    /// <summary>Uma noite de vigia vale por estes minutos de serviço ruim.</summary>
    public required int WatchMinutes { get; init; }

    /// <summary>A partir de quantos minutos alguém pode se queixar.</summary>
    public required int ResentFrom { get; init; }

    /// <summary>E quanto isso precisa ser em relação à média dos outros, em porcentagem.</summary>
    public required int ResentPercent { get; init; }

    /// <summary>No rodízio, quantos minutos a mais do que os outros fazem uma vez.</summary>
    public required int TurnMinutes { get; init; }

    /// <summary>Quantos minutos em um dia merecem a porção a mais, e o que ela gasta.</summary>
    public required int RewardFrom { get; init; }

    public required int RewardFood { get; init; }

    /// <summary>Dias entre uma queixa e outra no histórico.</summary>
    public required int DaysBetweenNews { get; init; }

    /// <summary>E quando a queixa é da mesma pessoa.</summary>
    public required int DaysBeforeRepeat { get; init; }

    /// <summary>A que distância do acampamento, em células, o vigia ouve um lobo.</summary>
    public required int WatchReach { get; init; }

    /// <summary>Fôlego que o vigia perde por minuto.</summary>
    public required int WatchLoss { get; init; }

    /// <summary>Quanto do frio da noite chega a quem vigia junto do fogo.</summary>
    public required int WatchColdPercent { get; init; }

    /// <summary>Até que hora o vigia dorme no dia seguinte.</summary>
    public required int SleepUntilHour { get; init; }

    internal bool IsValid => StartDay > 0 && MinPeople > 1 && PeoplePerLitter > 0 && LitterMinutes > 0 && CleaningEffort > 0 && DirtyPerTen > 0 && LittersPerWorker > 0
        && KeptPercent is >= 0 and < 100 && WatchMinutes > 0 && ResentFrom > 0 && ResentPercent > 100 && TurnMinutes > 0 && RewardFrom > 0 && RewardFood > 0
        && DaysBetweenNews > 0 && DaysBeforeRepeat >= DaysBetweenNews && WatchReach > 0 && WatchLoss >= 0 && WatchColdPercent is >= 0 and <= 100 && SleepUntilHour is > 6 and < 18;
}
