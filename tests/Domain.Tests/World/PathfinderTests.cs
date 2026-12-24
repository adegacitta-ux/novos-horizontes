using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.World;

public class PathfinderTests
{
    private static readonly WorldMap Map = WorldMapParser.Parse(
        """
        ...~.
        .~.~.
        .~...
        """);

    [Fact]
    public void Find_goes_around_obstacles_without_cutting_corners()
    {
        var goal = new GridPosition(4, 0);
        var path = Pathfinder.Find(Map, new(0, 2), p => p == goal);

        Assert.NotNull(path);
        Assert.Equal(goal, path[^1]);
        var previous = new GridPosition(0, 2);
        foreach (var cell in path)
        {
            Assert.Equal(1, previous.DistanceTo(cell));
            Assert.True(Pathfinder.CanStep(Map, previous, cell));
            previous = cell;
        }
    }

    [Fact]
    public void Find_returns_null_when_there_is_no_way() =>
        Assert.Null(Pathfinder.Find(WorldMapParser.Parse(".~."), new(0, 0), p => p == new GridPosition(2, 0)));

    [Fact]
    public void Find_returns_an_empty_path_when_already_there() =>
        Assert.Equal([], Pathfinder.Find(Map, new(0, 0), p => p == new GridPosition(0, 0))!);
}
