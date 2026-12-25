using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Tests.Succession;

public class LifeCourseTests
{
    private static readonly LifeCourse Life = new(SuccessionData.Rule, seed: 7);

    [Fact]
    public void Newcomers_and_newborns_age_by_the_same_calendar()
    {
        var year = SuccessionData.Rule.DaysPerYearOfLife;
        var founder = Life.BirthDayFor(age: 32, day: 1);

        Assert.Equal(32, Life.AgeOn(1, founder));
        Assert.Equal(32, Life.AgeOn(year, founder));
        Assert.Equal(33, Life.AgeOn(1 + year, founder));
        Assert.Equal(0, Life.AgeOn(20, ageFromDay: 20));
        Assert.Equal(18, Life.AgeOn(20 + (18 * year), ageFromDay: 20));
    }

    [Theory]
    [InlineData(11, LifeStage.Child)]
    [InlineData(12, LifeStage.Youth)]
    [InlineData(17, LifeStage.Youth)]
    [InlineData(18, LifeStage.Adult)]
    [InlineData(59, LifeStage.Adult)]
    [InlineData(60, LifeStage.Elder)]
    public void Each_age_belongs_to_a_stage(int age, LifeStage stage) => Assert.Equal(stage, Life.StageOf(age));

    [Fact]
    public void Old_age_kills_within_the_expected_years_and_not_everyone_at_once()
    {
        var ages = Enumerable.Range(1, 200)
            .Select(id => Life.AgeOn(Life.NaturalDeathDay(id, ageFromDay: -90), ageFromDay: -90)).ToList();

        Assert.All(ages, a => Assert.InRange(a, SuccessionData.Rule.MinLifespan, SuccessionData.Rule.MaxLifespan));
        Assert.True(ages.Distinct().Count() > 8);
    }

    [Fact]
    public void The_end_is_announced_before_it_comes()
    {
        var last = Life.NaturalDeathDay(1, ageFromDay: 0);

        Assert.False(Life.IsFarewell(1, 0, last - SuccessionData.Rule.FarewellDays - 1));
        Assert.True(Life.IsFarewell(1, 0, last - SuccessionData.Rule.FarewellDays));
        Assert.True(Life.IsFarewell(1, 0, last - 1));
        Assert.False(Life.IsFarewell(1, 0, last));
    }

    [Fact]
    public void Incoherent_rules_are_refused()
    {
        var rule = SuccessionData.Rule;

        Assert.Throws<FormatException>((rule with { ElderFrom = 90 }).Validate);
        Assert.Throws<FormatException>((rule with { FarewellDays = 0 }).Validate);
        Assert.Throws<FormatException>((rule with { WorkPercent = new Dictionary<LifeStage, int>() }).Validate);
    }
}
