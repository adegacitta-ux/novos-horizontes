using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.Tests.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class SaveStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("nh-saves").FullName;
    private readonly SaveStore _store;
    private int _clock;

    public SaveStoreTests() => _store = new SaveStore(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void The_single_save_of_older_versions_is_the_first_slot()
    {
        new SaveFile(Path.Combine(_folder, "partida.json")).Write(Game(1));

        var save = Assert.Single(_store.List());
        Assert.Equal((SaveStore.Slots[0], false), (save.Name, save.IsAuto));
    }

    [Fact]
    public void Each_slot_keeps_its_own_game_and_the_list_starts_with_the_newest()
    {
        _store.Write(SaveStore.Slots[1], Game(7));
        Stamp(SaveStore.Slots[1]);
        _store.Write(SaveStore.Slots[0], Game(8));
        Stamp(SaveStore.Slots[0]);

        Assert.Equal([8, 7], _store.List().Select(s => s.Game!.Seed));
        Assert.Equal(7, _store.Read(SaveStore.Slots[1]).Seed);
        Assert.Throws<ArgumentException>(() => _store.Write("../fora", Game(1)));
    }

    [Fact]
    public void Automatic_saves_rotate_within_a_game_and_never_touch_another()
    {
        var other = Auto(Game(1));
        for (var minute = 1; minute <= SaveStore.AutoSavesPerGame + 1; minute++)
        {
            Auto(Game(2) with { Minute = 1000 + minute });
        }

        Assert.Equal(1, _store.Read(other).Seed);
        Assert.Equal(
            [1004L, 1003L, 1002L],
            _store.List().Where(s => s.Game!.Seed == 2).Select(s => s.Game!.Minute));
    }

    [Fact]
    public void Only_automatic_saves_of_the_oldest_games_are_removed()
    {
        _store.Write(SaveStore.Slots[0], Game(100));
        for (var seed = 1; seed <= SaveStore.GamesWithAutoSaves + 1; seed++)
        {
            Auto(Game(seed));
        }

        var saves = _store.List();
        Assert.Contains(saves, s => s.Name == SaveStore.Slots[0]);
        Assert.DoesNotContain(saves, s => s.IsAuto && s.Game!.Seed == 1);
        Assert.Equal(SaveStore.GamesWithAutoSaves, saves.Count(s => s.IsAuto));
    }

    [Fact]
    public void A_damaged_file_is_listed_without_a_game()
    {
        File.WriteAllText(Path.Combine(_folder, "partida-3.json"), "{ quebrado");

        Assert.Null(Assert.Single(_store.List()).Game);
    }

    private static ColonySnapshot Game(int seed) =>
        Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, seed).ToSnapshot();

    private string Auto(ColonySnapshot game)
    {
        var name = _store.AutoSave(game);
        Stamp(name);
        return name;
    }

    /// <summary>Datas bem separadas, para a ordem não depender da precisão do disco.</summary>
    private void Stamp(string name) =>
        File.SetLastWriteTime(Path.Combine(_folder, name + ".json"), new DateTime(2020, 1, 1).AddMinutes(++_clock));
}
