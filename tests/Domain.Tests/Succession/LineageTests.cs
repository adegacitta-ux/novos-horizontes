using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Tests.Succession;

public class LineageTests
{
    private const int Founder = 1, Partner = 2, Stranger = 3, Daughter = 4, Son = 5, Grandson = 6;

    private static readonly Lineage Family = new(id => id switch
    {
        Daughter or Son => [Founder, Partner],
        Grandson => [Daughter, Stranger],
        _ => [],
    });

    [Fact]
    public void Descent_goes_only_one_way()
    {
        Assert.True(Family.IsDescendant(Grandson, Founder));
        Assert.False(Family.IsDescendant(Founder, Grandson));
        Assert.False(Family.IsDescendant(Stranger, Founder));
    }

    [Fact]
    public void Kinship_follows_the_current_leader_and_never_forgets_the_founding_family()
    {
        Assert.Equal(Kinship.Child, Family.KinshipOf(Grandson, Daughter, Founder));
        Assert.Equal(Kinship.Relative, Family.KinshipOf(Son, Daughter, Founder));
        Assert.Equal(Kinship.Unrelated, Family.KinshipOf(Partner, Daughter, Founder));
        Assert.Equal(Kinship.Relative, Family.KinshipOf(Son, Stranger, Founder));
    }

    [Fact]
    public void Siblings_uncles_and_parents_are_kin_but_partners_are_not()
    {
        Assert.True(Family.AreKin(Daughter, Son));
        Assert.True(Family.AreKin(Son, Grandson));
        Assert.True(Family.AreKin(Founder, Grandson));
        Assert.False(Family.AreKin(Founder, Partner));
        Assert.False(Family.AreKin(Stranger, Son));
    }
}
