using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.Tests.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class SaveFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("nh-save").FullName;

    private string SavePath => Path.Combine(_folder, "saves", "slot.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Write_then_read_returns_the_same_game()
    {
        var file = new SaveFile(SavePath);
        Assert.False(file.Exists);
        var snapshot = TestGame.Start().ToSnapshot();

        file.Write(snapshot);

        Assert.True(file.Exists);
        Assert.Equal(SaveFile.Serialize(snapshot), SaveFile.Serialize(file.Read()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Read_falls_back_to_the_previous_save(bool corrupt)
    {
        var file = new SaveFile(SavePath);
        var colony = TestGame.Start();
        file.Write(colony.ToSnapshot());
        colony.RunMinutes(10);
        file.Write(colony.ToSnapshot());
        if (corrupt)
        {
            File.WriteAllText(SavePath, "{ \"version\": 1, \"ga");
        }
        else
        {
            File.Delete(SavePath);
        }

        Assert.Equal(TestGame.Scenario.StartHour * 60, file.Read().Minute);
    }

    [Theory]
    [InlineData("\"kind\":\"Arrival\"", "\"kind\":\"FatoDoFuturo\"")]
    [InlineData("\"version\":15", "\"version\":99")]
    public void A_whole_file_from_another_version_never_opens_the_older_copy(string known, string unknown)
    {
        var file = new SaveFile(SavePath);
        var colony = TestGame.Start();
        file.Write(colony.ToSnapshot(), "0.98");
        colony.RunMinutes(10);
        var newer = SaveFile.Serialize(colony.ToSnapshot(), "0.99");
        Assert.Contains(known, newer);
        file.Write(colony.ToSnapshot(), "0.99");
        File.WriteAllText(SavePath, newer.Replace(known, unknown));

        Assert.Equal("0.99", Assert.Throws<OtherVersionException>(() => file.Open()).GameVersion);
    }

    [Fact]
    public void Opening_the_older_copy_says_so_and_a_damaged_file_never_replaces_it()
    {
        var file = new SaveFile(SavePath);
        var colony = TestGame.Start();
        file.Write(colony.ToSnapshot());
        Assert.False(file.Open().IsBackup);
        file.Write(colony.ToSnapshot());

        // Queda de energia: o arquivo fica do tamanho certo, só com zeros.
        File.WriteAllBytes(SavePath, new byte[5000]);
        Assert.True(file.Open().IsBackup);
        colony.RunMinutes(10);
        file.Write(colony.ToSnapshot());
        Assert.False(file.Open().IsBackup);
        File.WriteAllText(SavePath, "");

        Assert.Equal(TestGame.Scenario.StartHour * 60, file.Open().Game.Minute);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{ \"version\": 1, \"game\": {} }")]
    [InlineData("{ \"version\": 2, \"game\": {} }")]
    [InlineData("{ \"version\": 99, \"game\": {} }")]
    public void Parse_rejects_files_it_cannot_understand(string json) =>
        Assert.Throws<FormatException>(() => SaveFile.Parse(json));

    [Fact]
    public void A_save_that_does_not_fit_the_map_is_rejected()
    {
        var snapshot = TestGame.Start().ToSnapshot() with { Camp = new(0, 0) };

        Assert.Throws<FormatException>(() => Colony.FromSnapshot(TestGame.Rules, TestGame.Map, snapshot));
    }

    [Fact]
    public void Incomplete_rules_are_rejected() =>
        Assert.Throws<FormatException>(() => GameJson.ParseRules("{ \"daysPerYear\": 1 }"));

    [Fact]
    public void Version_1_shelters_become_tents()
    {
        var colony = TestGame.StartWithWood();
        foreach (var person in colony.People.Skip(1))
        {
            // Só a barraca do fundador neste save.
            colony.Assign(person.Id, Assignment.Water);
        }

        colony.Place(BuildingKind.Tent, new(18, 21));
        colony.UseBuildingWithFounder(1);
        colony.RunUntil(() => colony.Buildings[0].IsComplete);

        // Naquela época não se anotava quem ergueu o quê.
        var version1 = SaveFile.Serialize(colony.ToSnapshot() with { BuildingRecords = null })
            .Replace($"\"version\":{SaveFile.CurrentVersion}", "\"version\":1")
            .Replace(",\"ownerId\":1", "")
            .Replace("\"Tent\"", "\"Shelter\"");
        Assert.DoesNotContain("ownerId", version1);

        var loaded = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, SaveFile.Parse(version1));

        Assert.True(loaded.TentOf(loaded.Founder) is { IsComplete: true });
        Assert.Contains(loaded.Events, e => e.Building == BuildingKind.Tent);
    }
}
