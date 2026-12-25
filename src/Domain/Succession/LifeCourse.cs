using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Succession;

public enum LifeStage
{
    Child,

    /// <summary>Já ajuda, mas ainda não lidera nem forma família.</summary>
    Youth,
    Adult,
    Elder,
}

/// <summary>
/// Idade, fases da vida e morte por velhice. Conta-se a partir de um dia, em geral o do nascimento: quem chegou à ilha
/// já adulto nasceu em um dia negativo. O acaso vem da semente da partida, e por isso não precisa ser salvo.
/// </summary>
public sealed class LifeCourse(SuccessionRule rule, int seed)
{
    private const int LifespanRoll = 7100;

    /// <summary>Dia do nascimento de quem tem <paramref name="age"/> anos completos em <paramref name="day"/>.</summary>
    public int BirthDayFor(int age, int day) => day - (age * rule.DaysPerYearOfLife);

    public int AgeOn(int day, int ageFromDay) => Math.Max(0, day - ageFromDay) / rule.DaysPerYearOfLife;

    public LifeStage StageOf(int age) =>
        age >= rule.ElderFrom ? LifeStage.Elder
        : age >= rule.AdultFrom ? LifeStage.Adult
        : age >= rule.YouthFrom ? LifeStage.Youth
        : LifeStage.Child;

    public int WorkPercentOf(int age) => rule.WorkPercent[StageOf(age)];

    /// <summary>Dia em que a pessoa morre de velhice, se nada acontecer antes.</summary>
    public int NaturalDeathDay(int personId, int ageFromDay)
    {
        var years = rule.MinLifespan
            + SeededRoll.Next(seed, personId, LifespanRoll, rule.MaxLifespan - rule.MinLifespan + 1);
        return ageFromDay + (years * rule.DaysPerYearOfLife);
    }

    /// <summary>Se a pessoa está nos últimos dias, e o jogador já deve saber.</summary>
    public bool IsFarewell(int personId, int ageFromDay, int day)
    {
        var last = NaturalDeathDay(personId, ageFromDay);
        return day >= last - rule.FarewellDays && day < last;
    }
}
