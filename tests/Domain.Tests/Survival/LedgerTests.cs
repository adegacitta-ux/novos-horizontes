using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

public class LedgerTests
{
    private const int Day = 40;

    private static LedgerRule Rule => TestGame.Rules.Ledger;

    [Fact]
    public void Every_change_in_the_stock_is_explained()
    {
        var colony = Start(s => s with { Stock = Stock(food: 90, wood: 60, stone: 30) });
        var before = new Dictionary<ResourceKind, int>(colony.Stock);
        for (var minute = 0; minute < 4 * GameTime.MinutesPerDay; minute++)
        {
            colony.Tick();
            if (colony.Time.Minute == 0)
            {
                foreach (var resource in Enum.GetValues<ResourceKind>())
                {
                    var flows = colony.FlowsOf(resource, Rule.KeepDays);
                    var net = flows.Sum(f => Colony.IsIncome(f.Flow) ? f.Amount : -f.Amount);
                    Assert.Equal(colony.Stock[resource] - before[resource], net);
                }
            }
        }

        Assert.Contains(colony.FlowsOf(ResourceKind.Water, Rule.KeepDays), f => f.Flow == StockFlow.Consumed);
        Assert.Contains(colony.FlowsOf(ResourceKind.Water, Rule.KeepDays), f => f.Flow == StockFlow.Gathered);
        Assert.Contains(colony.FlowsOf(ResourceKind.Wood, Rule.KeepDays), f => f.Flow == StockFlow.Campfire);
    }

    [Fact]
    public void Building_and_demolishing_are_noted()
    {
        var colony = TestGame.StartWithWood();
        var cell = TestGame.Map.Positions().First(p => colony.CanPlace(BuildingKind.Storehouse, p) == CommandResult.Ok);
        colony.Place(BuildingKind.Storehouse, cell);
        colony.Demolish(colony.Buildings[^1].Id);

        var cost = colony.Rules.Buildings[BuildingKind.Storehouse].WoodCost;
        Assert.Equal([(StockFlow.Salvaged, cost), (StockFlow.Construction, cost)], colony.FlowsOf(ResourceKind.Wood, 1));
        Assert.Equal(new StockBalance(cost, cost), colony.BalanceOn(ResourceKind.Wood, 1));
    }

    [Fact]
    public void Averages_use_only_whole_days_and_say_when_the_stock_ends()
    {
        var colony = Start(s => s with
        {
            Stock = Stock(food: 30),
            LedgerSince = Day - 3,
            Ledger =
            [
                new LedgerEntry(Day - 3, ResourceKind.Food, StockFlow.Consumed, 500),
                new LedgerEntry(Day - 2, ResourceKind.Food, StockFlow.Consumed, 14),
                new LedgerEntry(Day - 1, ResourceKind.Food, StockFlow.AnimalFeed, 10),
                new LedgerEntry(Day - 1, ResourceKind.Food, StockFlow.Fished, 4),
            ],
        });

        Assert.Equal(2, colony.AveragedDays);
        Assert.Equal(new StockBalance(4, 24), colony.RecentBalance(ResourceKind.Food));
        Assert.Equal(3, colony.DaysUntilEmpty(ResourceKind.Food));
        Assert.Null(colony.DaysUntilEmpty(ResourceKind.Wood));
        Assert.Equal((StockFlow.AnimalFeed, 41), colony.NotableSpending(ResourceKind.Food));
        Assert.False(colony.IsWholeDay(Day - 3));
        Assert.True(colony.IsWholeDay(Day - 1));
    }

    [Fact]
    public void Old_days_are_forgotten_and_a_save_keeps_the_rest()
    {
        var colony = Start(s => s with
        {
            LedgerSince = 1,
            Ledger =
            [
                new LedgerEntry(Day + 1 - Rule.KeepDays, ResourceKind.Stone, StockFlow.Tools, 3),
                new LedgerEntry(Day + 2 - Rule.KeepDays, ResourceKind.Stone, StockFlow.Tools, 5),
            ],
        });
        colony.RunUntil(() => colony.Time.Day == Day + 1, 2 * GameTime.MinutesPerDay);

        var saved = colony.ToSnapshot().Ledger;
        Assert.DoesNotContain(saved, e => e.Day == Day + 1 - Rule.KeepDays);
        Assert.Contains(saved, e => e == new LedgerEntry(Day + 2 - Rule.KeepDays, ResourceKind.Stone, StockFlow.Tools, 5));
        Assert.Equal(saved.OrderBy(e => (e.Day, e.Resource, e.Flow)), colony.Reload().ToSnapshot().Ledger.OrderBy(e => (e.Day, e.Resource, e.Flow)));
    }

    [Fact]
    public void An_older_save_starts_counting_on_the_day_it_is_opened()
    {
        var colony = Start(s => s with { Ledger = [], LedgerSince = 0 });

        Assert.True(colony.IsLedgerKnown);
        Assert.Equal(0, colony.AveragedDays);
        Assert.Null(colony.DaysUntilEmpty(ResourceKind.Food));
        Assert.Equal(Day, colony.ToSnapshot().LedgerSince);
    }

    [Fact]
    public void The_accounts_are_presented_once_on_their_day()
    {
        var colony = CommunityTests.Start(Rule.StartDay - 1, s => s);
        Assert.False(colony.IsLedgerKnown);
        Assert.Equal(CommandResult.NotAvailableYet, colony.SaveFor(BuildingKind.Benches));
        colony.RunUntilTime(Rule.StartDay, 9);

        Assert.True(colony.IsLedgerKnown);
        Assert.Single(colony.Events, e => e.Kind == EventKind.LedgerLearned);
    }

    [Fact]
    public void Saving_for_a_work_makes_the_group_gather_more_and_tells_when_it_is_enough()
    {
        var colony = Start(s => s with { Stock = Stock(food: 90, wood: 34, stone: 20), IsLivestockKnown = true });
        var before = colony.TargetOf(Goal.Wood);
        Assert.Equal(CommandResult.Ok, colony.SaveFor(BuildingKind.PigPen));

        var cost = colony.Rules.Buildings[BuildingKind.PigPen].WoodCost;
        Assert.Equal(Math.Min(before + cost, colony.StorageCapacity), colony.TargetOf(Goal.Wood));
        Assert.False(colony.AreSavingsReady);
        colony = colony.Reload();
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.SavingsReady), 3 * GameTime.MinutesPerDay);

        Assert.Equal(BuildingKind.PigPen, colony.SavingFor);
        var cell = TestGame.Map.Positions().First(p => colony.CanPlace(BuildingKind.PigPen, p) == CommandResult.Ok);
        colony.Place(BuildingKind.PigPen, cell);
        Assert.Null(colony.SavingFor);
        Assert.Single(colony.Events, e => e.Kind == EventKind.SavingsReady);
    }

    [Fact]
    public void What_is_saved_does_not_go_into_the_tents()
    {
        var free = Start(s => s with { Stock = Stock(food: 90, wood: 60, stone: 30), IsLivestockKnown = true });
        var saving = free.Reload();
        Assert.Equal(CommandResult.Ok, saving.SaveFor(BuildingKind.PigPen));
        foreach (var colony in new[] { free, saving })
        {
            colony.RunMinutes(3 * GameTime.MinutesPerDay);
        }

        int SpentOnHomes(Colony colony) => colony.FlowsOf(ResourceKind.Wood, Rule.KeepDays).Where(f => f.Flow == StockFlow.Homes).Sum(f => f.Amount);
        Assert.True(SpentOnHomes(saving) <= SpentOnHomes(free));
        Assert.True(saving.Stock[ResourceKind.Wood] >= saving.ReservedOf(ResourceKind.Wood));
        Assert.Equal(CommandResult.Ok, saving.SaveFor(null));
        Assert.Equal(0, saving.ReservedOf(ResourceKind.Wood));
    }

    private static Colony Start(Func<ColonySnapshot, ColonySnapshot> change) => CommunityTests.Start(Day, change);

    private static Dictionary<ResourceKind, int> Stock(int food, int wood = 40, int stone = 10) => new()
    {
        [ResourceKind.Water] = 80,
        [ResourceKind.Food] = food,
        [ResourceKind.Wood] = wood,
        [ResourceKind.Stone] = stone,
        [ResourceKind.Hide] = 0,
    };
}
