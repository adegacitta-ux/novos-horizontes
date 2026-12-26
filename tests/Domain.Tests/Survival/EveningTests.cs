using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class EveningTests
{
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Clara = 4;

    private static EveningRule Rule => TestGame.Rules.Evening;

    [Fact]
    public void The_group_stops_early_sits_together_and_eats()
    {
        // Com fome para uma porção, mas ainda longe da hora em que cada um comeria sozinho.
        var colony = OnDay(3, change: s => s with
        {
            People = [.. s.People.Select(p => p with { Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Food] = new Need(7300, 0) } })],
        });
        colony.RunUntilTime(3, Rule.StartHour);
        Assert.True(colony.IsEvening);

        colony.RunUntil(() => colony.People.All(colony.IsAtLeisure), 110);
        Assert.All(colony.People, p => Assert.Null(p.Order));

        var ate = new HashSet<int>();
        while (!colony.IsNight)
        {
            colony.Tick();
            ate.UnionWith(colony.People.Where(p => p.Refreshing is { Need: NeedKind.Food }).Select(p => p.Id));
        }

        Assert.Equal(colony.People.Count, ate.Count);
    }

    [Theory]
    [InlineData(ResourceKind.Water, Goal.Water)]
    [InlineData(ResourceKind.Food, Goal.Food)]
    [InlineData(ResourceKind.Wood, Goal.Wood)]
    public void Only_running_out_of_water_food_or_firewood_cancels_the_evening(ResourceKind missing, Goal expected)
    {
        var colony = OnDay(7, missing);
        colony.RunUntil(() => colony.Time.Hour == Rule.StartHour, 60);
        Assert.Equal(expected, colony.EveningShortage);
        Assert.False(colony.IsEvening);

        // Repor o estoque no meio da tarde não faz ninguém largar o que começou.
        colony.RunMinutes(30);
        Assert.False(colony.IsEvening);
    }

    [Fact]
    public void Each_one_goes_to_bed_at_a_different_time_and_nobody_stays_alone()
    {
        var colony = OnDay(3);
        colony.RunUntilTime(3, TestGame.Rules.NightStartHour);
        var bedtimes = new Dictionary<int, int>();
        while (colony.Time.Hour < 23)
        {
            colony.Tick();
            Assert.NotEqual(1, colony.People.Count(colony.IsUpLate));
            foreach (var person in colony.People.Where(p => p.Order?.Kind == OrderKind.Rest))
            {
                bedtimes.TryAdd(person.Id, (int)colony.Time.TotalMinutes);
            }
        }

        Assert.Equal(colony.People.Count, bedtimes.Count);
        Assert.True(bedtimes.Values.Distinct().Count() >= 3);
        Assert.True(bedtimes.Values.Min() > bedtimes.Values.Max() - 180);
    }

    [Fact]
    public void The_tired_go_first_and_friends_keep_each_other_up()
    {
        Assert.True(MinutesUp(energy: 3500, areFriends: false) < MinutesUp(energy: GameRules.Full, areFriends: false));
        Assert.True(MinutesUp(energy: GameRules.Full, areFriends: false) < MinutesUp(energy: GameRules.Full, areFriends: true));
    }

    [Fact]
    public void Clara_puts_the_tools_away_before_sitting_and_Bento_checks_the_tents_before_sleeping()
    {
        var colony = OnDay(3);
        var shown = new List<(int Person, GestureKind Kind, GridPosition Cell, int Hour)>();
        while (colony.Time.Hour < 23)
        {
            colony.Tick();
            foreach (var person in colony.People)
            {
                if (person.Gesture is { } gesture && !shown.Exists(s => s.Person == person.Id && s.Cell == gesture.Cell))
                {
                    shown.Add((person.Id, gesture.Kind, gesture.Cell, colony.Time.Hour));
                }
            }
        }

        Assert.Single(shown, s => s is { Person: Clara, Kind: GestureKind.Tools, Hour: 18 or 19 });
        var tents = shown.Where(s => s.Kind == GestureKind.Tents).ToList();
        Assert.Equal(Rule.TentsToCheck, tents.Count);
        Assert.All(tents, t => Assert.Equal(Bento, t.Person));
        Assert.DoesNotContain(tents, t => colony.BuildingAt(t.Cell)?.OwnerId == Bento);
        Assert.Equal(OrderKind.Rest, colony.People[Bento - 1].Order?.Kind);
    }

    [Fact]
    public void Ana_stops_once_a_day_before_a_stump_and_goes_on_with_her_work()
    {
        var colony = OnDay(3, ResourceKind.Wood, 8, change: s => s with { Nodes = [.. s.Nodes.Select(n => n.Kind == NodeKind.Tree ? n with { Amount = n.Id % 2 == 0 ? 0 : n.Amount } : n)] });
        Assert.Equal(CommandResult.Ok, colony.Assign(Ana, Assignment.Wood));
        var ana = colony.People[Ana - 1];
        colony.RunUntil(() => ana.Gesture is not null, 600);
        Assert.Equal((GestureKind.Stumps, 0), (ana.Gesture!.Value.Kind, colony.NodeAt(ana.Gesture.Value.Cell)!.Amount));
        Assert.Equal(OrderKind.Gather, ana.Order?.Kind);

        colony.RunMinutes(Rule.GestureMinutes[GestureKind.Stumps] + 1);
        Assert.Null(ana.Gesture);
        while (colony.Time.Hour < Rule.StartHour)
        {
            colony.Tick();
            Assert.Null(ana.Gesture);
        }
    }

    [Theory]
    [InlineData(18, 10)]
    [InlineData(20, 30)]
    [InlineData(21, 10)]
    public void A_save_from_the_evening_goes_on_the_same_way(int hour, int minute)
    {
        var colony = OnDay(3);
        colony.RunUntil(() => colony.Time.Hour == hour && colony.Time.Minute == minute, 400);
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
        colony.RunMinutes(GameTime.MinutesPerDay);
        loaded.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    /// <summary>Minutos que Ana e Clara ficam de conversa depois de escurecer, com os outros já deitados.</summary>
    private static int MinutesUp(int energy, bool areFriends)
    {
        var colony = OnDay(3);
        colony.RunUntilTime(3, TestGame.Rules.NightStartHour);
        var saved = colony.ToSnapshot();
        var tents = saved.Buildings.Where(b => b.Kind == BuildingKind.Tent).ToDictionary(b => b.OwnerId!.Value, b => b.Position);
        colony = Colony.FromSnapshot(colony.Rules, colony.Map, saved with
        {
            People =
            [
                .. saved.People.Select(p => p with
                {
                    Energy = energy,
                    Order = null,
                    StepTarget = null,
                    Gesture = null,
                    Position = p.Id is Ana ? new GridPosition(saved.Camp.X + 1, saved.Camp.Y) : p.Id is Clara ? new GridPosition(saved.Camp.X - 1, saved.Camp.Y) : tents[p.Id],
                }),
            ],
            Bonds = areFriends ? [new Bond(Ana, Clara, 5000, BondKind.Friends)] : [],
        }, TestGame.Scenario);
        var minutes = 0;
        while (colony.IsUpLate(colony.People[Ana - 1]))
        {
            colony.Tick();
            minutes++;
        }

        return minutes;
    }

    /// <summary>Acampamento com barraca para todos e estoque cheio; <paramref name="missing"/> é o que falta.</summary>
    private static Colony OnDay(int day, ResourceKind? missing = null, int? hour = null, Func<ColonySnapshot, ColonySnapshot>? change = null)
    {
        var start = TestGame.Start().ToSnapshot();
        var stock = start.Stock.ToDictionary(s => s.Key, s => s.Key == missing ? 0 : s.Key == ResourceKind.Hide ? 0 : 40);
        var saved = start with
        {
            Minute = ((day - 1L) * GameTime.MinutesPerDay) + ((hour ?? (Rule.StartHour - 1)) * 60) + 50,
            Stock = stock,
            Buildings = [.. start.People.Select((p, i) => new BuildingSnapshot(
                i + 1, BuildingKind.Tent, new GridPosition(start.Camp.X - 3 + (2 * i), start.Camp.Y - 3), 480, true) { OwnerId = p.Id })],
            NextBuildingId = start.People.Count + 1,
        };
        return Colony.FromSnapshot(TestGame.Rules, TestGame.Map, change?.Invoke(saved) ?? saved, TestGame.Scenario);
    }
}
