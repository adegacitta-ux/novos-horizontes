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

    public required RainRule Rain { get; init; }

    public required IReadOnlyDictionary<Season, SeasonRule> Seasons { get; init; }

    /// <summary>Dias de cada uma das quatro estações.</summary>
    public int DaysPerSeason => Math.Max(1, DaysPerYear / 4);

    public required IReadOnlyDictionary<NeedKind, NeedRule> Needs { get; init; }

    public required IReadOnlyDictionary<NodeKind, NodeRule> Nodes { get; init; }

    public required IReadOnlyDictionary<BuildingKind, BuildingRule> Buildings { get; init; }

    /// <summary>Dia em que o grupo aprende a fabricar ferramentas.</summary>
    public required int CraftingDay { get; init; }

    public required IReadOnlyDictionary<ToolKind, ToolRule> Tools { get; init; }

    /// <summary>Falha cedo, com uma mensagem clara, se os dados estiverem incompletos ou incoerentes.</summary>
    public void Validate()
    {
        RequireAll(Needs, nameof(Needs));
        RequireAll(Seasons, nameof(Seasons));
        RequireAll(Nodes, nameof(Nodes));
        RequireAll(Tools, nameof(Tools));
        Require(
            Tools.Values.All(t => t is { Power: > 0, Uses: > 0, WorkMinutes: > 0 } && (t.Node is not null) != t.ForBuilding),
            "Cada ferramenta precisa de força, usos e um único trabalho.");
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
            Rain.MinHours > 0 && Rain.MinHours <= Rain.MaxHours && Rain.MaxHours <= 22 - NightEndHour,
            "A chuva precisa caber entre o amanhecer e a meia-noite.");
        Require(Rain.MinutesPerWaterUnit > 0, "MinutesPerWaterUnit deve ser positivo.");
        Require(Rain.WarmUpBelow < Rain.WarmUntil && Rain.WarmUntil <= Full, "WarmUntil deve passar de WarmUpBelow.");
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

/// <summary>Chuva e como o grupo reage a ela.</summary>
public sealed record RainRule
{
    /// <summary>Dia da primeira chuva.</summary>
    public required int FirstDay { get; init; }

    public required int MinHours { get; init; }

    public required int MaxHours { get; init; }

    /// <summary>Calor perdido por minuto por quem está na chuva.</summary>
    public required int ColdPerMinute { get; init; }

    /// <summary>Calor recuperado por minuto dentro da própria barraca.</summary>
    public required int WarmUpPerMinute { get; init; }

    /// <summary>Com menos calor do que isto, a pessoa vai se aquecer na barraca.</summary>
    public required int WarmUpBelow { get; init; }

    public required int WarmUntil { get; init; }

    /// <summary>Minutos de chuva para o armazém recolher uma unidade de água.</summary>
    public required int MinutesPerWaterUnit { get; init; }
}

/// <summary>Efeitos de uma estação, em porcentagem do normal.</summary>
public sealed record SeasonRule
{
    /// <summary>Chance de chover em cada dia.</summary>
    public required int RainPercent { get; init; }

    /// <summary>Ritmo de crescimento das frutas, de 0 a 100.</summary>
    public required int BerryGrowthPercent { get; init; }

    /// <summary>Ritmo com que os cardumes se refazem, de 0 a 100.</summary>
    public required int FishGrowthPercent { get; init; }

    public required int ColdPercent { get; init; }

    public required int HungerPercent { get; init; }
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

    /// <summary>Se é impossível coletar com as mãos.</summary>
    public bool RequiresTool { get; init; }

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

    public int StoneCost { get; init; }

    public required int WorkMinutes { get; init; }

    /// <summary>Fôlego gasto por minuto de trabalho na obra.</summary>
    public required int Effort { get; init; }

    public int StorageBonus { get; init; }
}

/// <summary>Uma ferramenta serve a um tipo de fonte ou às obras.</summary>
public sealed record ToolRule
{
    public NodeKind? Node { get; init; }

    public bool ForBuilding { get; init; }

    /// <summary>Rendimento por minuto; com as mãos é 1.</summary>
    public required int Power { get; init; }

    /// <summary>Esforço do trabalho com ela, em relação ao feito com as mãos.</summary>
    public required int EffortPercent { get; init; }

    public required int Uses { get; init; }

    public required int WoodCost { get; init; }

    public required int StoneCost { get; init; }

    public required int WorkMinutes { get; init; }

    /// <summary>Fôlego gasto por minuto para fabricá-la.</summary>
    public required int Effort { get; init; }

    public bool NeedsWorkbench { get; init; }
}
