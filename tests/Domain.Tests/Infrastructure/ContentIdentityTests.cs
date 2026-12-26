using System.Text;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class ContentIdentityTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("nh-content").FullName;

    public ContentIdentityTests() => WriteContent();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Same_content_produces_the_same_identity_and_canonical_file_order()
    {
        var first = Create();
        var second = Create();

        Assert.Equal(first.Tag, second.Tag);
        Assert.Equal(
            ["maps/prototype_island.txt", "rules/survival.json", "scenarios/first_landing.json"],
            first.Files.Select(file => file.Path));
    }

    [Theory]
    [InlineData("rules/survival.json")]
    [InlineData("scenarios/first_landing.json")]
    [InlineData("maps/prototype_island.txt")]
    public void Changing_any_included_file_changes_the_identity(string relativePath)
    {
        var before = Create();
        File.AppendAllText(Path.Combine(_root, relativePath), "changed", Encoding.UTF8);

        Assert.NotEqual(before.Tag, Create().Tag);
    }

    [Fact]
    public void CrLf_and_initial_utf8_bom_are_normalized_without_trimming_final_newlines()
    {
        var first = Create();
        WriteContent(lineEnding: "\r\n", bom: true);

        Assert.Equal(first.Tag, Create().Tag);

        File.AppendAllText(Path.Combine(_root, "maps", "prototype_island.txt"), "\n", new UTF8Encoding(false));
        Assert.NotEqual(first.Tag, Create().Tag);
    }

    [Fact]
    public void Missing_referenced_map_fails_without_fallback()
    {
        File.Delete(Path.Combine(_root, "maps", "prototype_island.txt"));

        Assert.Throws<FileNotFoundException>(() => Create());
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("../../outside")]
    [InlineData("/absolute/map")]
    public void Map_names_that_escape_or_replace_the_expected_map_location_are_rejected(string mapName)
    {
        Assert.Throws<InvalidDataException>(() =>
            ContentIdentity.Create(_root, "scenarios/first_landing.json", mapName));
    }

    [Fact]
    public void Scenario_path_cannot_escape_the_content_root()
    {
        Assert.Throws<InvalidDataException>(() =>
            ContentIdentity.Create(_root, "../first_landing.json", "prototype_island"));
    }

    [Fact]
    public void Invalid_utf8_fails_explicitly()
    {
        File.WriteAllBytes(Path.Combine(_root, "rules", "survival.json"), [0xC3, 0x28]);

        Assert.Throws<InvalidDataException>(() => Create());
    }

    private ContentIdentity Create() =>
        ContentIdentity.Create(_root, "scenarios/first_landing.json", "prototype_island");

    private void WriteContent(string lineEnding = "\n", bool bom = false)
    {
        Directory.CreateDirectory(Path.Combine(_root, "rules"));
        Directory.CreateDirectory(Path.Combine(_root, "scenarios"));
        Directory.CreateDirectory(Path.Combine(_root, "maps"));

        Write("rules/survival.json", "{\"daysPerYear\":12}\n", lineEnding, bom);
        Write("scenarios/first_landing.json", "{\"id\":\"first_landing\"}\n", lineEnding, bom);
        Write("maps/prototype_island.txt", "~~\n~.\n", lineEnding, bom);
    }

    private void Write(string path, string content, string lineEnding, bool bom)
    {
        var normalized = content.Replace("\n", lineEnding, StringComparison.Ordinal);
        var bytes = Encoding.UTF8.GetBytes((bom ? "\uFEFF" : "") + normalized);
        File.WriteAllBytes(Path.Combine(_root, path), bytes);
    }
}
