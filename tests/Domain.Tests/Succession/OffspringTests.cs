using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Succession;

public class OffspringTests
{
    private static readonly CoupleStatus Ready = new(1, 2, 36, 30, CoupleSinceDay: 10, 0, null, HasHome: true, HasFood: true);

    private static readonly IReadOnlyDictionary<SkillKind, int> Strong = new Dictionary<SkillKind, int>
    {
        [SkillKind.Strength] = 20, [SkillKind.Handcraft] = 0, [SkillKind.Nature] = -10,
    };

    private static readonly IReadOnlyDictionary<SkillKind, int> Skilled = new Dictionary<SkillKind, int>
    {
        [SkillKind.Strength] = -10, [SkillKind.Handcraft] = 20, [SkillKind.Nature] = 0,
    };

    [Fact]
    public void A_couple_is_told_what_keeps_it_from_having_children()
    {
        var offspring = new Offspring(SuccessionData.Rule, seed: 1);

        Assert.Equal(BirthObstacle.None, offspring.ObstacleFor(Ready, 20));
        Assert.Equal(BirthObstacle.TooSoon, offspring.ObstacleFor(Ready, 11));
        Assert.Equal(BirthObstacle.TooSoon, offspring.ObstacleFor(Ready with { Children = 1, LastBirthDay = 18 }, 20));
        Assert.Equal(BirthObstacle.NoHome, offspring.ObstacleFor(Ready with { HasHome = false }, 20));
        Assert.Equal(BirthObstacle.LittleFood, offspring.ObstacleFor(Ready with { HasFood = false }, 20));
        Assert.Equal(BirthObstacle.EnoughChildren, offspring.ObstacleFor(Ready with { Children = 3 }, 20));
        Assert.Equal(BirthObstacle.TooYoung, offspring.ObstacleFor(Ready with { SecondAge = 17 }, 20));
        Assert.Equal(BirthObstacle.TooOld, offspring.ObstacleFor(Ready with { FirstAge = 46, HasHome = false }, 20));
    }

    [Fact]
    public void Births_follow_the_daily_chance_and_repeat_with_the_same_seed()
    {
        var born = Enumerable.Range(0, 2000).Count(seed => new Offspring(SuccessionData.Rule, seed).IsConceivedOn(Ready, 20));

        Assert.InRange(born, 2000 * (SuccessionData.Rule.Births.ChancePercent - 4) / 100, 2000 * (SuccessionData.Rule.Births.ChancePercent + 4) / 100);
        Assert.Equal(
            Enumerable.Range(14, 60).Where(day => new Offspring(SuccessionData.Rule, 5).IsConceivedOn(Ready, day)),
            Enumerable.Range(14, 60).Where(day => new Offspring(SuccessionData.Rule, 5).IsConceivedOn(Ready with { FirstId = 2, SecondId = 1 }, day)));
    }

    [Fact]
    public void Children_take_after_both_parents_but_are_their_own_people()
    {
        var offspring = new Offspring(SuccessionData.Rule, seed: 3);
        var children = Enumerable.Range(10, 300).Select(id => offspring.AptitudesFor(id, id % 2 == 0, Strong, Skilled)).ToList();

        // Média dos pais (5, 10 e -5) mais um terço do talento.
        Assert.InRange(children.Average(c => c[SkillKind.Strength]), 6, 11);
        Assert.InRange(children.Average(c => c[SkillKind.Handcraft]), 11, 16);
        Assert.InRange(children.Average(c => c[SkillKind.Nature]), -4, 1);
        Assert.All(children, c => Assert.All(c.Values, v => Assert.InRange(
            v, SuccessionData.Rule.Heredity.MinAptitude, SuccessionData.Rule.Heredity.MaxAptitude)));

        // Os três talentos aparecem: nem todo filho é bom no mesmo que os irmãos.
        Assert.Equal(3, children.Select(c => c.MaxBy(s => s.Value).Key).Distinct().Count());
        Assert.Equal(offspring.AptitudesFor(10, true, Strong, Skilled), offspring.AptitudesFor(10, true, Skilled, Strong));
    }

    [Fact]
    public void Strength_differs_far_more_from_person_to_person_than_between_men_and_women()
    {
        var offspring = new Offspring(SuccessionData.Rule, seed: 3);
        var none = new Dictionary<SkillKind, int>();
        int[] Of(bool isWoman, SkillKind skill) => [.. Enumerable.Range(10, 2000).Select(id => offspring.AptitudesFor(id, isWoman, none, none)[skill])];
        var (women, men) = (Of(true, SkillKind.Strength), Of(false, SkillKind.Strength));
        var gap = men.Average() - women.Average();
        Assert.InRange(gap, 3, 2 * SuccessionData.Rule.Heredity.StrengthGap);
        Assert.True(women.Max() - women.Min() > 4 * gap, "Dentro de cada grupo a distância é muito maior.");
        Assert.InRange(women.Count(w => w > men.Average()), 2000 * 30 / 100, 2000 / 2);
        Assert.Equal(Of(true, SkillKind.Handcraft), Of(false, SkillKind.Handcraft));
        Assert.Equal(Of(true, SkillKind.Nature), Of(false, SkillKind.Nature));
    }
}
