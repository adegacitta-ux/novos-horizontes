using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.World;

public class WorldMapParserTests
{
    [Theory]
    [InlineData("~:.\nT^~\n")]
    [InlineData("~:.\r\nT^~\r\n")]
    public void Parse_reads_every_terrain_with_any_line_ending(string text)
    {
        var map = WorldMapParser.Parse(text);

        Assert.Equal((3, 2), (map.Width, map.Height));
        Assert.Equal(
            [
                TerrainType.Water, TerrainType.Sand, TerrainType.Grass,
                TerrainType.Forest, TerrainType.Rock, TerrainType.Water,
            ],
            map.Positions().Select(map.GetTerrain));
    }

    [Theory]
    [InlineData("", "vazio")]
    [InlineData("~~\n~", "Linha 2")]
    [InlineData("~~\n~X", "Linha 2, coluna 2")]
    public void Parse_reports_where_the_map_is_invalid(string text, string expectedMessage)
    {
        var error = Assert.Throws<FormatException>(() => WorldMapParser.Parse(text));

        Assert.Contains(expectedMessage, error.Message);
    }

    [Fact]
    public void Prototype_island_is_valid_and_surrounded_by_water()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "maps", "prototype_island.txt");
        var map = WorldMapParser.Parse(File.ReadAllText(path));

        var border = map.Positions().Where(
            p => p.X == 0 || p.Y == 0 || p.X == map.Width - 1 || p.Y == map.Height - 1);

        Assert.All(border, p => Assert.Equal(TerrainType.Water, map.GetTerrain(p)));
        Assert.Contains(map.Positions(), p => map.GetTerrain(p) == TerrainType.Grass);
    }
}
