using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.World;

public class LagoonsTests
{
    [Fact]
    public void Water_enclosed_by_land_is_a_lagoon_and_the_sea_is_not()
    {
        var map = WorldMapParser.Parse("~~~~~~~\n~.....~\n~.~~.~~\n~.~...~\n~...~.~\n~.....~\n~~~~~~~\n");

        var lagoons = Lagoons.Of(map);

        Assert.Equal(2, lagoons.Count);
        Assert.Equal([new GridPosition(2, 2), new GridPosition(3, 2), new GridPosition(2, 3)], lagoons[0]);
        Assert.Equal([new GridPosition(4, 4)], lagoons[1]);
    }

    [Fact]
    public void Water_that_meets_the_sea_only_at_a_corner_is_a_lagoon()
    {
        var map = WorldMapParser.Parse("~~...\n~~...\n..~..\n.....\n");

        Assert.Equal([new GridPosition(2, 2)], Assert.Single(Lagoons.Of(map)));
    }

    [Fact]
    public void A_map_of_sea_or_of_land_has_none()
    {
        Assert.Empty(Lagoons.Of(WorldMapParser.Parse("~~~\n~~~\n")));
        Assert.Empty(Lagoons.Of(WorldMapParser.Parse("...\n.T.\n")));
    }

    [Fact]
    public void Still_water_is_split_from_the_brook_that_feeds_it()
    {
        // Um riacho de uma célula liga duas lagoas.
        var map = WorldMapParser.Parse("..........\n.~~....~~.\n.~~~~~~~~.\n....~.....\n..........\n");

        var parts = Lagoons.StillPartsOf(Assert.Single(Lagoons.Of(map)));

        Assert.Equal(2, parts.Count);
        Assert.Equal([new(1, 1), new(2, 1), new(1, 2), new(2, 2)], parts[0].OrderBy(c => (c.Y, c.X)));
        Assert.Equal([new(7, 1), new(8, 1), new(7, 2), new(8, 2)], parts[1].OrderBy(c => (c.Y, c.X)));
    }
}
