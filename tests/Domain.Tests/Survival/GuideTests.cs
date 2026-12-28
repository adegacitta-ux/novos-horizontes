using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Survival;

public class GuideTests
{
    [Fact]
    public void Guide_teaches_one_step_at_a_time_as_challenges_appear()
    {
        var colony = TestGame.Start();
        Assert.Equal(ObjectiveKind.GetWater, Guide.Next(colony)?.Kind);
        colony.Assign(2, Assignment.Water);
        Assert.Null(Guide.Next(colony));

        colony.RunUntilTime(1, 12);
        Assert.Equal(ObjectiveKind.GetFood, Guide.Next(colony)?.Kind);
        colony.Assign(3, Assignment.Food);
        Assert.Null(Guide.Next(colony));

        // Na tarde do primeiro dia, a primeira ferramenta.
        colony.RunUntilTime(1, 14);
        Assert.Equal(new Objective(ObjectiveKind.WoodForBucket, 0, 4), Guide.Next(colony));
        colony.Assign(4, Assignment.Wood);
        colony.RunUntil(() => Guide.Next(colony)?.Kind == ObjectiveKind.CraftBucket, 360);
        Assert.Equal(CommandResult.Ok, colony.Craft(ToolKind.Bucket));
        Assert.Equal(ObjectiveKind.FinishCraft, Guide.Next(colony)?.Kind);
        colony.RunUntil(() => colony.Tools.Any(t => t.Kind == ToolKind.Bucket));

        colony.RunUntilTime(2, 6);
        Assert.Contains(Guide.Next(colony)?.Kind, new ObjectiveKind?[] { ObjectiveKind.WoodForTent, ObjectiveKind.PlaceTent });
        colony.RunUntil(() => Guide.Next(colony)?.Kind == ObjectiveKind.PlaceTent, 600);
        Assert.Equal(ObjectiveKind.PlaceTent, Guide.Next(colony)?.Kind);
        colony.Place(BuildingKind.Tent, new(18, 21));
        Assert.Equal(ObjectiveKind.FinishTent, Guide.Next(colony)?.Kind);
        colony.UseBuildingWithFounder(colony.TentOf(colony.Founder)!.Id);
        colony.RunUntil(() => colony.TentOf(colony.Founder) is { IsComplete: true });

        // Depende de quanta madeira sobrou da barraca.
        Assert.Equal(
            colony.Stock[ResourceKind.Wood] < colony.Rules.Buildings[BuildingKind.Storehouse].WoodCost
                ? ObjectiveKind.WoodForWarehouse : ObjectiveKind.PlaceWarehouse,
            Guide.Next(colony)?.Kind);
    }

    [Fact]
    public void A_full_stock_on_the_first_morning_brings_the_next_step_instead_of_waiting()
    {
        var colony = TestGame.Start();
        foreach (var person in colony.People.Skip(1))
        {
            colony.Assign(person.Id, Assignment.Water);
        }

        colony.RunUntil(() => colony.Stock[ResourceKind.Water] >= colony.StorageCapacity, 240);
        colony.Tick();
        Assert.Equal(1, colony.Time.Day);
        Assert.True(colony.Time.Hour < 12);
        Assert.Equal(ObjectiveKind.GetFood, Guide.Next(colony)?.Kind);

        // Ninguém fica parado: quem cuida da água passa a colher até haver espaço de novo.
        colony.RunMinutes(60);
        Assert.Contains(colony.People, p => colony.FullStockBehind(p) == ResourceKind.Water);
        colony.RunMinutes(120);
        Assert.True(colony.Stock[ResourceKind.Food] > TestGame.Scenario.Stock[ResourceKind.Food]);
        Assert.Single(colony.Events, e => e is { Kind: EventKind.ChallengeAnnounced, Need: NeedKind.Food });

        colony.RunUntil(() => colony.IsAvailable(BuildingKind.Storehouse), 900);
        Assert.Equal(1, colony.Time.Day);
    }

    [Fact]
    public void Day_eight_points_to_exploration_when_winter_reserves_are_ready()
    {
        var fresh = TestGame.Start();
        var colony = Colony.FromSnapshot(fresh.Rules, fresh.Map, fresh.ToSnapshot() with
        {
            Minute = (7 * GameTime.MinutesPerDay) + (7 * 60),
            Mission = MissionStage.Over,
            FirstNight = new FirstNight([], [.. fresh.People.Select(p => p.Id)], true, 12, 12),
            Stock = new Dictionary<ResourceKind, int>
            {
                [ResourceKind.Water] = 112,
                [ResourceKind.Food] = 104,
                [ResourceKind.Wood] = 92,
                [ResourceKind.Stone] = 0,
                [ResourceKind.Hide] = 0,
            },
        }, TestGame.Scenario);

        Assert.True(colony.HasUnseenLand);
        Assert.Equal(
            new Objective(ObjectiveKind.ExploreIsland, colony.ExploredPercent, 100),
            Guide.Next(colony));
    }

    [Fact]
    public void The_guide_says_when_someone_should_change_task()
    {
        var colony = TestGame.Start();
        var full = Colony.FromSnapshot(colony.Rules, colony.Map, colony.ToSnapshot() with
        {
            Minute = (4 * GameTime.MinutesPerDay) + 600,
            Stock = new Dictionary<ResourceKind, int> { [ResourceKind.Water] = 40, [ResourceKind.Food] = 40, [ResourceKind.Wood] = 0, [ResourceKind.Stone] = 0, [ResourceKind.Hide] = 0 },
        });
        Assert.Equal(0, full.CountToReassign());
        full.Assign(2, Assignment.Water);
        full.Assign(3, Assignment.Food);
        Assert.Equal(2, full.CountToReassign());
        full.Assign(3, Assignment.Wood);
        Assert.Equal(1, full.CountToReassign());
    }
}
