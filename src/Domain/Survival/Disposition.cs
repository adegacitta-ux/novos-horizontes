namespace NovosHorizontes.Domain.Survival;

/// <summary>O que faz alguém acordar melhor ou pior.</summary>
public enum DispositionCause
{
    SleptWell,
    SleptLittle,
    DarkHome,
    WokeHungry,
    WokeThirsty,
    GoodMeal,
    WokeCold,

    /// <summary>O corpo ainda sente o trabalho da véspera.</summary>
    Sore,
    Unwell,
    OldAge,
    NearBirth,
    GoodMood,
    BadMood,

    /// <summary>Um dia bom sem explicação.</summary>
    GoodDay,

    /// <summary>Um dia ruim sem explicação.</summary>
    BadDay,
}

public enum DispositionLevel
{
    Low,
    Common,
    High,
}

/// <summary>Uma causa e quantos pontos percentuais ela soma; negativo atrapalha.</summary>
public sealed record DispositionFactor(DispositionCause Cause, int Amount);

/// <summary>Como a pessoa acordou, válido até a manhã seguinte.</summary>
/// <param name="Day">O dia em que acordou assim.</param>
/// <param name="WorkPercent">Quanto rende, em porcentagem do comum.</param>
/// <param name="BreathPercent">Quanto o fôlego dura, em porcentagem do comum.</param>
/// <param name="Factors">As causas, da que mais pesa à que menos pesa.</param>
public sealed record Disposition(int Day, int WorkPercent, int BreathPercent, IReadOnlyList<DispositionFactor> Factors);
