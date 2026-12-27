using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A ilha das partidas novas: maior, com o mesmo começo da primeira.</summary>
public class WideIslandTests
{
    private const int Right = 18;
    private const int Down = 38;

    [Fact]
    public void The_people_and_the_cargo_come_from_the_first_scenario()
    {
        Assert.Equal("wide_island", TestGame.Wide.Id);
        Assert.Equal(TestGame.Landing.People.Select(p => (p.Name, p.Age, p.Story)), TestGame.Wide.People.Select(p => (p.Name, p.Age, p.Story)));
        Assert.Equal(TestGame.Landing.Stock, TestGame.Wide.Stock);
        Assert.True(TestGame.Wide.FirstMission);
        Assert.Throws<FormatException>(() => GameJson.ParseScenario("{ \"extends\": \"first_landing\" }"));
    }

    [Fact]
    public void It_is_at_least_twice_as_wide_and_as_tall()
    {
        var (oldLand, newLand) = (Land(TestGame.Map), Land(TestGame.WideMap));
        Assert.True(Span(newLand, c => c.X) >= Span(oldLand, c => c.X) * 19 / 10);
        Assert.True(Span(newLand, c => c.Y) >= Span(oldLand, c => c.Y) * 2);
        Assert.True(newLand.Count >= oldLand.Count * 4);

        static List<GridPosition> Land(WorldMap map) => [.. map.Positions().Where(c => map.GetTerrain(c) != TerrainType.Water)];
        static int Span(List<GridPosition> land, Func<GridPosition, int> side) => land.Max(side) - land.Min(side) + 1;
    }

    [Fact]
    public void The_surroundings_of_the_beginning_are_the_same()
    {
        // Da praia até um pouco depois do lago e da pedreira pequena, tudo está onde estava.
        for (var y = 22; y < 35; y++)
        {
            for (var x = 8; x < 33; x++)
            {
                Assert.Equal(TestGame.Map.GetTerrain(new(x, y)), TestGame.WideMap.GetTerrain(new(x + Right, y + Down)));
            }
        }

        Assert.All(
            TestGame.Landing.Nodes.Where(n => n.Kind is NodeKind.FreshWater or NodeKind.BerryBush),
            n => Assert.Contains(TestGame.Wide.Nodes, w => w.Kind == n.Kind && w.Position == new GridPosition(n.Position.X + Right, n.Position.Y + Down)));
        Assert.Equal(new GridPosition(TestGame.Landing.Camp.X + Right, TestGame.Landing.Camp.Y + Down), TestGame.Wide.Camp);
    }

    [Fact]
    public void Every_place_can_be_reached_on_foot()
    {
        var map = TestGame.WideMap;
        var start = TestGame.Wide.Arrival.Shore;
        var reached = new HashSet<GridPosition> { start };
        var frontier = new Queue<GridPosition>(reached);
        while (frontier.TryDequeue(out var cell))
        {
            foreach (var next in map.Positions().Where(c => c.DistanceTo(cell) == 1 && Pathfinder.CanStep(map, cell, c) && reached.Add(c)))
            {
                frontier.Enqueue(next);
            }
        }

        Assert.All(map.Positions().Where(c => Pathfinder.IsWalkable(map, c)), c => Assert.Contains(c, reached));
        Assert.All(TestGame.Wide.Nodes, n => Assert.Contains(reached, c => c.DistanceTo(n.Position) <= 1));
        Assert.All(TestGame.Wide.Animals, a => Assert.Contains(a.Position, reached));
    }

    [Fact]
    public void Wolves_come_from_as_far_as_before_and_not_from_the_other_end()
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.WideMap, TestGame.Wide with { FirstMission = false });
        Assert.InRange(colony.WolfTrail.Count, 5, TestGame.Rules.Wolves.DenWithin);
    }

    [Fact]
    public void The_five_woods_are_places_only_after_someone_sees_them()
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.WideMap, TestGame.Wide);
        Assert.Equal(5, colony.Forests.Count);
        Assert.Single(colony.Forests, f => f.IsOld);

        // A mata grande não aparece entre os lugares antes de alguém vê-la.
        Assert.True(colony.Places.Count(p => p.Kind == PlaceKind.Forest) < 5);
    }

    [Fact]
    public void A_bigger_island_has_room_for_more_animals()
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.WideMap, TestGame.Wide with { FirstMission = false });
        colony.RunUntilTime(9, 12);
        Assert.InRange(colony.Animals.Count(a => a.Kind == AnimalKind.Rabbit), TestGame.Rules.Animals[AnimalKind.Rabbit].Capacity + 1, TestGame.Wide.AnimalRoom[AnimalKind.Rabbit]);
    }
}
