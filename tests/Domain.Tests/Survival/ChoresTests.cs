using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using static NovosHorizontes.Domain.Tests.Survival.VillageTests;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O serviço que ninguém quer: limpar, carregar pedra e vigiar à noite. Pesa sobre quem faz sempre, e a vila escolhe como dividir.</summary>
public class ChoresTests
{
    private const int People = 10;

    private static readonly ChoreRule Rule = TestGame.Rules.Chores;
    private static readonly int Day = Rule.StartDay;

    [Fact]
    public void It_waits_for_its_day_and_for_a_village()
    {
        var early = Ready(People, Day - 1);
        early.RunUntilTime(Day - 1, 22);
        Assert.False(early.AreChoresKnown);
        Assert.Empty(early.Litter);
        Assert.Equal(CommandResult.NotAvailableYet, early.ShareChores(ChoreShare.Turns));
        Assert.Equal(CommandResult.NotAvailableYet, early.KeepWatch(false));
        Assert.Null(early.Watcher);

        var few = Ready(Rule.MinPeople - 1, Day);
        few.RunUntilTime(Day, 12);
        Assert.False(few.AreChoresKnown);

        var colony = Ready(People, Day);
        colony.RunUntilTime(Day + 1, 12);
        Assert.True(colony.AreChoresKnown);
        Assert.Single(colony.Events, e => e.Kind == EventKind.ChoresLearned);
    }

    [Fact]
    public void Litter_falls_little_by_little_where_people_live_and_can_be_reached()
    {
        var colony = Known(s => s);
        colony.SetPriority(Goal.Cleaning, PriorityLevel.Stopped);
        var counts = new List<int>();
        foreach (var hour in new[] { 11, 15, 19, 23 })
        {
            colony.RunUntilTime(Day, hour);
            colony.RunMinutes(1);
            counts.Add(colony.Litter.Count);
        }

        Assert.Equal((People + Rule.PeoplePerLitter - 1) / Rule.PeoplePerLitter, counts[^1]);
        Assert.True(counts[0] < counts[^1], string.Join(" ", counts));
        Assert.All(colony.Litter, l =>
        {
            Assert.Null(colony.BuildingAt(l.Cell));
            Assert.Null(colony.NodeAt(l.Cell));
            Assert.NotNull(Pathfinder.Find(colony.Map, colony.Camp, c => c == l.Cell));
        });
    }

    [Fact]
    public void Someone_sweeps_it_and_a_stopped_broom_leaves_the_village_dirty()
    {
        var swept = Known(Dirty);
        Assert.True(swept.IsVillageDirty);
        Assert.Contains(swept.GetAlerts(), a => a.Kind == AlertKind.VillageDirty);
        swept.RunUntilTime(Day, 17);
        Assert.False(swept.IsVillageDirty);
        Assert.Contains(swept.People, p => swept.WorstChoreOf(p) == ChoreKind.Cleaning);

        var left = Known(Dirty);
        left.SetPriority(Goal.Cleaning, PriorityLevel.Stopped);
        left.RunUntilTime(Day, 17);
        Assert.True(left.IsVillageDirty);
        Assert.Equal(ShortageCause.Stopped, left.GetAlerts().Single(a => a.Kind == AlertKind.VillageDirty).Cause);
        Assert.Contains(left.People.Where(p => !p.IsFounder), p => left.MoodFactorsOf(p).Any(f => f.Cause == MoodCause.DirtyVillage));
    }

    [Fact]
    public void Who_always_does_it_complains_once_in_the_news_and_is_heard()
    {
        var colony = Known(s => Burdened(s, Rule.ResentFrom * 4));
        colony.RunUntilTime(Day + 1, 8);
        var person = colony.People[1];
        Assert.Equal(ChoreKind.Cleaning, person.Resents);
        Assert.Contains(colony.MoodFactorsOf(person), f => f.Cause == MoodCause.AlwaysBadWork);
        Assert.All(colony.People.Skip(2), p => Assert.Null(p.Resents));
        colony.RunUntilTime(Day + 2, 8);
        var told = Assert.Single(colony.Events, e => e.Kind == EventKind.ChoreComplaint);
        Assert.Equal((person.Id, ChoreKind.Cleaning), (told.PersonId, told.Chore));
    }

    [Fact]
    public void The_same_burden_on_everyone_is_nobodys_complaint()
    {
        var colony = Known(s => s with { People = [.. s.People.Select(p => p with { Chores = Load(Rule.ResentFrom * 4) })] });
        colony.RunUntilTime(Day + 1, 8);
        Assert.All(colony.People, p => Assert.Null(p.Resents));
    }

    [Fact]
    public void By_turns_who_did_more_steps_back_until_the_others_catch_up()
    {
        var colony = Known(s => Burdened(Dirty(s), Rule.ResentFrom * 4));
        Assert.Equal(CommandResult.Ok, colony.ShareChores(ChoreShare.Turns));
        var before = colony.ChoreMinutesOf(colony.People[1]);
        colony.RunUntilTime(Day, 17);
        Assert.Equal(before, colony.ChoreMinutesOf(colony.People[1]));
        Assert.Contains(colony.People.Skip(2), p => colony.ChoreMinutesOf(p) > 0);
    }

    [Fact]
    public void The_reward_costs_food_and_ends_the_complaint_only_while_there_is_food()
    {
        foreach (var hasFood in new[] { true, false })
        {
            var colony = Known(s => Burdened(s, Rule.ResentFrom * 4) with { Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Food && !hasFood ? 0 : 400) });
            colony.ShareChores(ChoreShare.Reward);
            colony.SetPriority(Goal.Food, PriorityLevel.Stopped);
            colony.RunUntilTime(Day + 1, 7);
            Assert.Equal(hasFood, colony.People[1].RewardedDay == Day + 1);
            Assert.Equal(hasFood, colony.People[1].Resents is null);
        }
    }

    [Fact]
    public void The_watcher_stays_by_the_fire_awake_and_sleeps_in_the_morning()
    {
        var colony = Known(s => s);
        colony.RunUntilTime(Day, 23);
        var watcher = colony.Watcher;
        Assert.NotNull(watcher);
        Assert.False(watcher.IsFounder);
        Assert.True(watcher.Position.DistanceTo(colony.Camp) <= 1);
        Assert.NotEqual(OrderKind.Rest, watcher.Order?.Kind);
        Assert.Equal(Rule.WatchMinutes, colony.ToSnapshot().People.Single(p => p.Id == watcher.Id).Chores![ChoreKind.Watch]);
        colony.RunUntilTime(Day + 1, 9);
        Assert.Null(colony.Watcher);
        Assert.True(colony.IsSleepingAfterWatch(watcher));
        Assert.Equal(OrderKind.Rest, watcher.Order?.Kind);
        Assert.Contains(colony.People, p => p != watcher && colony.MoodFactorsOf(p).Any(f => f.Cause == MoodCause.SafeNight));
        colony.RunUntilTime(Day + 1, 12);
        Assert.False(colony.IsSleepingAfterWatch(watcher));
    }

    [Theory]
    [InlineData(ChoreShare.Volunteers, 1)]
    [InlineData(ChoreShare.Turns, 3)]
    public void The_strongest_always_watches_unless_there_are_turns(ChoreShare share, int expected)
    {
        var colony = Known(s => s);
        colony.ShareChores(share);
        var seen = new HashSet<int>();
        for (var night = 0; night < 3; night++)
        {
            colony.RunUntilTime(Day + night, 22);
            seen.Add(colony.Watcher!.Id);
        }

        Assert.Equal(expected, seen.Count);
    }

    [Fact]
    public void Nobody_watches_when_the_village_dispenses_with_it()
    {
        var colony = Known(s => s);
        Assert.Equal(CommandResult.Ok, colony.KeepWatch(false));
        colony.RunUntilTime(Day, 23);
        Assert.Null(colony.Watcher);
        Assert.All(colony.ToSnapshot().People, p => Assert.False(p.Chores?.ContainsKey(ChoreKind.Watch) ?? false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_watcher_drives_the_wolves_from_the_pen(bool keeps)
    {
        var colony = Known(s => s);
        colony.KeepWatch(keeps);
        colony.RunUntilTime(Day, 23);
        var s = colony.ToSnapshot();
        var pen = TestGame.Map.Positions().Where(c => c.DistanceTo(s.Camp) is > 6 and <= 12 && Pathfinder.IsWalkable(TestGame.Map, c) && s.Buildings.All(b => b.Position.DistanceTo(c) > 2) && s.Nodes.All(n => n.Position.DistanceTo(c) > 1))
            .OrderBy(c => c.DistanceTo(s.Camp)).First();
        colony = Colony.FromSnapshot(colony.Rules, colony.Map, s with
        {
            Buildings = [.. s.Buildings, new BuildingSnapshot(500, BuildingKind.PigPen, pen, 9999, true, null)],
            NextBuildingId = 501,
            Animals =
            [
                .. s.Animals!.Where(a => a.Kind != AnimalKind.Wolf), new AnimalSnapshot(900, AnimalKind.Boar, pen, pen, PenId: 500),
                new AnimalSnapshot(901, AnimalKind.Wolf, pen, new GridPosition(pen.X + 1, pen.Y)),
            ],
        }, TestGame.Scenario);
        colony.RunMinutes(30);
        Assert.Equal(keeps, colony.Events.Any(e => e.Kind == EventKind.WatchDroveWolves));
        Assert.True(!keeps || colony.Animals.Any(a => a.Id == 900));
    }

    [Fact]
    public void It_survives_saving()
    {
        var colony = Known(s => Burdened(Dirty(s), Rule.ResentFrom * 4));
        colony.ShareChores(ChoreShare.Reward);
        colony.RunUntilTime(Day, 22);
        var copy = Reload(colony);
        Assert.Equal((colony.Watcher!.Id, ChoreShare.Reward, true), (copy.Watcher!.Id, copy.ChoreShare, copy.KeepsWatch));
        foreach (var game in new[] { colony, copy })
        {
            game.RunMinutes(GameTime.MinutesPerDay);
        }

        Assert.Equal(colony.Litter, copy.Litter);
        Assert.Equal(colony.People.Select(Text), copy.People.Select(Text));

        string Text(Person p) => $"{colony.ChoreMinutesOf(p)} {p.Resents} {p.RewardedDay} {p.Position} {p.Health}";
    }

    private static Dictionary<ChoreKind, int> Load(int minutes) => new() { [ChoreKind.Cleaning] = minutes };

    private static ColonySnapshot Burdened(ColonySnapshot s, int minutes) =>
        s with { People = [.. s.People.Select((p, i) => i == 1 ? p with { Chores = Load(minutes), ChoresToday = Rule.RewardFrom } : p)] };

    /// <summary>Um monte por pessoa, em volta do fogo.</summary>
    private static ColonySnapshot Dirty(ColonySnapshot s)
    {
        var cells = TestGame.Map.Positions().Where(c => c != s.Camp && Pathfinder.IsWalkable(TestGame.Map, c) && s.Buildings.All(b => b.Position != c) && s.Nodes.All(n => n.Position != c))
            .OrderBy(c => c.DistanceTo(s.Camp)).Take(People);
        return s with { Chores = s.Chores! with { Litter = [.. cells.Select(c => new Litter(c))] } };
    }

    /// <summary>Uma vila que já passou pelo que vem antes.</summary>
    private static Colony Ready(int people, int day) => Village(people, day, s => s with { RiskDay = 1, LearningDay = 1 });

    private static Colony Known(Func<ColonySnapshot, ColonySnapshot> change)
    {
        var s = Ready(People, Day).ToSnapshot() with { Chores = new ChoresSnapshot(1, ChoreShare.Volunteers, true, [], 0, 0, null, 0) };
        return Colony.FromSnapshot(TestGame.Rules, TestGame.Map, change(s), TestGame.Scenario);
    }
}
