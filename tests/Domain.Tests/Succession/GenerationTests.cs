using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Tests.Succession;

/// <summary>Muitas famílias, do desembarque à morte do fundador por velhice, só com as regras puras.</summary>
public class GenerationTests
{
    private const int Families = 1000;

    [Theory]
    [InlineData(18, 90)]
    [InlineData(30, 70)]
    public void Most_founders_who_marry_early_leave_a_grown_heir(int weddingDay, int atLeastPercent)
    {
        var grown = Enumerable.Range(0, Families).Count(seed => AgesOfChildrenAtDeath(seed, weddingDay).Any(
            age => age >= SuccessionData.Rule.AdultFrom));

        Assert.True(grown * 100 / Families >= atLeastPercent, $"Só {grown} de {Families} deixaram um herdeiro adulto.");
    }

    [Fact]
    public void Marrying_too_late_leaves_no_children() =>
        Assert.All(Enumerable.Range(0, 100), seed => Assert.Empty(AgesOfChildrenAtDeath(seed, weddingDay: 170)));

    private static List<int> AgesOfChildrenAtDeath(int seed, int weddingDay)
    {
        var life = new LifeCourse(SuccessionData.Rule, seed);
        var offspring = new Offspring(SuccessionData.Rule, seed);
        var founder = life.BirthDayFor(age: 32, day: 1);
        var partner = life.BirthDayFor(age: 27, day: 1);
        var death = life.NaturalDeathDay(1, founder);
        var births = new List<int>();
        for (var day = weddingDay; day < death; day++)
        {
            var couple = new CoupleStatus(
                1, 2, life.AgeOn(day, founder), life.AgeOn(day, partner), weddingDay, births.Count,
                births.Count > 0 ? births[^1] : null, HasHome: true, HasFood: true);
            if (offspring.IsConceivedOn(couple, day))
            {
                births.Add(day);
            }
        }

        return [.. births.Select(born => life.AgeOn(death, born))];
    }
}
