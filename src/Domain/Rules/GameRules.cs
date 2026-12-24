using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>
/// Números de balanceamento, lidos de <c>data/rules</c>. Necessidades e saúde vão de 0 a <see cref="Full"/>;
/// taxas são por minuto de jogo.
/// </summary>
public sealed record GameRules
{
    public const int Full = 10_000;

    /// <summary>Dias de jogo que somam um ano de idade.</summary>
    public required int DaysPerYear { get; init; }

    public required int NightStartHour { get; init; }

    public required int NightEndHour { get; init; }

    /// <summary>A partir desta hora, quem ainda não tem barraca deixa a tarefa e trabalha na sua.</summary>
    public required int FreeTimeHour { get; init; }

    public required int MinutesPerStraightStep { get; init; }

    public required int CarryCapacity { get; init; }

    public required int BaseStorage { get; init; }

    /// <summary>Parte do custo devolvida ao demolir uma construção pronta, em porcentagem.</summary>
    public required int DemolitionRefundPercent { get; init; }

    public required HealthRule Health { get; init; }

    public required EnergyRule Energy { get; init; }

    public required IReadOnlyDictionary<NeedKind, NeedRule> Needs { get; init; }

    public required IReadOnlyDictionary<NodeKind, NodeRule> Nodes { get; init; }

    public required IReadOnlyDictionary<BuildingKind, BuildingRule> Buildings { get; init; }

    /// <summary>Falha cedo, com uma mensagem clara, se os dados estiverem incompletos ou incoerentes.</summary>
    public void Validate()
    {
        RequireAll(Needs, nameof(Needs));
        RequireAll(Nodes, nameof(Nodes));
        RequireAll(Buildings, nameof(Buildings));
        Require(DaysPerYear > 0, "DaysPerYear deve ser positivo.");
        Require(MinutesPerStraightStep > 0, "MinutesPerStraightStep deve ser positivo.");
        Require(CarryCapacity > 0, "CarryCapacity deve ser positivo.");
        Require(
            NightEndHour is >= 0 and < 24 && NightStartHour is > 0 and < 24 && NightEndHour < NightStartHour,
            "A noite deve começar depois da hora em que termina.");
        Require(DemolitionRefundPercent is >= 0 and <= 100, "DemolitionRefundPercent deve ir de 0 a 100.");
        Require(Needs.Values.All(n => n.StartDay >= 1), "StartDay deve ser 1 ou mais.");
        Require(FreeTimeHour is >= 0 and < 24, "FreeTimeHour deve ir de 0 a 23.");
        Require(
            Buildings[BuildingKind.Tent].WoodCost <= CarryCapacity,
            "Uma pessoa precisa conseguir carregar a madeira da própria barraca.");
        Require(
            Energy.RestBelow > 0 && Energy.RestBelow < Energy.TiredBelow && Energy.RestBelow < Energy.RestUntil
                && Energy.RestUntil <= Full && Energy.RestRecovery > 0,
            "A pausa deve começar com o cansaço e terminar com o fôlego recuperado.");
        Require(Nodes.Values.All(n => n.MinutesPerUnit > 0), "MinutesPerUnit deve ser positivo.");
        Require(Buildings.Values.All(b => b.WorkMinutes > 0), "WorkMinutes deve ser positivo.");
    }

    private static void RequireAll<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> values, string name)
        where TKey : struct, Enum
    {
        foreach (var key in Enum.GetValues<TKey>())
        {
            Require(values.ContainsKey(key), $"{name}: falta {key}.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new FormatException($"Regras inválidas. {message}");
        }
    }
}

public sealed record HealthRule
{
    /// <summary>Saúde perdida para cada necessidade zerada.</summary>
    public required int LossPerMinute { get; init; }

    public required int RecoveryPerMinute { get; init; }

    /// <summary>A saúde só se recupera com todas as necessidades acima deste valor.</summary>
    public required int RecoverAbove { get; init; }
}

/// <summary>Fôlego: o trabalho gasta conforme o esforço da fonte ou da obra; parar e dormir recuperam.</summary>
public sealed record EnergyRule
{
    /// <summary>Abaixo deste valor a pessoa mostra cansaço, mas continua trabalhando.</summary>
    public required int TiredBelow { get; init; }

    /// <summary>Abaixo deste valor a pessoa para o trabalho e descansa.</summary>
    public required int RestBelow { get; init; }

    /// <summary>A pausa termina ao chegar neste valor.</summary>
    public required int RestUntil { get; init; }

    public required int WalkingLoss { get; init; }

    public required int IdleRecovery { get; init; }

    public required int RestRecovery { get; init; }

    /// <summary>Recuperação de quem dorme na própria barraca.</summary>
    public required int SleepRecovery { get; init; }
}

public sealed record NeedRule
{
    /// <summary>Dia em que o desafio começa. Antes disso, a necessidade não cai.</summary>
    public required int StartDay { get; init; }

    public required int LossPerMinute { get; init; }

    /// <summary>Recuperação por minuto. Usada só pelo abrigo; comida e água recuperam por unidade.</summary>
    public int RecoveryPerMinute { get; init; }

    /// <summary>Quanto uma unidade de recurso repõe.</summary>
    public int RestoredPerUnit { get; init; }

    /// <summary>O habitante consome quando a necessidade cai abaixo deste valor.</summary>
    public int ConsumeBelow { get; init; }
}

public sealed record NodeRule
{
    public required ResourceKind Resource { get; init; }

    /// <summary>Quantidade máxima; zero significa inesgotável.</summary>
    public required int Capacity { get; init; }

    public required int MinutesPerUnit { get; init; }

    /// <summary>Fôlego gasto por minuto de coleta.</summary>
    public required int Effort { get; init; }

    /// <summary>Minutos para repor uma unidade; zero significa que não se renova.</summary>
    public required int RegrowMinutes { get; init; }
}

public sealed record BuildingRule
{
    /// <summary>Dia em que a construção é liberada para o jogador.</summary>
    public required int AvailableDay { get; init; }

    public required int WoodCost { get; init; }

    public required int WorkMinutes { get; init; }

    /// <summary>Fôlego gasto por minuto de trabalho na obra.</summary>
    public required int Effort { get; init; }

    public int StorageBonus { get; init; }
}
