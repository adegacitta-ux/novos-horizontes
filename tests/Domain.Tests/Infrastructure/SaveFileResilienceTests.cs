using NovosHorizontes.Domain.Tests.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class SaveFileResilienceTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("nh-save-resilience").FullName;

    private string SavePath => Path.Combine(_folder, "slot.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void A_failure_to_create_the_temporary_file_preserves_the_previous_save()
    {
        var file = new SaveFile(SavePath);
        var original = TestGame.Start().ToSnapshot();
        file.Write(original, "0.60");

        // Impede File.Create(path + ".tmp") sem tocar no arquivo principal.
        Directory.CreateDirectory(SavePath + ".tmp");
        var attempted = TestGame.Start();
        attempted.RunMinutes(30);

        var error = Record.Exception(() => file.Write(attempted.ToSnapshot(), "0.61"));
        Assert.NotNull(error);
        Assert.True(error is IOException or UnauthorizedAccessException, error.ToString());

        Assert.Equal(
            SaveFile.Serialize(original, "0.60"),
            SaveFile.Serialize(file.Read(), "0.60"));
        Assert.False(File.Exists(SavePath + ".bak"));
    }

    [Fact]
    public void Every_committed_historical_save_fixture_can_be_parsed()
    {
        var fixtureFolder = Path.Combine(AppContext.BaseDirectory, "OldSaves");
        var fixtures = Directory.GetFiles(fixtureFolder, "*.json").OrderBy(path => path).ToArray();

        Assert.NotEmpty(fixtures);

        foreach (var fixture in fixtures)
        {
            var snapshot = SaveFile.Parse(File.ReadAllText(fixture));
            Assert.True(snapshot.Minute >= 0, Path.GetFileName(fixture));
            Assert.NotEmpty(snapshot.People);
            Assert.False(string.IsNullOrWhiteSpace(snapshot.ScenarioId));
        }
    }
}
