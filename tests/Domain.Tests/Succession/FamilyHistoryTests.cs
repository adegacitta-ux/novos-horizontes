using System.Text.Json;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Tests.Succession;

public class FamilyHistoryTests
{
    private const int Founder = 1, Partner = 2, Stranger = 3, Daughter = 4, Son = 5, Grandson = 6;

    private static readonly FamilyHistory ThreeGenerations = new FamilyHistory()
        .WithPerson(Founder, "Teresa", -95)
        .WithPerson(Partner, "Bento", -80)
        .WithPerson(Stranger, "Iara", -90)
        .WithLeader(Founder, how: null, day: 1)
        .WithUnion(Founder, Partner, 20)
        .WithPerson(Daughter, "Rosa", 25, Founder, Partner)
        .WithPerson(Son, "Caio", 33, Founder, Partner)
        .WithPerson(Grandson, "Davi", 90, Daughter, Stranger)
        .WithDeath(Founder, 109)
        .WithLeader(Daughter, SuccessionKind.ChildSucceeds, 109);

    [Fact]
    public void The_dead_stay_in_the_family_memory()
    {
        Assert.Equal(109, ThreeGenerations.Find(Founder)?.DeathDay);
        Assert.Equal(["Rosa", "Caio"], ThreeGenerations.ChildrenOf(Founder).Select(c => c.Name));
        Assert.True(ThreeGenerations.IsDescendant(Grandson, Founder));
        Assert.False(ThreeGenerations.IsDescendant(Founder, Grandson));
    }

    [Fact]
    public void Each_leader_has_a_term_that_ends_when_the_next_begins()
    {
        Assert.Equal(
            [new(Founder, null, 1, 109), new(Daughter, SuccessionKind.ChildSucceeds, 109)], ThreeGenerations.Terms);
        Assert.Equal(Daughter, ThreeGenerations.CurrentTerm?.PersonId);
    }

    [Fact]
    public void Kinship_follows_the_current_leader_and_never_forgets_the_founding_family()
    {
        Assert.Equal(Kinship.Child, ThreeGenerations.KinshipOf(Grandson, Daughter));
        Assert.Equal(Kinship.Relative, ThreeGenerations.KinshipOf(Son, Daughter));
        Assert.Equal(Kinship.Unrelated, ThreeGenerations.KinshipOf(Partner, Daughter));
        Assert.Equal(Kinship.Relative, ThreeGenerations.KinshipOf(Son, Stranger));
    }

    [Fact]
    public void The_same_person_is_not_recorded_twice() =>
        Assert.Throws<InvalidOperationException>(() => ThreeGenerations.WithPerson(Son, "Caio", 33));

    [Fact]
    public void The_memory_survives_saving_and_loading()
    {
        var json = JsonSerializer.Serialize(ThreeGenerations);
        var loaded = JsonSerializer.Deserialize<FamilyHistory>(json)!;

        Assert.Equal(json, JsonSerializer.Serialize(loaded));
        Assert.Equal(Kinship.Child, loaded.KinshipOf(Grandson, Daughter));
    }
}
