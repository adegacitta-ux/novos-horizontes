using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class PauseTests
{
    [Fact]
    public void Drinking_takes_a_moment_and_the_work_goes_on_afterwards()
    {
        var (colony, ana) = RunUntilSomeoneDrinks();
        colony.RunUntil(() => ana.StepTarget is null);
        var (order, place, paused) = (ana.Order, ana.Position, 0);
        while (ana.Refreshing is not null)
        {
            Assert.Equal(place, ana.Position);
            Assert.Equal(order, ana.Order);
            colony.Tick();
            paused++;
        }

        Assert.InRange(paused, 1, colony.Rules.Needs[NeedKind.Water].ConsumeMinutes);
        colony.RunUntil(() => ana.Position != place);
    }

    [Fact]
    public void The_drink_counts_from_the_start_of_the_pause()
    {
        var (colony, ana) = RunUntilSomeoneDrinks();
        Assert.True(ana.GetNeed(NeedKind.Water).Value > colony.Rules.Needs[NeedKind.Water].ConsumeBelow);
    }

    [Fact]
    public void Storing_takes_a_moment()
    {
        var colony = TestGame.Start();
        var ana = colony.People[1];
        colony.Assign(ana.Id, Assignment.Water);
        colony.RunUntil(() => ana.StoringMinutes == 1);
        var water = colony.Stock[ResourceKind.Water];
        Assert.NotNull(ana.Cargo);

        colony.RunMinutes(colony.Rules.StoreMinutes - 1);
        Assert.NotNull(ana.Cargo);
        colony.RunMinutes(1);
        Assert.Null(ana.Cargo);
        Assert.True(colony.Stock[ResourceKind.Water] > water);
        Assert.Equal(0, ana.StoringMinutes);
    }

    [Fact]
    public void An_order_to_the_founder_ends_the_pause()
    {
        var colony = TestGame.Start();
        colony.RunUntil(() => colony.Founder.Refreshing is not null);
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(new(18, 18)));
        Assert.Null(colony.Founder.Refreshing);
    }

    [Fact]
    public void Pauses_survive_saving_and_loading()
    {
        var (colony, _) = RunUntilSomeoneDrinks();
        AssertSameFuture(colony);

        var storing = TestGame.Start();
        storing.Assign(2, Assignment.Water);
        storing.RunUntil(() => storing.People[1].StoringMinutes == 2);
        AssertSameFuture(storing);
    }

    [Fact]
    public void People_walk_around_tents_and_the_fire()
    {
        var colony = TestGame.StartWithWood(wood: 40);
        var camp = colony.Camp;
        var tent = new GridPosition(camp.X - 2, camp.Y);
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Tent, tent));
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(new(camp.X + 2, camp.Y)));
        colony.RunUntil(() => colony.Founder is { Order: null, StepTarget: null });
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(new(camp.X - 4, camp.Y)));
        for (var i = 0; colony.Founder.Order is not null && i < 500; i++)
        {
            colony.Tick();
            Assert.NotEqual(tent, colony.Founder.Position);
            Assert.NotEqual(camp, colony.Founder.Position);
        }

        Assert.Equal(new GridPosition(camp.X - 4, camp.Y), colony.Founder.Position);
    }

    private static (Colony Colony, Person Ana) RunUntilSomeoneDrinks()
    {
        var colony = TestGame.Start();
        var ana = colony.People[1];
        colony.Assign(ana.Id, Assignment.Wood);
        colony.RunUntil(() => ana.Refreshing is { Need: NeedKind.Water });
        return (colony, ana);
    }

    private static void AssertSameFuture(Colony colony)
    {
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())));
        colony.RunMinutes(300);
        loaded.RunMinutes(300);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }
}
