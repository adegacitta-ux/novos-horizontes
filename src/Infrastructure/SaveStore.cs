using System.Globalization;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Infrastructure;

/// <summary>Uma partida guardada. <paramref name="Game"/> é nulo quando o arquivo está danificado.</summary>
public sealed record SaveInfo(string Name, bool IsAuto, DateTime SavedAt, ColonySnapshot? Game);

/// <summary>
/// As partidas de uma pasta: alguns espaços que o jogador escolhe e os salvamentos automáticos. Cada partida,
/// reconhecida pela semente, tem os seus automáticos, então começar outra não apaga a anterior.
/// </summary>
public sealed class SaveStore(string folder)
{
    public const int AutoSavesPerGame = 3;
    public const int GamesWithAutoSaves = 5;

    private const string AutoPrefix = "auto-";

    /// <summary>Espaços do jogador. O primeiro é o arquivo único que existia até a versão 0.10.</summary>
    public static IReadOnlyList<string> Slots { get; } = ["partida", "partida-2", "partida-3", "partida-4", "partida-5"];

    /// <summary>Todas as partidas guardadas, da mais nova à mais antiga.</summary>
    public IReadOnlyList<SaveInfo> List() =>
    [
        .. Slots.Concat(AutoNames())
            .Where(name => FileOf(name).Exists)
            .Select(Describe)
            .OrderByDescending(save => save.SavedAt),
    ];

    public ColonySnapshot Read(string name) => FileOf(name).Read();

    public void Write(string slot, ColonySnapshot game)
    {
        if (!Slots.Contains(slot))
        {
            throw new ArgumentException($"Espaço desconhecido: {slot}.", nameof(slot));
        }

        FileOf(slot).Write(game);
    }

    /// <summary>Grava no lugar do automático mais antigo desta partida e devolve o nome dele.</summary>
    public string AutoSave(ColonySnapshot game)
    {
        var name = Enumerable.Range(1, AutoSavesPerGame)
            .Select(i => $"{AutoPrefix}{game.Seed.ToString(CultureInfo.InvariantCulture)}-{i}")
            .OrderBy(n => FileOf(n).Exists ? TimeOf(n) : DateTime.MinValue)
            .First();
        FileOf(name).Write(game);
        RemoveOldGames();
        return name;
    }

    /// <summary>Só os automáticos saem sozinhos, e só os das partidas mais antigas.</summary>
    private void RemoveOldGames()
    {
        var old = AutoNames()
            .GroupBy(name => name[..name.LastIndexOf('-')])
            .OrderByDescending(game => game.Max(TimeOf))
            .Skip(GamesWithAutoSaves)
            .SelectMany(game => game);
        foreach (var name in old)
        {
            File.Delete(PathOf(name));
            File.Delete(PathOf(name) + ".bak");
        }
    }

    private SaveInfo Describe(string name)
    {
        ColonySnapshot? game;
        try
        {
            game = Read(name);
        }
        catch (Exception error) when (error is FormatException or IOException or UnauthorizedAccessException)
        {
            game = null;
        }

        return new SaveInfo(name, name.StartsWith(AutoPrefix, StringComparison.Ordinal), TimeOf(name), game);
    }

    private List<string> AutoNames() => !Directory.Exists(folder)
        ? []
        : [.. Directory.EnumerateFiles(folder, AutoPrefix + "*-*.json").Select(path => Path.GetFileNameWithoutExtension(path))];

    private DateTime TimeOf(string name) =>
        File.GetLastWriteTime(File.Exists(PathOf(name)) ? PathOf(name) : PathOf(name) + ".bak");

    private string PathOf(string name) => Path.Combine(folder, name + ".json");

    private SaveFile FileOf(string name) => new(PathOf(name));
}
