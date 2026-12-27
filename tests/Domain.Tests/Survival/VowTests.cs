using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class VowTests
{
    private static readonly int Planks = TestGame.Rules.Nodes[NodeKind.Wreck].Capacity;

    [Fact]
    public void Nobody_touches_the_wreck_until_the_leader_says_so()
    {
        var colony = Landed();
        colony.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.Equal(Planks, colony.Wreck!.Amount);
        Assert.Equal(CommandResult.NothingToDo, colony.GatherWithFounder(colony.Wreck.Id));
    }

    [Fact]
    public void Once_told_a_few_hands_take_the_planks_to_the_store()
    {
        var colony = Landed();
        Assert.Equal(CommandResult.Ok, colony.BreakWreck());
        var most = 0;
        for (var i = 0; i < 4 * GameTime.MinutesPerDay && colony.WreckRecord.GoneAt is null; i++)
        {
            colony.Tick();
            most = Math.Max(most, colony.People.Count(p => p.Order is { Kind: OrderKind.Gather } order && order.TargetId == colony.Wreck!.Id));
        }

        Assert.NotNull(colony.WreckRecord.GoneAt);
        Assert.InRange(most, 1, TestGame.Rules.Vow.WreckHands);
        Assert.NotEmpty(colony.WreckRecord.Workers);
        Assert.Contains(Story.Lines(colony), l => l.Note == StoryNote.WreckGone);
        Assert.Equal(CommandResult.InvalidTarget, colony.CanBreakWreck());

        colony.RunMinutes(5 * GameTime.MinutesPerDay);
        Assert.Equal(0, colony.Wreck!.Amount);
    }

    [Fact]
    public void The_leader_can_change_their_mind_and_keep_what_is_left()
    {
        var colony = Landed();
        colony.BreakWreck();
        colony.RunUntil(() => colony.Wreck!.Amount < Planks, 2 * GameTime.MinutesPerDay);
        Assert.Equal(CommandResult.Ok, colony.SpareWreck());
        var left = colony.Wreck!.Amount;
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(left, colony.Wreck.Amount);
    }

    [Fact]
    public void The_vow_offers_only_what_this_story_allows()
    {
        var colony = Due();
        Assert.Equal([VowKind.Forest, VowKind.Wreck, VowKind.Table], colony.VowOptions);
        Assert.Equal(CommandResult.InvalidTarget, colony.MakeVow(VowKind.OpenDoor));
        Assert.True(colony.IsVowDue);
    }

    [Fact]
    public void The_vow_is_carved_near_what_it_speaks_of_and_people_react()
    {
        var colony = Due();
        var before = colony.People.Where(p => !p.IsFounder).ToDictionary(p => p.Id, p => p.Trust);
        Assert.Equal(CommandResult.Ok, colony.MakeVow(VowKind.Wreck));

        var vow = colony.Vow!;
        Assert.InRange(vow.Place.DistanceTo(colony.Wreck!.Position), 1, 2);
        Assert.Equal(CommandResult.InvalidPlace, colony.CanPlace(BuildingKind.Torch, vow.Place));
        Assert.All(colony.People.Where(p => !p.IsFounder), p => Assert.True(p.Trust > before[p.Id]));
        Assert.Contains(Story.Lines(colony), l => l.Note == StoryNote.VowMade);
        Assert.Contains(Story.Chapters(colony), c => c.Kind == ChapterKind.Legacy);
    }

    [Fact]
    public void Not_yet_leaves_the_talk_for_another_night()
    {
        var colony = Due();
        var today = colony.Time.Day;
        colony.MakeVow(null);
        colony.RunUntil(() => colony.IsVowDue || colony.PendingDilemma is not null, 8 * GameTime.MinutesPerDay);
        Assert.Null(colony.Vow);
        Assert.True(colony.Time.Day >= today + TestGame.Rules.Vow.DaysAfterNo || colony.PendingDilemma is not null);
    }

    [Fact]
    public void Taking_the_planks_breaks_the_word_and_costs_trust()
    {
        var colony = Due();
        colony.MakeVow(VowKind.Wreck);
        var ana = colony.People.First(p => p.Name == "Ana");
        var before = ana.Trust;
        Assert.Equal(CommandResult.Ok, colony.BreakWreck());
        Assert.Equal(VowState.Broken, colony.Vow!.State);
        Assert.Equal(before - TestGame.Rules.Vow.BrokenTrustOfTouched, ana.Trust);
    }

    [Theory]
    [InlineData(DilemmaChoice.Refuse, VowState.Broken)]
    [InlineData(DilemmaChoice.Welcome, VowState.Standing)]
    public void An_open_door_is_kept_or_broken_when_someone_knocks(DilemmaChoice choice, VowState expected)
    {
        var colony = CommunityTests.Start(day: 16, change: s => s with
        {
            PendingDilemma = DilemmaKind.Castaways,
            Decisions = [.. s.Decisions.Where(d => d.Dilemma != DilemmaKind.Castaways)],
            Vow = new Vow(VowKind.OpenDoor, 0, 1, new GridPosition(14, 33)),
        });
        Assert.Equal(CommandResult.Ok, colony.Decide(choice));
        Assert.Equal(expected, colony.Vow!.State);
    }

    [Fact]
    public void The_vow_and_the_wreck_go_on_the_same_after_a_save()
    {
        var colony = Due();
        colony.MakeVow(VowKind.Table);
        colony.BreakWreck();
        colony.RunMinutes(600);
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
        Assert.Equal(colony.Vow, loaded.Vow);
        colony.RunMinutes(GameTime.MinutesPerDay);
        loaded.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void Games_from_before_the_wreck_keep_their_whole_boat()
    {
        var save = new SaveFile(Path.Combine(AppContext.BaseDirectory, "OldSaves", "0.31-dia-14.json")).Open();
        var colony = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, save.Game, TestGame.Scenario);
        Assert.Null(colony.Wreck);
        Assert.Equal(CommandResult.InvalidTarget, colony.BreakWreck());
        Assert.DoesNotContain(VowKind.Wreck, colony.VowOptions);
    }

    private static Colony Landed()
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Landing, 7);
        colony.WalkAndCamp(TestGame.Landing.Camp);
        return colony;
    }

    /// <summary>A primeira noite calma em que a vila fala do que deixar.</summary>
    private static Colony Due()
    {
        var colony = CommunityTests.Start(day: 14 + TestGame.Rules.Vow.DaysSettled, change: s => s with
        {
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Wood] = 100, [ResourceKind.Food] = 100, [ResourceKind.Water] = 100 },
            Nodes = [.. s.Nodes.Select(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(s.Camp) < 5 ? n with { Amount = 0 } : n)],
        });
        colony.RunUntil(() => colony.IsVowDue, 2 * GameTime.MinutesPerDay);
        Assert.True(colony.IsVowDue);
        return colony;
    }
}
