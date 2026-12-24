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

        colony.RunUntilTime(2, 0);
        Assert.Equal(new Objective(ObjectiveKind.WoodForWarehouse, 0, 15), Guide.Next(colony));

        colony.RunUntilTime(3, 0);
        Assert.Equal(new Objective(ObjectiveKind.WoodForTent, 0, 5), Guide.Next(colony));
        colony.GatherWithFounder(colony.Nodes.First(n => n.Kind == NodeKind.Tree).Id);
        colony.RunUntil(() => colony.Stock[ResourceKind.Wood] >= 5);
        Assert.Equal(ObjectiveKind.PlaceTent, Guide.Next(colony)?.Kind);
        colony.Place(BuildingKind.Tent, new(18, 21));
        Assert.Equal(ObjectiveKind.FinishTent, Guide.Next(colony)?.Kind);
        colony.UseBuildingWithFounder(colony.TentOf(colony.Founder)!.Id);
        colony.RunUntil(() => colony.TentOf(colony.Founder) is { IsComplete: true });

        Assert.Equal(ObjectiveKind.WoodForWarehouse, Guide.Next(colony)?.Kind);
    }
}
