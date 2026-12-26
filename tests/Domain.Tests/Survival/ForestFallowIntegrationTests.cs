using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

public sealed class ForestFallowIntegrationTests
{
    private const int Day = 40;
    private const int MarketId = 95;

    [Fact]
    public void Settlement_chooses_available_water_work_when_every_forest_is_fallow()
    {
        var colony = SettlementTests.StartSettlement(new()
        {
            [ResourceKind.Water] = 0,
            [ResourceKind.Food] = 40,
            [ResourceKind.Wood] = 0,
            [ResourceKind.Stone] = 40,
        });
        colony = PutEveryForestInFallow(colony);

        colony.RunMinutes(180);

        Assert.True(colony.WorkersOn(Goal.Water) > 0);
        Assert.Equal(0, colony.WorkersOn(Goal.Wood));
        Assert.DoesNotContain(colony.People, person => person.Assignment == Assignment.Wood);
    }

    [Fact]
    public void Settlement_does_not_assign_unavailable_wood_work_when_every_forest_is_fallow()
    {
        var colony = SettlementTests.StartSettlement(new()
        {
            [ResourceKind.Water] = 40,
            [ResourceKind.Food] = 40,
            [ResourceKind.Wood] = 0,
            [ResourceKind.Stone] = 40,
        });
        colony = PutEveryForestInFallow(colony);

        colony.RunMinutes(180);

        Assert.Equal(0, colony.WorkersOn(Goal.Wood));
        Assert.DoesNotContain(colony.People, person => person.Assignment == Assignment.Wood);
        Assert.DoesNotContain(colony.People, person => person.Choice?.Goal == Goal.Wood);
    }

    [Fact]
    public void Market_skips_fallow_wood_and_sells_an_available_food_source()
    {
        var colony = CommunityTests.Start(Day, snapshot => snapshot with
        {
            Buildings =
            [
                .. snapshot.Buildings,
                new BuildingSnapshot(MarketId, BuildingKind.Market, MarketCell(snapshot.Camp), 240, true),
            ],
            NextBuildingId = MarketId + 1,
            Stock = Stock(food: 100, wood: 100),
            Prices = new Dictionary<ResourceKind, int>
            {
                [ResourceKind.Food] = 1,
                [ResourceKind.Wood] = 6,
            },
        });
        colony = PutEveryForestInFallow(colony);
        AssertForestsAreFallow(colony);

        colony.RunUntil(
            () => colony.People.Any(person => person.Order is { ForSale: true, Good: ResourceKind.Food }),
            GameTime.MinutesPerDay);

        Assert.Contains(colony.People, person => person.Order is { ForSale: true, Good: ResourceKind.Food });
        Assert.DoesNotContain(colony.People, person => person.Order is { ForSale: true, Good: ResourceKind.Wood });
    }

    [Fact]
    public void Market_remains_idle_without_a_sellable_source_when_every_forest_is_fallow()
    {
        var colony = CommunityTests.Start(Day, snapshot => snapshot with
        {
            Buildings =
            [
                .. snapshot.Buildings,
                new BuildingSnapshot(MarketId, BuildingKind.Market, MarketCell(snapshot.Camp), 240, true),
            ],
            NextBuildingId = MarketId + 1,
            Stock = Stock(food: 100, wood: 100),
            Nodes =
            [
                .. snapshot.Nodes.Select(node => node.Kind is NodeKind.BerryBush or NodeKind.FishSpot
                    ? node with { Amount = 0, RegrowProgress = 0 }
                    : node),
            ],
        });
        colony = PutEveryForestInFallow(colony);
        AssertForestsAreFallow(colony);

        colony.RunUntilTime(Day, colony.Rules.Market.ClosesHour);

        Assert.Empty(colony.ForSale);
        Assert.DoesNotContain(colony.People, person => person.Order is { ForSale: true });
    }

    private static Colony PutEveryForestInFallow(Colony colony)
    {
        var snapshot = colony.ToSnapshot();
        var fallowUntil = snapshot.Minute + (4 * (long)GameTime.MinutesPerDay);
        var memories = colony.ForestRegions.Select(region => new ForestRegionMemorySnapshot(
            region.Id, [], ForestTrend.Unknown, fallowUntil)).ToArray();
        return Colony.FromSnapshot(
            colony.Rules,
            TestGame.Map,
            snapshot with { ForestMemories = memories },
            TestGame.Scenario);
    }

    private static void AssertForestsAreFallow(Colony colony)
    {
        Assert.NotEmpty(colony.ForestRegions);
        Assert.All(colony.ForestRegions, region => Assert.True(region.IsFallow));
    }

    private static GridPosition MarketCell(GridPosition camp) => new(camp.X + 4, camp.Y + 1);

    private static Dictionary<ResourceKind, int> Stock(int food, int wood) => new()
    {
        [ResourceKind.Water] = 100,
        [ResourceKind.Food] = food,
        [ResourceKind.Wood] = wood,
        [ResourceKind.Stone] = 20,
        [ResourceKind.Hide] = 0,
    };
}
