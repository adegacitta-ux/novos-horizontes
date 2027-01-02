using System.Globalization;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Infrastructure;

public enum SaveState
{
    Good,

    /// <summary>O arquivo principal se perdeu; o que abre é a cópia anterior.</summary>
    Backup,

    /// <summary>Inteira, mas gravada por uma versão do jogo que esta não entende.</summary>
    OtherVersion,
    Damaged,
}

/// <summary>Uma partida guardada. <paramref name="Game"/> é nulo quando ela não abre nesta versão.</summary>
/// <param name="GameVersion">A versão do jogo que a gravou, se foi anotada.</param>
/// <param name="IsKept">Se é a cópia guardada antes de uma versão nova gravar na partida.</param>
public sealed record SaveInfo(
    string Name, bool IsAuto, DateTime SavedAt, ColonySnapshot? Game, SaveState State = SaveState.Good,
    string? GameVersion = null, bool IsKept = false);

/// <summary>
/// As partidas de uma pasta: alguns espaços que o jogador escolhe e os salvamentos automáticos. Cada partida,
/// reconhecida pela semente, tem os seus automáticos, então começar outra não apaga a anterior.
/// </summary>
/// <param name="gameVersion">A versão deste jogo, anotada em cada partida gravada.</param>
public sealed class SaveStore(string folder, string? gameVersion = null)
{
    public const int AutoSavesPerGame = 3;
    public const int GamesWithAutoSaves = 5;

    /// <summary>Quantas cópias de antes de uma atualização ficam guardadas.</summary>
    public const int KeptCopies = 10;

    private const string KeptPrefix = "antes-";

    private const string AutoPrefix = "auto-";

    private const string FamilyPrefix = "familia-";

    private readonly HashSet<string> _understood = [];

    /// <summary>Espaços do jogador. O primeiro é o arquivo único que existia até a versão 0.10.</summary>
    public static IReadOnlyList<string> Slots { get; } = ["partida", "partida-2", "partida-3", "partida-4", "partida-5"];

    /// <summary>Todas as partidas guardadas, da mais nova à mais antiga.</summary>
    public IReadOnlyList<SaveInfo> List() =>
    [
        .. Slots.Concat(NamesWith(AutoPrefix)).Concat(NamesWith(KeptPrefix))
            .Where(name => FileOf(name).Exists)
            .Select(Describe)
            .OrderByDescending(save => save.SavedAt),
    ];

    public ColonySnapshot Read(string name)
    {
        ValidateName(name);
        return FileOf(name).Read();
    }

    /// <summary>
    /// Lê a partida para jogar. Se outra versão do jogo a gravou, guarda antes uma cópia, que nenhum salvamento toca.
    /// </summary>
    public OpenedSave Open(string name)
    {
        ValidateName(name);
        var save = FileOf(name).Open();
        if (gameVersion is not null && save.GameVersion != gameVersion && !name.StartsWith(KeptPrefix, StringComparison.Ordinal)
            && !name.StartsWith(FamilyPrefix, StringComparison.Ordinal))
        {
            Keep(name, save);
        }

        return save;
    }

    public void Write(string slot, ColonySnapshot game)
    {
        if (!Slots.Contains(slot))
        {
            throw new ArgumentException($"Espaço desconhecido: {slot}.", nameof(slot));
        }

        if (IsFromOtherVersion(slot))
        {
            throw new OtherVersionException(null, new InvalidOperationException("Este espaço guarda uma partida de outra versão."));
        }

        FileOf(slot).Write(game, gameVersion);
    }

    /// <summary>
    /// Grava no lugar do automático mais antigo desta partida e devolve o nome dele. Os que outra versão gravou, e esta não
    /// entende, ficam como estão.
    /// </summary>
    public string AutoSave(ColonySnapshot game)
    {
        var name = Enumerable.Range(1, int.MaxValue)
            .Select(i => $"{AutoPrefix}{game.Seed.ToString(CultureInfo.InvariantCulture)}-{i}")
            .Where(n => !IsFromOtherVersion(n))
            .Take(AutoSavesPerGame)
            .OrderBy(n => FileOf(n).Exists ? TimeOf(n) : DateTime.MinValue)
            .First();
        FileOf(name).Write(game, gameVersion);
        RemoveOldGames();
        return name;
    }

    /// <summary>
    /// Guarda a história de uma partida que terminou. Só há uma por partida: quem volta a um salvamento e chega a outro fim
    /// fica com o mais novo.
    /// </summary>
    public string KeepFamily(ColonySnapshot game)
    {
        var name = Enumerable.Range(1, int.MaxValue)
            .Select(i => $"{FamilyPrefix}{game.Seed.ToString(CultureInfo.InvariantCulture)}-{i}")
            .First(n => !IsFromOtherVersion(n));
        FileOf(name).Write(game, gameVersion);
        return name;
    }

    /// <summary>
    /// As histórias encerradas, da mais nova à mais antiga. Uma família que voltou a viver, a partir de um salvamento, não
    /// aparece enquanto não chegar a outro fim.
    /// </summary>
    public IReadOnlyList<SaveInfo> Families()
    {
        var ended = NamesWith(FamilyPrefix).Select(Describe).OrderByDescending(save => save.SavedAt).ToList();
        if (ended.Count == 0)
        {
            return ended;
        }

        var living = List().Where(save => save is { IsKept: false, Game: not null }).ToList();
        return [.. ended.Where(family => !living.Exists(save => save.Game!.Seed == family.Game?.Seed && save.SavedAt > family.SavedAt))];
    }

    /// <summary>Só os automáticos saem sozinhos, e só os das partidas mais antigas.</summary>
    private void RemoveOldGames()
    {
        var old = NamesWith(AutoPrefix)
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

    private void Keep(string name, OpenedSave save)
    {
        var day = new GameTime(save.Game.Minute).Day;
        var origin = string.Concat((save.GameVersion ?? "antiga").Select(c => char.IsAsciiLetterOrDigit(c) || c == '.' ? c : '_'));
        var copy = PathOf(string.Create(CultureInfo.InvariantCulture, $"{KeptPrefix}{save.Game.Seed}-{origin}-dia{day}"));
        if (File.Exists(copy))
        {
            return;
        }

        var source = save.IsBackup ? PathOf(name) + ".bak" : PathOf(name);
        File.Copy(source, copy);
        File.SetLastWriteTime(copy, File.GetLastWriteTime(source));
        foreach (var old in NamesWith(KeptPrefix).Where(n => PathOf(n) != copy).OrderByDescending(TimeOf).Skip(KeptCopies - 1))
        {
            File.Delete(PathOf(old));
        }
    }

    /// <summary>Se o arquivo está inteiro, mas esta versão não o entende. Cada um é conferido uma vez por sessão.</summary>
    private bool IsFromOtherVersion(string name)
    {
        if (_understood.Contains(name) || !FileOf(name).Exists)
        {
            return false;
        }

        try
        {
            FileOf(name).Open();
        }
        catch (OtherVersionException)
        {
            return true;
        }
        catch (FormatException)
        {
            // Danificado: não há o que preservar.
        }

        _understood.Add(name);
        return false;
    }

    private SaveInfo Describe(string name)
    {
        var info = new SaveInfo(
            name, name.StartsWith(AutoPrefix, StringComparison.Ordinal), TimeOf(name), null, SaveState.Damaged,
            IsKept: name.StartsWith(KeptPrefix, StringComparison.Ordinal));
        try
        {
            var save = FileOf(name).Open();
            return info with
            {
                Game = save.Game,
                GameVersion = save.GameVersion,
                State = save.IsBackup ? SaveState.Backup : SaveState.Good,
                SavedAt = save.IsBackup ? File.GetLastWriteTime(PathOf(name) + ".bak") : info.SavedAt,
            };
        }
        catch (OtherVersionException other)
        {
            return info with { State = SaveState.OtherVersion, GameVersion = other.GameVersion };
        }
        catch (Exception error) when (error is FormatException or IOException or UnauthorizedAccessException)
        {
            return info;
        }
    }

    private List<string> NamesWith(string prefix) => !Directory.Exists(folder)
        ? []
        : [.. Directory.EnumerateFiles(folder, prefix + "*-*.json").Select(path => Path.GetFileNameWithoutExtension(path))];

    private DateTime TimeOf(string name) =>
        File.GetLastWriteTime(File.Exists(PathOf(name)) ? PathOf(name) : PathOf(name) + ".bak");

    private void ValidateName(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Any(character =>
                !char.IsAsciiLetterOrDigit(character) && character is not '.' and not '_' and not '-'))
        {
            throw new ArgumentException("Nome de salvamento inválido.", nameof(name));
        }

        var root = Path.GetFullPath(folder);
        var candidate = Path.GetFullPath(Path.Combine(root, name + ".json"));
        var prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!candidate.StartsWith(prefix, comparison))
        {
            throw new ArgumentException("O caminho do salvamento precisa permanecer na pasta de saves.", nameof(name));
        }
    }

    private string PathOf(string name) => Path.Combine(folder, name + ".json");

    private SaveFile FileOf(string name) => new(PathOf(name));
}
