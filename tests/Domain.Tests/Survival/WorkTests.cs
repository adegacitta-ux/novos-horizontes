using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

public class WorkTests
{
    [Fact]
    public void Founder_walks_gathers_and_delivers_to_the_stock()
    {
        var colony = TestGame.Start();
        var bush = colony.Nodes.First(n => n.Kind == NodeKind.BerryBush);
        var food = colony.Stock[ResourceKind.Food];

        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(bush.Id));
        colony.RunUntil(() => colony.Stock[ResourceKind.Food] > food);

        Assert.Equal(food + TestGame.Rules.CarryCapacity, colony.Stock[ResourceKind.Food]);
        Assert.Equal(TestGame.Rules.Nodes[NodeKind.BerryBush].Capacity - TestGame.Rules.CarryCapacity, bush.Amount);
    }

    [Fact]
    public void Exhausted_source_ends_the_order_and_grows_back()
    {
        var colony = TestGame.Start();
        var tree = colony.Nodes.First(n => n.Kind == NodeKind.Tree);
        colony.GatherWithFounder(tree.Id);

        colony.RunUntil(() => colony.Founder.Order is null);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.NodeDepleted, Node: NodeKind.Tree });
        Assert.Equal(TestGame.Rules.Nodes[NodeKind.Tree].Capacity, colony.Stock[ResourceKind.Wood]);
    }

    [Fact]
    public void Full_storage_stops_the_work_without_losing_the_cargo()
    {
        var colony = TestGame.StartWithWood(wood: 38);
        var tree = colony.Nodes.First(n => n.Kind == NodeKind.Tree);
        colony.GatherWithFounder(tree.Id);

        colony.RunUntil(() => colony.Founder.Order is null);

        Assert.Equal(colony.StorageCapacity, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(new Cargo(ResourceKind.Wood, 3), colony.Founder.Cargo);
        Assert.Contains(colony.GetAlerts(), a => a.Kind == AlertKind.StorageFull);
    }

    [Fact]
    public void Steering_moves_the_founder_and_never_enters_water()
    {
        var colony = TestGame.Start();
        colony.SteerFounder(1, 0);
        colony.RunMinutes(200);
        var shore = colony.Founder.Position;
        Assert.True(shore.X > colony.Camp.X);
        Assert.False(Pathfinder.IsWalkable(colony.Map, shore with { X = shore.X + 1 }));

        colony.SteerFounder(0, 0);
        colony.RunMinutes(10);
        Assert.Equal(shore, colony.Founder.Position);
    }

    [Fact]
    public void Building_costs_wood_takes_work_and_can_be_demolished()
    {
        var colony = TestGame.StartWithWood(30);
        var cell = new GridPosition(19, 21);
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Storehouse, cell));
        Assert.Equal(10, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(CommandResult.InvalidPlace, colony.Place(BuildingKind.Shelter, cell));

        var building = colony.Buildings[0];
        var capacity = colony.StorageCapacity;
        colony.Assign(2, Assignment.Build);
        colony.Assign(3, Assignment.Build);
        colony.RunUntil(() => building.IsComplete);
        Assert.Equal(
            capacity + TestGame.Rules.Buildings[BuildingKind.Storehouse].StorageBonus, colony.StorageCapacity);

        Assert.Equal(CommandResult.Ok, colony.Demolish(building.Id));
        Assert.Equal(20, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(capacity, colony.StorageCapacity);
    }

    [Fact]
    public void Building_is_refused_when_locked_unaffordable_or_misplaced()
    {
        Assert.Equal(
            CommandResult.NotAvailableYet, TestGame.Start().Place(BuildingKind.Shelter, new(19, 21)));

        var poor = TestGame.StartWithWood(5);
        Assert.Equal(CommandResult.NotEnoughWood, poor.Place(BuildingKind.Shelter, new(19, 21)));
        Assert.Equal(CommandResult.InvalidPlace, poor.Place(BuildingKind.Shelter, new(0, 0)));
        Assert.Equal(CommandResult.InvalidPlace, poor.Place(BuildingKind.Shelter, new(-1, 5)));
        Assert.Equal(CommandResult.InvalidPlace, poor.Place(BuildingKind.Shelter, poor.Camp));
        Assert.Empty(poor.Buildings);
    }

    [Fact]
    public void Demolishing_a_site_returns_the_full_cost()
    {
        var colony = TestGame.StartWithWood(30);
        colony.Place(BuildingKind.Shelter, new(19, 21));
        colony.UseBuildingWithFounder(colony.Buildings[0].Id);

        colony.Demolish(colony.Buildings[0].Id);

        Assert.Equal(30, colony.Stock[ResourceKind.Wood]);
        Assert.Null(colony.Founder.Order);
    }
}
