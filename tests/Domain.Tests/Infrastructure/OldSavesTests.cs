using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.Tests.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

/// <summary>
/// Partidas gravadas pelo código de cada versão, em <c>OldSaves</c>. Nunca as refaça com o código atual: elas provam que
/// atualizar o jogo não quebra a partida de ninguém. Ao entregar uma versão, acrescente uma dela.
/// </summary>
public sealed class OldSavesTests
{
    public static TheoryData<string> Files =>
        [.. Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "OldSaves"), "*.json").Select(f => Path.GetFileName(f)).Order()];

    [Theory]
    [MemberData(nameof(Files))]
    public void Games_from_every_version_still_open_and_go_on(string name)
    {
        var save = new SaveFile(Path.Combine(AppContext.BaseDirectory, "OldSaves", name)).Open();
        var (map, scenario) = save.Game.ScenarioId == TestGame.Wide.Id ? (TestGame.WideMap, TestGame.Wide) : (TestGame.Map, TestGame.Scenario);
        var colony = Colony.FromSnapshot(TestGame.Rules, map, save.Game, scenario);

        Assert.False(save.IsBackup);
        Assert.Equal(save.Game.People.Select(p => p.Name), colony.People.Select(p => p.Name));
        Assert.Equal(save.Game.Minute, colony.Time.TotalMinutes);
        Assert.False(colony.IsOver);
        colony.RunMinutes(GameTime.MinutesPerDay);

        var again = Colony.FromSnapshot(TestGame.Rules, map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), scenario);
        Assert.Equal(colony.People.Count, again.People.Count);
    }
}
