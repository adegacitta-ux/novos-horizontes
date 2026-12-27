using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O humor de quem lidera e o das crianças: aparece, tem causa, e não muda regra nenhuma.</summary>
public class ShownMoodTests
{
    private const int Day = 30;
    private const int Child = 80;

    private static readonly MoodCause[] WorkAndRule =
    [
        MoodCause.Overwork, MoodCause.Rested, MoodCause.Pushed, MoodCause.RestKept, MoodCause.ForestLost, MoodCause.LeaderHoards,
    ];

    [Fact]
    public void The_leader_and_talking_children_show_a_mood_but_do_not_have_one_that_rules()
    {
        var colony = CommunityTests.Start(Day, s => WithChild(WithChild(s, Child, 6), Child + 1, 2));
        var (child, baby) = (colony.FindPerson(Child)!, colony.FindPerson(Child + 1)!);

        Assert.True(colony.ShowsMood(colony.Founder));
        Assert.True(colony.ShowsMood(child));
        Assert.False(colony.ShowsMood(baby));
        Assert.All([colony.Founder, child, baby], p => Assert.False(colony.HasMood(p)));
        Assert.All(colony.People.Where(colony.HasMood), p => Assert.True(colony.ShowsMood(p)));
    }

    [Fact]
    public void Nobody_shows_a_mood_before_it_enters_the_game()
    {
        var colony = CommunityTests.Start(Day, s => WithChild(s, Child, 6) with { IsMoodKnown = false });

        Assert.All(colony.People, p => Assert.False(colony.ShowsMood(p)));
    }

    [Fact]
    public void They_do_not_complain_of_work_nor_of_the_orders_the_player_gives()
    {
        var colony = CommunityTests.Start(Day, s => WithChild(s, Child, 6) with
        {
            People = [.. WithChild(s, Child, 6).People.Select(p => p with { Leisure = 0 })],
            Decisions = [new Decision(DilemmaKind.Castaways, DilemmaChoice.GiveFood, s.Minute - GameTime.MinutesPerDay)],
        });

        Assert.All([colony.Founder, colony.FindPerson(Child)!], p =>
            Assert.DoesNotContain(colony.MoodFactorsOf(p), f => WorkAndRule.Contains(f.Cause)));
        Assert.Contains(colony.MoodFactorsOf(colony.People[1]), f => f.Cause == MoodCause.Overwork);
        // A escolha do inverno pesa em quem a fez, e não em quem era pequeno.
        Assert.Contains(colony.MoodFactorsOf(colony.Founder), f => f.Cause == MoodCause.CastawaysHelped);
        Assert.DoesNotContain(colony.MoodFactorsOf(colony.FindPerson(Child)!), f => f.Cause == MoodCause.CastawaysHelped);
    }

    [Fact]
    public void A_child_mourns_a_parent_more_than_a_neighbor_and_it_becomes_a_feeling()
    {
        var colony = CommunityTests.Start(Day, s =>
        {
            var with = WithChild(s, Child, 6);
            return with with
            {
                People = [.. with.People.Select(p => p.Id is 2 or 3 ? p with { Health = 0, DiedAt = s.Minute - 60, DeathCause = NeedKind.Food } : p)],
            };
        });
        var child = colony.FindPerson(Child)!;
        var grief = colony.MoodFactorsOf(child).Where(f => f.Cause == MoodCause.Grief).ToDictionary(f => f.PersonId!.Value, f => f.Amount);
        Assert.Equal(2, grief.Count);
        Assert.InRange(grief[2], (grief[3] * 2) - 1, (grief[3] * 2) + 1);

        colony.RunMinutes(12 * 60);
        Assert.True(colony.MoodOf(child) is MoodLevel.Tense or MoodLevel.Stressed);
        Assert.Equal(MoodCause.Grief, child.Feeling!.Cause);
        Assert.Equal(child.Feeling, Colony.FromSnapshot(
            colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario).FindPerson(Child)!.Feeling);
    }

    [Fact]
    public void How_they_feel_does_not_change_the_village()
    {
        var calm = Run(0);
        var troubled = Run(GameRules.Full);

        Assert.Equal(calm, troubled);

        static string Run(int stress)
        {
            var colony = CommunityTests.Start(Day, s => WithChild(s, Child, 6) with
            {
                People = [.. WithChild(s, Child, 6).People.Select(p => p.Id is 1 or Child ? p with { Stress = stress } : p)],
            });
            colony.RunMinutes(2 * GameTime.MinutesPerDay);
            var end = colony.ToSnapshot();
            return SaveFile.Serialize(end with { People = [.. end.People.Select(p => p.Id is 1 or Child ? p with { Stress = 0, Feeling = null } : p)] });
        }
    }

    private static ColonySnapshot WithChild(ColonySnapshot s, int id, int age) => s with
    {
        People =
        [
            .. s.People,
            s.People[1] with { Id = id, Name = $"Criança {id}", ParentIds = [1, 2], BirthDay = Day - (age * TestGame.Rules.Succession.DaysPerYearOfLife) },
        ],
    };
}
