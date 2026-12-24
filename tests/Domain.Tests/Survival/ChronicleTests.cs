using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Crônica, memória dos moradores, pessoas acompanhadas e metas longas.</summary>
public class ChronicleTests
{
    [Fact]
    public void The_story_starts_with_the_arrival_and_keeps_only_what_matters()
    {
        var colony = TestGame.Start();
        colony.RunMinutes(3 * GameTime.MinutesPerDay);

        Assert.Equal(ChronicleKind.Arrival, colony.Chronicle[0].Kind);
        Assert.True(colony.Chronicle.Count < colony.Events.Count);
        Assert.Equal(Enumerable.Range(1, colony.Chronicle.Count), colony.Chronicle.Select(e => e.Id));
    }

    [Fact]
    public void Strong_memories_last_and_small_ones_fade()
    {
        var colony = CommunityTests.Start(day: 60, change: s => s with
        {
            Bonds = [new Bond(2, 3, 9000, BondKind.Couple)],
            Chronicle =
            [
                new ChronicleEntry(1, ChronicleKind.Arrival, 0),
                new ChronicleEntry(2, ChronicleKind.Feast, 5 * GameTime.MinutesPerDay),
                new ChronicleEntry(3, ChronicleKind.Couple, 6 * GameTime.MinutesPerDay, 2, 3),
            ],
        });

        Assert.Equal([ChronicleKind.Couple, ChronicleKind.Arrival], colony.MemoriesOf(colony.People[1]).Select(m => m.Entry.Kind));
        Assert.All(colony.MemoriesOf(colony.People[1]), m => Assert.True(m.IsLasting));
        Assert.Equal([ChronicleKind.Arrival], colony.MemoriesOf(colony.People[3]).Select(m => m.Entry.Kind));
        Assert.Equal(3, colony.Chronicle.Count);
    }

    [Fact]
    public void Nobody_remembers_what_happened_before_they_came()
    {
        var colony = CommunityTests.Start(day: 30, change: s => s with
        {
            Chronicle =
            [
                new ChronicleEntry(1, ChronicleKind.Arrival, 0),
                new ChronicleEntry(2, ChronicleKind.Joined, 29 * GameTime.MinutesPerDay, 4),
                new ChronicleEntry(3, ChronicleKind.Feast, (29 * GameTime.MinutesPerDay) + 60),
            ],
        });
        Assert.Equal([ChronicleKind.Joined, ChronicleKind.Feast], colony.MemoriesOf(colony.People[3]).Select(m => m.Entry.Kind));
    }

    [Fact]
    public void An_old_save_tells_again_what_it_still_knows()
    {
        var colony = CommunityTests.Start(day: 30, change: s => s with
        {
            Chronicle = null,
            Events = [new GameEvent(EventKind.SettlementFounded, 13 * GameTime.MinutesPerDay)],
            Decisions = [new Decision(DilemmaKind.WinterFood, DilemmaChoice.EatWell, 10 * GameTime.MinutesPerDay)],
        });
        Assert.Equal([ChronicleKind.Arrival, ChronicleKind.Choice, ChronicleKind.SettlementFounded], colony.Chronicle.Select(e => e.Kind));
    }

    [Fact]
    public void Followed_people_and_the_whole_story_survive_a_save()
    {
        var colony = CommunityTests.Start(day: 30);
        Assert.Equal(CommandResult.Ok, colony.ToggleFollow(3));
        Assert.Equal(CommandResult.InvalidTarget, colony.ToggleFollow(99));

        var loaded = Colony.FromSnapshot(
            colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
        Assert.Equal([3], loaded.Followed);
        Assert.Equal(colony.Chronicle, loaded.Chronicle);
        Assert.Equal(colony.People.Select(p => p.Trust), loaded.People.Select(p => p.Trust));

        colony.ToggleFollow(3);
        Assert.Empty(colony.Followed);
    }

    [Fact]
    public void A_goal_is_reached_once_and_enters_the_story()
    {
        var colony = CommunityTests.Start(day: 30, change: s => s with { Bonds = [new Bond(2, 3, 9000, BondKind.Couple)] });
        colony.RunMinutes(5 * 60);

        Assert.True(colony.HasReached(MilestoneKind.FirstCouple));
        Assert.Single(colony.Chronicle, e => e.Milestone == MilestoneKind.FirstCouple);
        Assert.False(colony.IsRooted);
    }
}
