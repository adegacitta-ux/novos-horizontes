using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>De onde vem uma criança: a gravidez, a adoção e o nome que ela recebe.</summary>
public class ArrivalOfChildrenTests
{
    private const int Day = 40;
    private const int Founder = 1, Ana = 2, Bento = 3, Clara = 4, Rosa = 10, Caio = 11;

    [Fact]
    public void A_pregnancy_lasts_its_days_and_the_first_child_is_ronan()
    {
        var colony = Start(s => s with { Bonds = [Couple(Ana, Bento)] });
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ChildExpected), 30 * GameTime.MinutesPerDay);
        var ana = colony.FindPerson(Ana)!;
        var since = colony.Time.Day;
        Assert.Equal(Bento, ana.Expecting!.OtherParentId);
        Assert.Null(colony.FindPerson(Bento)!.Expecting);
        Assert.Equal(BirthObstacle.Expecting, colony.BirthObstacleOf(ana));
        Assert.Equal(ana.Expecting, Restored(colony).FindPerson(Ana)!.Expecting);

        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ChildBorn), 20 * GameTime.MinutesPerDay);
        Assert.Equal(since + colony.Rules.Succession.Births.ExpectingDays, colony.Time.Day);
        Assert.Null(ana.Expecting);
        var child = colony.People[^1];
        Assert.Equal(("Ronan", false), (child.Name, child.IsWoman));
        Assert.Equal([Ana, Bento], child.ParentIds.Order());
    }

    [Fact]
    public void Who_expects_a_child_does_not_hunt_and_ends_with_light_work()
    {
        var colony = Start(s => Expecting(s with { Bonds = [Couple(Ana, Bento)] }, Day - 7));
        var ana = colony.FindPerson(Ana)!;
        Assert.True(colony.IsNearBirth(ana));
        for (var i = 0; i < 600; i++)
        {
            colony.Tick();
            Assert.False(ana.Assignment is Assignment.Hunt or Assignment.Wood or Assignment.Stone or Assignment.Build or Assignment.Farm, $"{ana.Assignment}");
        }
    }

    [Fact]
    public void The_child_is_born_even_if_the_father_dies()
    {
        var colony = Start(s => Expecting(s with
        {
            Bonds = [Couple(Ana, Bento)],
            People = [.. s.People.Select(p => p.Id == Bento ? p with { DiedAt = (Day - 1) * GameTime.MinutesPerDay } : p)],
        }, Day - 8));
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ChildBorn), 2 * GameTime.MinutesPerDay);
        Assert.Contains(Bento, colony.People[^1].ParentIds);
    }

    [Fact]
    public void Two_women_do_not_conceive_but_adopt_an_orphan_of_the_village()
    {
        var colony = Start(s => Orphaned(s) with { Bonds = [Couple(Ana, Clara)] });
        Assert.Equal(BirthObstacle.OnlyAdoption, colony.BirthObstacleOf(colony.FindPerson(Ana)!));
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ChildAdopted), 4 * GameTime.MinutesPerDay);

        var child = colony.FindPerson(Rosa)!;
        Assert.Equal([Ana, Clara], child.AdopterIds);
        Assert.Equal([20], child.ParentIds);
        Assert.Contains(child, colony.ChildrenOf(colony.FindPerson(Clara)!));
        Assert.Contains(child, colony.HouseOf(colony.FindPerson(Ana)!).Members);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.Adopted && e.PersonId == Rosa);
        Assert.Contains(colony.MemoriesOf(colony.FindPerson(Clara)!), m => m.Entry.Kind == ChronicleKind.Adopted && m.IsLasting);
        Assert.Equal(child.AdopterIds, Restored(colony).FindPerson(Rosa)!.AdopterIds);
    }

    [Fact]
    public void The_leader_is_asked_and_may_decline_only_once()
    {
        var colony = Start(s => Orphaned(s) with { Bonds = [Couple(Founder, Ana)] });
        RunAnswering(colony, () => colony.PendingDilemma == DilemmaKind.Adoption, 4 * GameTime.MinutesPerDay);
        Assert.Equal(Rosa, colony.ChildToAdopt?.Id);
        Assert.Equal(Rosa, Restored(colony).ChildToAdopt?.Id);

        var other = Restored(colony);
        Assert.Equal(CommandResult.Ok, other.Decide(DilemmaChoice.DeclineAdoption));
        for (var i = 0; i < 3 * GameTime.MinutesPerDay; i++)
        {
            other.Tick();
            Assert.NotEqual(DilemmaKind.Adoption, other.PendingDilemma);
        }

        Assert.Empty(other.FindPerson(Rosa)!.AdopterIds);
        Assert.Equal(CommandResult.Ok, colony.Decide(DilemmaChoice.Adopt));
        Assert.Contains(colony.FindPerson(Rosa)!, colony.ChildrenOf(colony.Founder));
    }

    [Fact]
    public void A_child_without_family_comes_by_boat_and_finds_a_home()
    {
        var colony = Start(s => s with { Bonds = [Couple(Ana, Clara)], NextBoatDay = Day }, arrivalPercent: 100);
        RunAnswering(colony, () => colony.Events.Any(e => e.Kind == EventKind.OrphanLanded), 12 * GameTime.MinutesPerDay);
        var child = colony.FindPerson(colony.Events.Last(e => e.Kind == EventKind.OrphanLanded).PersonId!.Value)!;
        Assert.True(colony.IsWaitingForHome(child));
        Assert.InRange(colony.AgeOf(child), colony.Rules.Adoptions.MinAge, colony.Rules.Adoptions.MaxAge);

        RunAnswering(colony, () => !child.IsVisitor, 6 * GameTime.MinutesPerDay);
        Assert.Equal([Ana, Clara], child.AdopterIds);
        Assert.Contains(child, colony.People);
        Assert.Equal(colony.TentOf(colony.FindPerson(Ana)!), colony.TentOf(child));
    }

    [Fact]
    public void Without_a_couple_no_child_comes_alone()
    {
        var colony = Start(s => s with { Bonds = [], NextBoatDay = Day }, arrivalPercent: 100);
        RunAnswering(colony, () => colony.Events.Any(e => e.Kind == EventKind.BoatLanded), 12 * GameTime.MinutesPerDay);
        Assert.All(colony.Visitors, v => Assert.True(colony.AgeOf(v) >= 18));
    }

    [Theory]
    [InlineData(true, "Clara")]
    [InlineData(false, null)]
    public void A_child_of_a_deadly_winter_carries_the_name_of_who_was_lost(bool wasLiked, string? expected)
    {
        // O inverno do quarto ano vai do dia 46 ao 48. Caio já nasceu na ilha: Ronan não é mais o nome da vez.
        var colony = Start(s => Expecting(s with
        {
            Bonds = wasLiked ? [Couple(Ana, Bento), new Bond(Ana, Clara, 5000, BondKind.Friends)] : [Couple(Ana, Bento)],
            People =
            [
                .. s.People.Select(p => p.Id == Clara ? p with { DiedAt = (46 * GameTime.MinutesPerDay) + 60 } : p),
                Child(s, Caio, "Caio", 1, [Bento]),
            ],
        }, 41), day: 49);
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ChildBorn), 2 * GameTime.MinutesPerDay);
        var child = colony.People[^1];
        Assert.Equal(wasLiked ? Clara : null, child.NamesakeId);
        Assert.True(expected is null ? child.Name != "Clara" : child.Name == expected && child.IsWoman, child.Name);
    }

    private static Colony Start(Func<ColonySnapshot, ColonySnapshot> change, int arrivalPercent = 0, int day = Day)
    {
        var start = CommunityTests.Start(day, s => change(s with
        {
            People = [.. s.People.Select(p => p with { BirthDay = day - (30 * TestGame.Rules.Succession.DaysPerYearOfLife), AgeFromDay = null })],
        }));
        var rules = start.Rules with { Adoptions = start.Rules.Adoptions with { FirstDay = 1, ArrivalChancePercent = arrivalPercent }, Visits = start.Rules.Visits with { FirstDay = arrivalPercent > 0 ? 1 : 999 } };
        return Colony.FromSnapshot(rules, start.Map, start.ToSnapshot(), TestGame.Scenario);
    }

    /// <summary>Espera o fato, respondendo a qualquer outro dilema com a última opção.</summary>
    private static void RunAnswering(Colony colony, Func<bool> condition, int limit) => colony.RunUntil(() =>
    {
        if (condition())
        {
            return true;
        }

        if (colony.PendingDilemma is { } dilemma)
        {
            Assert.Equal(CommandResult.Ok, colony.Decide(Colony.ChoicesOf(dilemma)[^1]));
        }

        return false;
    }, limit);

    private static Bond Couple(int one, int other) => new(one, other, 8000, BondKind.Couple);

    private static ColonySnapshot Expecting(ColonySnapshot s, int since) =>
        s with { People = [.. s.People.Select(p => p.Id == Ana ? p with { Expecting = new Pregnancy(Bento, since) } : p)] };

    private static PersonSnapshot Child(ColonySnapshot s, int id, string name, int age, IReadOnlyList<int> parents) =>
        s.People[1] with { Id = id, Name = name, BirthDay = Day - (age * TestGame.Rules.Succession.DaysPerYearOfLife), AgeFromDay = null, ParentIds = parents, IsWoman = null };

    /// <summary>Rosa, de seis anos, cujo pai morreu há dias.</summary>
    private static ColonySnapshot Orphaned(ColonySnapshot s) => s with
    {
        People =
        [
            .. s.People, Child(s, Rosa, "Rosa", 6, [20]),
            s.People[2] with { Id = 20, Name = "Rui", DiedAt = (Day - 5) * GameTime.MinutesPerDay, ParentIds = [] },
        ],
    };

    private static Colony Restored(Colony colony) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
