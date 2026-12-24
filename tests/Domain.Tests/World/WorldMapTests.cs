using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.World;

public class WorldMapTests
{
    private static readonly WorldMap Map = new(
        2, 3,
        [
            TerrainType.Water, TerrainType.Sand,
            TerrainType.Grass, TerrainType.Forest,
            TerrainType.Rock, TerrainType.Water,
        ]);

    [Theory]
    [InlineData(0, 0, TerrainType.Water)]
    [InlineData(1, 0, TerrainType.Sand)]
    [InlineData(0, 1, TerrainType.Grass)]
    [InlineData(0, 2, TerrainType.Rock)]
    public void GetTerrain_reads_column_then_row(int x, int y, TerrainType expected) =>
        Assert.Equal(expected, Map.GetTerrain(new GridPosition(x, y)));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(2, 0)]
    [InlineData(0, 3)]
    public void Positions_outside_the_map_are_rejected(int x, int y)
    {
        var position = new GridPosition(x, y);

        Assert.False(Map.Contains(position));
        Assert.Throws<ArgumentOutOfRangeException>(() => Map.GetTerrain(position));
    }

    [Fact]
    public void Positions_visits_every_cell_once()
    {
        var positions = Map.Positions().ToList();

        Assert.Equal(6, positions.Distinct().Count());
        Assert.Equal(6, positions.Count);
        Assert.All(positions, p => Assert.True(Map.Contains(p)));
    }

    [Fact]
    public void Constructor_rejects_wrong_cell_count() =>
        Assert.Throws<ArgumentException>(() => new WorldMap(2, 2, [TerrainType.Water]));
}
