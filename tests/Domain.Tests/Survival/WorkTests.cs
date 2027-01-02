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

        // Depois dela, o fundador segue para outra: ver CuttingTests.
        colony.RunUntil(() => colony.Founder.Order?.TargetId != tree.Id);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.NodeDepleted, Node: NodeKind.Tree });
        Assert.Equal(colony.CapacityOf(tree), colony.Stock[ResourceKind.Wood]);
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
    public void Cargo_left_after_storage_fills_can_be_delivered_when_capacity_increases()
    {
        var colony = TestGame.StartWithWood(wood: 38);
        var tree = colony.Nodes.First(n => n.Kind == NodeKind.Tree);
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(tree.Id));
        colony.RunUntil(() => colony.Founder.Order is null);

        Assert.Equal(colony.StorageCapacity, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(new Cargo(ResourceKind.Wood, 3), colony.Founder.Cargo);

        var previousCapacity = colony.StorageCapacity;
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Storehouse, new(20, 18)));
        var storehouse = colony.Buildings.Single(b => b.Kind == BuildingKind.Storehouse);
        colony.Assign(2, Assignment.Build);
        colony.Assign(3, Assignment.Build);
        colony.RunUntil(() => storehouse.IsComplete);

        Assert.True(colony.StorageCapacity > previousCapacity);
        Assert.Equal(CommandResult.Ok, colony.DepositWithFounder());
        colony.RunUntil(() => colony.Founder.Cargo is null);

        Assert.Equal(28, colony.Stock[ResourceKind.Wood]);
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
        Assert.Equal(15, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(CommandResult.InvalidPlace, colony.Place(BuildingKind.Tent, cell));

        var building = colony.Buildings[0];
        var capacity = colony.StorageCapacity;
        colony.Assign(2, Assignment.Build);
        colony.Assign(3, Assignment.Build);
        colony.RunUntil(() => building.IsComplete);
        Assert.Equal(
            capacity + TestGame.Rules.Buildings[BuildingKind.Storehouse].StorageBonus, colony.StorageCapacity);

        Assert.Equal(CommandResult.Ok, colony.Demolish(building.Id));
        Assert.Equal(22, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(capacity, colony.StorageCapacity);
    }

    [Fact]
    public void Building_is_refused_when_locked_unaffordable_or_misplaced()
    {
        Assert.Equal(
            CommandResult.NotAvailableYet, TestGame.Start().Place(BuildingKind.Tent, new(19, 21)));

        var poor = TestGame.StartWithWood(4);
        Assert.Equal(CommandResult.NotEnoughWood, poor.Place(BuildingKind.Tent, new(19, 21)));
        Assert.Equal(CommandResult.InvalidPlace, poor.Place(BuildingKind.Tent, new(0, 0)));
        Assert.Equal(CommandResult.InvalidPlace, poor.Place(BuildingKind.Tent, new(-1, 5)));
        Assert.Equal(CommandResult.InvalidPlace, poor.Place(BuildingKind.Tent, poor.Camp));
        Assert.Empty(poor.Buildings);
    }

    [Fact]
    public void Demolishing_a_site_returns_the_full_cost()
    {
        var colony = TestGame.StartWithWood(30);
        colony.Place(BuildingKind.Tent, new(19, 21));
        colony.UseBuildingWithFounder(colony.Buildings[0].Id);

        colony.Demolish(colony.Buildings[0].Id);

        Assert.Equal(30, colony.Stock[ResourceKind.Wood]);
        Assert.Null(colony.Founder.Order);
    }

    [Fact]
    public void Residents_build_their_own_tents_without_being_told()
    {
        var colony = TestGame.Start();
        colony.Assign(2, Assignment.Water);
        colony.RunUntilTime(1, 12);
        colony.Assign(3, Assignment.Food);

        colony.RunUntilTime(2, 14);
        Assert.Null(colony.TentOf(colony.People[1]));
        colony.RunUntilTime(3, 20);

        Assert.All(colony.People.Skip(1), p => Assert.True(colony.TentOf(p) is { IsComplete: true }, p.Name));
        Assert.Null(colony.TentOf(colony.Founder));
        Assert.Equal(Assignment.Water, colony.People[1].Assignment);
    }

    [Fact]
    public void Residents_help_each_other_in_their_free_time()
    {
        var colony = TestGame.StartWithWood();
        colony.RunUntil(() => colony.People.Skip(1).All(p => colony.TentOf(p) is { IsComplete: true }));
        colony.RunUntilTime(2, 8);
        colony.Place(BuildingKind.Storehouse, new(20, 18));

        // Ninguém recebeu a tarefa Construir e o fundador está parado.
        colony.RunUntil(() => colony.Buildings.Any(b => b.WorkDone > 0));
        colony.Tick();
        Assert.True(colony.People.Count(p => p.Order?.Kind == OrderKind.Build) >= 2);
        colony.RunUntil(() => colony.StoragePosition == new GridPosition(20, 18));
    }

    [Fact]
    public void Only_one_warehouse_and_one_founder_tent_are_allowed()
    {
        var colony = TestGame.StartWithWood();
        colony.Place(BuildingKind.Storehouse, new(20, 18));
        colony.Place(BuildingKind.Tent, new(18, 21));

        Assert.Equal(CommandResult.AlreadyBuilt, colony.Place(BuildingKind.Storehouse, new(22, 18)));
        Assert.Equal(CommandResult.AlreadyBuilt, colony.Place(BuildingKind.Tent, new(22, 18)));
    }

    [Fact]
    public void Cargo_that_does_not_fit_does_not_block_a_new_task()
    {
        var colony = TestGame.Start();
        colony.Assign(2, Assignment.Water);
        var ana = colony.People[1];
        colony.RunUntil(() => ana is { Order: null, Cargo.Resource: ResourceKind.Water } && !colony.IsNight);
        Assert.Equal(colony.StorageCapacity, colony.Stock[ResourceKind.Water]);

        colony.Assign(2, Assignment.Wood);
        colony.Tick();

        Assert.Equal(OrderKind.Gather, ana.Order?.Kind);
        colony.RunUntil(() => colony.Stock[ResourceKind.Wood] > 0, 600);
    }
}
