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

    [Fact]
    public void Saves_from_another_version_are_listed_and_never_overwritten()
    {
        var auto = Auto(Game(5));
        _store.Write(SaveStore.Slots[0], Game(5));
        var newer = SaveFile.Serialize(Game(5), "0.99").Replace("\"Arrival\"", "\"FatoDoFuturo\"");
        foreach (var name in new[] { auto, SaveStore.Slots[0] })
        {
            File.WriteAllText(PathOf(name), newer);
        }

        var store = new SaveStore(_folder, "0.28");
        Assert.All(store.List(), s => Assert.Equal((SaveState.OtherVersion, "0.99", null), (s.State, s.GameVersion, s.Game)));
        for (var i = 0; i <= SaveStore.AutoSavesPerGame; i++)
        {
            store.AutoSave(Game(5));
        }

        Assert.Throws<OtherVersionException>(() => store.Write(SaveStore.Slots[0], Game(6)));
        Assert.Equal(newer, File.ReadAllText(PathOf(auto)));
        Assert.Equal(newer, File.ReadAllText(PathOf(SaveStore.Slots[0])));
        Assert.Equal(SaveStore.AutoSavesPerGame, store.List().Count(s => s is { IsAuto: true, State: SaveState.Good }));
    }

    [Fact]
    public void Opening_a_game_from_an_older_version_keeps_an_untouched_copy()
    {
        new SaveStore(_folder, "0.27").Write(SaveStore.Slots[0], Game(9));
        var original = File.ReadAllText(PathOf(SaveStore.Slots[0]));
        var store = new SaveStore(_folder, "0.28");

        store.Open(SaveStore.Slots[0]);
        store.Open(SaveStore.Slots[0]);
        for (var i = 1; i <= 3; i++)
        {
            store.Write(SaveStore.Slots[0], Game(9) with { Minute = 5000 + i });
        }

        store.Open(SaveStore.Slots[0]);
        var kept = Assert.Single(store.List(), s => s.IsKept);
        Assert.Equal((original, "0.27", false), (File.ReadAllText(PathOf(kept.Name)), kept.GameVersion, kept.IsAuto));
        store.Open(kept.Name);
        Assert.Single(store.List(), s => s.IsKept);
    }

    [Fact]
    public void Only_the_newest_kept_copies_stay()
    {
        var old = new SaveStore(_folder, "0.27");
        var store = new SaveStore(_folder, "0.28");
        for (var seed = 1; seed <= SaveStore.KeptCopies + 1; seed++)
        {
            old.Write(SaveStore.Slots[0], Game(seed));
            Stamp(SaveStore.Slots[0]);
            store.Open(SaveStore.Slots[0]);
        }

        var kept = store.List().Where(s => s.IsKept).Select(s => s.Game!.Seed).ToList();
        Assert.Equal(SaveStore.KeptCopies, kept.Count);
        Assert.DoesNotContain(1, kept);
    }

    [Theory]
    [InlineData("../fora")]
    [InlineData(@"..\fora")]
    [InlineData("/tmp/fora")]
    [InlineData(@"C:\fora")]
    [InlineData("nome com espaço")]
    [InlineData("nome\nquebrado")]
    public void Read_and_open_reject_names_outside_the_save_name_allowlist(string name)
    {
        Assert.Throws<ArgumentException>(() => _store.Read(name));
        Assert.Throws<ArgumentException>(() => _store.Open(name));
    }

    private string PathOf(string name) => Path.Combine(_folder, name + ".json");

    [Fact]
    public void An_ended_family_is_kept_apart_until_it_lives_again()
    {
        _store.Write(SaveStore.Slots[0], Game(5));
        Stamp(SaveStore.Slots[0]);
        var family = _store.KeepFamily(Game(5) with { Minute = 900 });
        Stamp(family);

        Assert.Equal(900, Assert.Single(_store.Families()).Game!.Minute);
        Assert.Equal(SaveStore.Slots[0], Assert.Single(_store.List()).Name);

        // Reler a história em outra versão não faz cópias, e outra partida não a esconde.
        new SaveStore(_folder, "0.99").Open(family);
        Auto(Game(6));
        Assert.Single(_store.Families());
        Assert.DoesNotContain(_store.List(), s => s.IsKept);

        Auto(Game(5));
        Assert.Empty(_store.Families());

        Stamp(_store.KeepFamily(Game(5) with { Minute = 1200 }));
        Assert.Equal(1200, Assert.Single(_store.Families()).Game!.Minute);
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
