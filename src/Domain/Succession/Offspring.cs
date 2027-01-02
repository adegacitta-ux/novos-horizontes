using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Succession;

/// <summary>O que impede um casal de ter um filho agora; a interface diz ao jogador o que falta.</summary>
public enum BirthObstacle
{
    None,
    TooYoung,
    TooOld,
    EnoughChildren,

    /// <summary>O casal é recente ou o último filho acabou de nascer.</summary>
    TooSoon,
    NoHome,
    LittleFood,

    /// <summary>Já mora gente demais para o tamanho do lugar.</summary>
    Crowded,

    /// <summary>Os dois não podem gerar um filho juntos, mas podem adotar.</summary>
    OnlyAdoption,

    /// <summary>Já esperam um filho.</summary>
    Expecting,
}

/// <summary>Situação de um casal em um dia.</summary>
public sealed record CoupleStatus(
    int FirstId, int SecondId, int FirstAge, int SecondAge, int CoupleSinceDay, int Children, int? LastBirthDay,
    bool HasHome, bool HasFood, bool HasRoom = true, bool CanConceive = true, bool IsExpecting = false,
    bool IsFirstWoman = true, bool IsSecondWoman = true);

/// <summary>Nascimentos e o que os filhos herdam.</summary>
public sealed class Offspring(SuccessionRule rule, int seed)
{
    private const int BirthRoll = 7200;
    private const int DeviationRoll = 7300;
    private const int GiftRoll = 7400;

    /// <summary>O primeiro impedimento, dos que não têm mais jeito aos que o jogador pode resolver.</summary>
    public BirthObstacle ObstacleFor(CoupleStatus couple, int day)
    {
        if (couple.IsExpecting)
        {
            return BirthObstacle.Expecting;
        }

        if (couple.FirstAge > MaxAgeOf(couple.IsFirstWoman) || couple.SecondAge > MaxAgeOf(couple.IsSecondWoman))
        {
            return BirthObstacle.TooOld;
        }

        if (couple.Children >= rule.Births.MaxChildren)
        {
            return BirthObstacle.EnoughChildren;
        }

        if (Math.Min(couple.FirstAge, couple.SecondAge) < rule.AdultFrom)
        {
            return BirthObstacle.TooYoung;
        }

        if (!couple.CanConceive)
        {
            return BirthObstacle.OnlyAdoption;
        }

        if (!couple.HasHome)
        {
            return BirthObstacle.NoHome;
        }

        if (!couple.HasFood)
        {
            return BirthObstacle.LittleFood;
        }

        if (!couple.HasRoom)
        {
            return BirthObstacle.Crowded;
        }

        return day - couple.CoupleSinceDay < rule.Births.CoupleDays
            || (couple.LastBirthDay is { } last && day - last < rule.Births.DaysBetween)
            ? BirthObstacle.TooSoon
            : BirthObstacle.None;
    }

    private int MaxAgeOf(bool isWoman) => isWoman ? rule.Births.MaxMotherAge : rule.Births.MaxFatherAge;

    /// <summary>Se uma gravidez do casal começa neste dia; deve ser perguntado uma vez por dia.</summary>
    public bool IsConceivedOn(CoupleStatus couple, int day) =>
        ObstacleFor(couple, day) == BirthObstacle.None
        && SeededRoll.Next(
            seed, day, BirthRoll + (Math.Min(couple.FirstId, couple.SecondId) * 1009) + Math.Max(couple.FirstId, couple.SecondId), 100)
            < rule.Births.ChancePercent;

    /// <summary>
    /// Aptidões de nascença do filho: a média dos pais, um desvio em cada uma e um talento próprio. A prática dos pais
    /// não passa adiante. A força varia muito de pessoa para pessoa e pouco, na média, entre homens e mulheres.
    /// </summary>
    public IReadOnlyDictionary<SkillKind, int> AptitudesFor(
        int childId, bool isWoman, IReadOnlyDictionary<SkillKind, int> one, IReadOnlyDictionary<SkillKind, int> other)
    {
        var skills = Enum.GetValues<SkillKind>();
        var gift = skills[SeededRoll.Next(seed, childId, GiftRoll, skills.Length)];
        return skills.ToDictionary(skill => skill, skill =>
        {
            var isStrength = skill == SkillKind.Strength;
            var spread = isStrength ? rule.Heredity.StrengthDeviation : rule.Heredity.MaxDeviation;
            var average = (one.GetValueOrDefault(skill) + other.GetValueOrDefault(skill)) / 2;
            var deviation = SeededRoll.Next(seed, childId, DeviationRoll + (int)skill, (2 * spread) + 1) - spread;
            return Math.Clamp(
                average + deviation + (!isStrength ? 0 : isWoman ? -rule.Heredity.StrengthGap : rule.Heredity.StrengthGap) + (skill == gift ? rule.Heredity.Gift : 0),
                rule.Heredity.MinAptitude, rule.Heredity.MaxAptitude);
        });
    }
}
