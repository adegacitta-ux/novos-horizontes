using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Rules;

/// <summary>Ciclo de vida e sucessão, lidos de <c>data/rules</c>. Idades em anos; prazos em dias.</summary>
public sealed record SuccessionRule
{
    /// <summary>Dia em que casar e ter filhos entram na partida.</summary>
    public required int StartDay { get; init; }

    /// <summary>Diferença de idade máxima de um casal.</summary>
    public required int MaxCoupleAgeGap { get; init; }

    /// <summary>Fome de uma criança, em porcentagem da de um adulto.</summary>
    public required int ChildFoodPercent { get; init; }

    /// <summary>Peso do luto por quem morreu de velhice, em porcentagem do luto por uma morte que podia ser evitada.</summary>
    public required int OldAgeGriefPercent { get; init; }

    /// <summary>Dias de jogo que somam um ano de vida: um ano completo do calendário.</summary>
    public required int DaysPerYearOfLife { get; init; }

    /// <summary>Antes disso a criança é de colo e fica em casa.</summary>
    public required int PlaysFrom { get; init; }

    public required int YouthFrom { get; init; }

    public required int AdultFrom { get; init; }

    public required int ElderFrom { get; init; }

    public required int MinLifespan { get; init; }

    public required int MaxLifespan { get; init; }

    /// <summary>Dias entre o aviso de que alguém está no fim da vida e a morte.</summary>
    public required int FarewellDays { get; init; }

    /// <summary>Rendimento no trabalho em cada fase da vida.</summary>
    public required IReadOnlyDictionary<LifeStage, int> WorkPercent { get; init; }

    public required BirthRule Births { get; init; }

    public required HeredityRule Heredity { get; init; }

    public required AcceptanceRule Acceptance { get; init; }

    /// <summary>Falha cedo, com uma mensagem clara, se os dados estiverem incompletos ou incoerentes.</summary>
    public void Validate()
    {
        RequireAll(WorkPercent, nameof(WorkPercent));
        RequireAll(Acceptance.Weights, nameof(Acceptance.Weights));
        RequireAll(Acceptance.Trust, nameof(Acceptance.Trust));
        Require(
            Acceptance is { BaseTrust: >= 0 and <= 100, FamilyTrustPercent: >= 0 and <= 100, OutsiderTrustLoss: >= 0 },
            "BaseTrust e FamilyTrustPercent devem ir de 0 a 100, e OutsiderTrustLoss não pode ser negativo.");
        Require(DaysPerYearOfLife > 0, "DaysPerYearOfLife deve ser positivo.");
        Require(
            PlaysFrom >= 0 && PlaysFrom < YouthFrom && YouthFrom < AdultFrom && AdultFrom < ElderFrom && ElderFrom < MinLifespan
                && MinLifespan <= MaxLifespan,
            "As fases da vida devem vir em ordem e terminar antes da morte por velhice.");
        Require(
            FarewellDays > 0 && FarewellDays <= (MinLifespan - ElderFrom) * DaysPerYearOfLife,
            "O aviso do fim da vida deve caber na velhice.");
        Require(
            Births.MaxMotherAge >= AdultFrom && Births.MaxFatherAge >= Births.MaxMotherAge && Births is { MaxChildren: > 0, CoupleDays: >= 0, DaysBetween: > 0 }
                && Births.ChancePercent is > 0 and <= 100 && Births.LightWorkPercent is > 0 and <= 100
                && Births.LightWorkDays >= 0 && Births.ExpectingDays > Births.LightWorkDays,
            "As regras de nascimento não permitem filhos.");
        Require(
            Heredity.MaxDeviation >= 0 && Heredity.StrengthGap >= 0 && Heredity.StrengthDeviation >= 4 * Heredity.StrengthGap && Heredity.MinAptitude < Heredity.MaxAptitude,
            "Os limites das aptidões estão trocados.");
        Require(Acceptance.DoubtBelow < Acceptance.SupportFrom, "DoubtBelow deve ser menor do que SupportFrom.");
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
            throw new FormatException($"Regras de sucessão inválidas. {message}");
        }
    }
}

public sealed record BirthRule
{
    public required int MaxMotherAge { get; init; }

    public required int MaxFatherAge { get; init; }

    public required int MaxChildren { get; init; }

    /// <summary>Com esta população, só a família de quem lidera continua a crescer.</summary>
    public required int MaxPeople { get; init; }

    /// <summary>Dias juntos antes de a primeira gravidez poder começar.</summary>
    public required int CoupleDays { get; init; }

    /// <summary>Dias entre um nascimento e a gravidez seguinte.</summary>
    public required int DaysBetween { get; init; }

    /// <summary>Chance em cada dia em que nada impede.</summary>
    public required int ChancePercent { get; init; }

    /// <summary>Quanto dura a gravidez.</summary>
    public required int ExpectingDays { get; init; }

    /// <summary>Últimos dias, de trabalho leve.</summary>
    public required int LightWorkDays { get; init; }

    /// <summary>Rendimento nesses últimos dias.</summary>
    public required int LightWorkPercent { get; init; }
}

/// <summary>Aptidões dos filhos, em pontos percentuais.</summary>
public sealed record HeredityRule
{
    /// <summary>Até quanto o filho foge da média dos pais.</summary>
    public required int MaxDeviation { get; init; }

    /// <summary>Quanto o talento próprio soma a uma das aptidões.</summary>
    public required int Gift { get; init; }

    /// <summary>Quanto a força inicial dos homens fica acima da média, e a das mulheres, abaixo. Bem menor do que a variação entre pessoas.</summary>
    public required int StrengthGap { get; init; }

    /// <summary>Até quanto a força foge da média: muito mais do que a diferença entre homens e mulheres.</summary>
    public required int StrengthDeviation { get; init; }

    public required int MinAptitude { get; init; }

    public required int MaxAptitude { get; init; }
}

/// <summary>Como os moradores recebem quem assume.</summary>
public sealed record AcceptanceRule
{
    /// <summary>Afinidade, boa ou ruim, que pesa na opinião.</summary>
    public required int NoticesAffinity { get; init; }

    /// <summary>Melhor aptidão, com a prática, que faz alguém parecer capaz.</summary>
    public required int CapableFrom { get; init; }

    public required int InexperiencedBelow { get; init; }

    /// <summary>Dias entre o anúncio do herdeiro e o grupo se acostumar com ele.</summary>
    public required int PreparedAfterDays { get; init; }

    public required int SupportFrom { get; init; }

    /// <summary>Quem soma isto ou menos desconfia.</summary>
    public required int DoubtBelow { get; init; }

    /// <summary>Peso de cada causa; os negativos afastam.</summary>
    public required IReadOnlyDictionary<AcceptanceCause, int> Weights { get; init; }

    /// <summary>Confiança, de 0 a 100, em um líder que ninguém conhece.</summary>
    public required int BaseTrust { get; init; }

    /// <summary>Parte da confiança ou da desconfiança no líder anterior que passa para alguém da família.</summary>
    public required int FamilyTrustPercent { get; init; }

    /// <summary>Quanto a confiança em quem não é da família começa abaixo de <see cref="BaseTrust"/>.</summary>
    public required int OutsiderTrustLoss { get; init; }

    /// <summary>O que cada reação soma à confiança inicial.</summary>
    public required IReadOnlyDictionary<AcceptanceLevel, int> Trust { get; init; }
}
