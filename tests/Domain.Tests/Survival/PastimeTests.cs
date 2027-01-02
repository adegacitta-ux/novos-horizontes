using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class PastimeTests
{
    [Fact]
    public void Free_time_is_spent_on_something_else_besides_sitting()
    {
        var colony = Start();
        var seen = new HashSet<PastimeKind>();
        for (var i = 0; i < 2 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            seen.UnionWith(colony.People.Where(colony.IsEnjoyingPastime).Select(p => p.Order!.Pastime!.Value));
        }

        Assert.Contains(PastimeKind.Home, seen);
        Assert.Contains(PastimeKind.Stroll, seen);
    }

    [Fact]
    public void A_cared_for_tent_costs_wood_and_comforts_its_owner()
    {
        var colony = Start();
        colony.RunUntil(() => colony.Buildings.Any(b => b.Comfort > 0), 6 * GameTime.MinutesPerDay);

        var home = colony.Buildings.First(b => b.Comfort > 0);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.HomeImproved, Amount: 1 } && e.PersonId == home.OwnerId);
        var owner = colony.FindPerson(home.OwnerId!.Value)!;
        Assert.True(owner.IsFounder || colony.MoodFactorsOf(owner).Any(f => f is { Cause: MoodCause.CozyHome, Amount: < 0 }));
    }

    [Fact]
    public void Nobody_decorates_with_the_firewood()
    {
        var colony = Start(wood: 6);
        colony.SetPriority(Goal.Wood, PriorityLevel.Stopped);
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.DoesNotContain(colony.People, p => p.Order?.Pastime == PastimeKind.Home);
        Assert.All(colony.Buildings, b => Assert.Equal(0, b.Comfort));
    }

    [Fact]
    public void Teacher_and_learner_meet_and_the_learner_improves()
    {
        var colony = Start(change: s => s with
        {
            People = [.. s.People.Select(p => p with
            {
                Aptitudes = new Dictionary<SkillKind, int> { [SkillKind.Strength] = p.Id == 2 ? 30 : 0 },
                StrolledDay = 999,
            })],
            Buildings = [.. s.Buildings.Select(b => b with { Comfort = 3 })],
        });
        colony.RunUntil(() => colony.People.Any(p => p.Order?.Pastime == PastimeKind.Learn && colony.IsEnjoyingPastime(p)
            && colony.CompanionOf(p) is { } t && colony.IsEnjoyingPastime(t)), 2 * GameTime.MinutesPerDay);

        var learner = colony.People.First(p => p.Order?.Pastime == PastimeKind.Learn);
        var teacher = colony.CompanionOf(learner)!;
        Assert.Equal((2, learner), (teacher.Id, colony.CompanionOf(teacher)));
        Assert.NotEqual(teacher.Position, learner.Position);
        var before = colony.SkillPercent(learner, SkillKind.Strength);
        colony.RunMinutes(100);
        Assert.True(colony.SkillPercent(learner, SkillKind.Strength) > before);
    }

    [Fact]
    public void Work_comes_first()
    {
        var colony = Start();
        colony.RunUntil(() => colony.People.Any(p => p.Order?.Kind == OrderKind.Pastime), GameTime.MinutesPerDay);
        var empty = Colony.FromSnapshot(colony.Rules, colony.Map, colony.ToSnapshot() with
        {
            Stock = colony.Stock.ToDictionary(s => s.Key, _ => 0),
        }, TestGame.Scenario);

        // Cada um termina a pausa que estiver fazendo e, na próxima decisão, larga o passatempo.
        empty.RunMinutes(30);
        Assert.DoesNotContain(empty.People, p => p.Order?.Kind == OrderKind.Pastime);
    }

    [Fact]
    public void A_planted_stump_grows_faster()
    {
        var plain = WithStump(isPlanted: false);
        var planted = WithStump(isPlanted: true);
        Assert.True(plain.DaysToGrow(Stump(plain)) > 2 * planted.DaysToGrow(Stump(planted)));
        planted.RunMinutes(3000);
        Assert.Equal(TreeStage.Young, Stump(planted).Stage);

        static ResourceNode Stump(Colony colony) => colony.Nodes.First(n => n.Kind == NodeKind.Tree);
    }

    [Fact]
    public void A_paved_trail_lasts_and_is_faster()
    {
        var cell = new GridPosition(TestGame.Scenario.Camp.X, TestGame.Scenario.Camp.Y + 1);
        var colony = Start(day: 28, change: s => s with
        {
            Ground = [new TrailCell(cell, 100, IsTrail: true)],
            People = [.. s.People.Select(p => p with { StrolledDay = 999 })],
        });
        colony.RunUntil(() => colony.IsPaved(cell), 5 * GameTime.MinutesPerDay);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.FirstPaving);

        var later = Colony.FromSnapshot(colony.Rules, colony.Map, colony.ToSnapshot() with
        {
            Ground = [new TrailCell(cell, 0, IsTrail: true, IsPaved: true)],
        }, TestGame.Scenario);
        later.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.True(later.IsPaved(cell));
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(-1, false)]
    public void Only_a_trail_with_the_steps_of_a_street_gets_stones(int above, bool isPaved)
    {
        var cell = new GridPosition(TestGame.Scenario.Camp.X - 3, TestGame.Scenario.Camp.Y - 3);
        var colony = Start(day: 28, change: s => s with
        {
            Ground = [new TrailCell(cell, 150, IsTrail: true, Traffic: (TestGame.Rules.Trails.StreetSteps + above) * 10)],
            People = [.. s.People.Select(p => p with { StrolledDay = 999 })],
        });
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(isPaved, colony.IsPaved(cell));
    }

    [Fact]
    public void Nobody_waits_far_from_the_group_when_the_circle_is_full()
    {
        // Obras fecham os lugares marcados em volta da fogueira.
        var camp = TestGame.Scenario.Camp;
        var id = 100;
        var colony = Start(change: s => s with
        {
            Buildings =
            [
                .. s.Buildings.Select(b => b with { Comfort = 3 }),
                .. from x in Enumerable.Range(-2, 5)
                   from y in Enumerable.Range(-2, 5)
                   where (x, y) != (0, 0)
                   select new BuildingSnapshot(id++, BuildingKind.Torch, new(camp.X + x, camp.Y + y), 60, true),
            ],
            People = [.. s.People.Select(p => p with { StrolledDay = 999, Position = p.IsFounder ? p.Position : new(camp.X + 6, camp.Y) })],
        });
        colony.RunMinutes(120);
        Assert.Contains(colony.People, colony.IsAtLeisure);
        Assert.All(colony.People.Where(p => p is { IsFounder: false, Order: null }), p => Assert.True(p.Position.DistanceTo(camp) <= 4));
    }

    [Fact]
    public void A_saved_pastime_continues_the_same()
    {
        var colony = Start();
        colony.RunUntil(() => colony.People.Any(colony.IsEnjoyingPastime), GameTime.MinutesPerDay);
        var loaded = Colony.FromSnapshot(
            colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        loaded.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    private static Colony WithStump(bool isPlanted) => Start(change: s =>
    {
        var tree = s.Nodes.First(n => n.Kind == NodeKind.Tree).Id;
        return s with
        {
            Nodes = [.. s.Nodes.Select(n => n.Id == tree ? n with { Amount = 0, RegrowProgress = 0, IsPlanted = isPlanted } : n)],
            Minute = s.Minute,
            Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Stopped),
            People = [.. s.People.Select(p => p with { IsTakingTimeOff = !p.IsFounder, Leisure = 0 })],
        };
    });

    private static Colony Start(int day = 15, int wood = 100, Func<ColonySnapshot, ColonySnapshot>? change = null) =>
        CommunityTests.Start(day, s =>
        {
            var ready = s with { Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? wood : r.Value) };
            return change?.Invoke(ready) ?? ready;
        });
}
