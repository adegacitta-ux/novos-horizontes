using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Infrastructure;

/// <summary>Uma partida lida do disco.</summary>
/// <param name="GameVersion">A versão do jogo que a gravou, se foi anotada.</param>
/// <param name="IsBackup">Se veio da cópia anterior, porque o arquivo principal faltava ou estava danificado.</param>
public sealed record OpenedSave(ColonySnapshot Game, string? GameVersion, bool IsBackup);

/// <summary>A partida está inteira no disco, mas foi gravada por uma versão do jogo que esta não entende.</summary>
public sealed class OtherVersionException(string? gameVersion, Exception cause)
    : FormatException($"Partida gravada por outra versão do jogo ({gameVersion ?? "não anotada"}): {cause.Message}", cause)
{
    public string? GameVersion { get; } = gameVersion;
}

/// <summary>
/// Partida salva em um arquivo JSON com versão de formato. Ao mudar o formato, aumente
/// <see cref="CurrentVersion"/> e converta as versões antigas em <see cref="Parse"/>.
/// </summary>
public sealed class SaveFile(string path)
{
    public const int CurrentVersion = 22;

    /// <summary>As versões 4 (rastros dos lobos), 5 (casco e promessa), 6 (noite mais fria), 7 (mata em descanso), 8 (etapas da moradia), 9 (descobertas), 10 (idade das árvores), 11 (lugares conhecidos), 12 (lavoura), 13 (trilha dos lobos), 14 (família), 15 (chegadas), 16 (vila que cresce), 17 (herança), 18 (ilha coberta) e 19 (consumo da vila grande) só acrescentaram; o que a 3 gravou continua valendo.</summary>
    private const int OldestVersionReadAsIs = 3;

    /// <summary>Até a versão 2, um ano de vida durava uma estação.</summary>
    private const int DaysPerYearOfLifeInVersion2 = 3;

    private const int DaysPerYearOfLife = 12;

    private readonly string _backupPath = path + ".bak";

    public bool Exists => File.Exists(path) || File.Exists(_backupPath);

    /// <summary>
    /// Grava em um arquivo temporário, garante que ele chegou ao disco e só então troca. O save anterior vira a cópia,
    /// a não ser que esteja danificado: aí a cópia boa continua no lugar.
    /// </summary>
    public void Write(ColonySnapshot snapshot, string? gameVersion = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        using (var stream = File.Create(temporary))
        {
            stream.Write(Encoding.UTF8.GetBytes(Serialize(snapshot, gameVersion)));
            stream.Flush(flushToDisk: true);
        }

        if (File.Exists(path) && IsIntact(File.ReadAllText(path)))
        {
            File.Move(path, _backupPath, overwrite: true);
        }

        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>Lê o save como <see cref="Open"/>, só com a partida.</summary>
    public ColonySnapshot Read() => Open().Game;

    /// <summary>
    /// Lê o save e, se ele estiver ausente ou danificado, a cópia anterior, dizendo que é ela. Um arquivo inteiro de outra
    /// versão lança <see cref="OtherVersionException"/>: abrir a cópia faria o jogador perder dias sem saber.
    /// </summary>
    public OpenedSave Open()
    {
        try
        {
            return OpenFile(path, isBackup: false);
        }
        catch (Exception error) when (
            error is (FormatException and not OtherVersionException) or FileNotFoundException && File.Exists(_backupPath))
        {
            return OpenFile(_backupPath, isBackup: true);
        }
    }

    public static string Serialize(ColonySnapshot snapshot, string? gameVersion = null)
    {
        var envelope = new JsonObject { ["version"] = CurrentVersion };
        if (gameVersion is not null)
        {
            envelope["gameVersion"] = gameVersion;
        }

        envelope["game"] = JsonSerializer.SerializeToNode(snapshot, GameJson.Options);
        return envelope.ToJsonString();
    }

    private static OpenedSave OpenFile(string file, bool isBackup)
    {
        var json = File.ReadAllText(file);
        try
        {
            return new OpenedSave(Parse(json), GameVersionOf(json), isBackup);
        }
        catch (FormatException error) when (IsIntact(json))
        {
            throw new OtherVersionException(GameVersionOf(json), error);
        }
    }

    /// <summary>
    /// Se o arquivo é uma partida gravada até o fim, mesmo que esta versão não a entenda. Um arquivo cortado ou zerado não é.
    /// </summary>
    private static bool IsIntact(string json)
    {
        try
        {
            return JsonNode.Parse(json) is JsonObject save && save["version"] is JsonValue && save["game"] is JsonObject;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>A versão do jogo que gravou; nula nas partidas anteriores a este registro.</summary>
    private static string? GameVersionOf(string json) =>
        JsonNode.Parse(json)?["gameVersion"] is JsonValue value && value.TryGetValue<string>(out var version) ? version : null;

    public static ColonySnapshot Parse(string json)
    {
        var envelope = GameJson.Parse<Envelope>(json);
        if (envelope.Version == 1)
        {
            return UpgradeFromVersion2(GameJson.Parse<ColonySnapshot>(UpgradeFromVersion1(envelope.Game)));
        }

        if (envelope.Version == 2)
        {
            return UpgradeFromVersion2(GameJson.Parse<ColonySnapshot>(envelope.Game.GetRawText()));
        }

        if (envelope.Version is < OldestVersionReadAsIs or > CurrentVersion)
        {
            throw new FormatException(
                $"Partida salva na versão {envelope.Version}; esta versão do jogo lê a {CurrentVersion}.");
        }

        return GameJson.Parse<ColonySnapshot>(envelope.Game.GetRawText());
    }

    /// <summary>Até a versão 1 havia abrigos coletivos. Cada um vira a barraca de alguém que ainda não tem.</summary>
    private static string UpgradeFromVersion1(JsonElement game)
    {
        var root = JsonNode.Parse(game.GetRawText()) as JsonObject;
        if (root?["buildings"] is not JsonArray buildings || root["people"] is not JsonArray people)
        {
            throw new FormatException("Partida salva inválida: faltam construções ou pessoas.");
        }

        var owners = new Queue<int>(people.Select(p => (int?)p?["id"] ?? 0));
        foreach (var building in buildings.OfType<JsonObject>().Where(b => (string?)b["kind"] == "Shelter"))
        {
            building["kind"] = "Tent";
            building["ownerId"] = owners.TryDequeue(out var owner) ? owner : null;
        }

        if (root["events"] is JsonArray events)
        {
            foreach (var gameEvent in events.OfType<JsonObject>().Where(e => (string?)e["building"] == "Shelter"))
            {
                gameEvent["building"] = "Tent";
            }
        }

        return root.ToJsonString();
    }

    /// <summary>
    /// Um ano de vida passou de três para doze dias. Cada pessoa fica com a idade que tinha e com a mesma parte do ano já
    /// vivida: a contagem recua, e a data em que ela nasceu não muda. Assim ninguém rejuvenesce, muda de fase ou morre antes.
    /// </summary>
    private static ColonySnapshot UpgradeFromVersion2(ColonySnapshot game)
    {
        var today = new GameTime(game.Minute).Day;
        return game with
        {
            People = [.. game.People.Select(Convert)],
            Visitors = [.. game.Visitors.Select(Convert)],
            Departed = [.. game.Departed.Select(Convert)],
        };

        PersonSnapshot Convert(PersonSnapshot person)
        {
            if (person.BirthDay is not { } birthDay)
            {
                return person;
            }

            // Quem morreu parou de envelhecer naquele dia.
            var last = person.DiedAt is { } diedAt ? new GameTime(diedAt).Day : person.DeathCause is null ? today : 1;
            var lived = Math.Max(0, last - birthDay);
            return person with { AgeFromDay = last - (lived * DaysPerYearOfLife / DaysPerYearOfLifeInVersion2) };
        }
    }

    private sealed record Envelope
    {
        public required int Version { get; init; }

        public required JsonElement Game { get; init; }
    }
}
