using System.Text.Json;
using System.Text.Json.Nodes;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Infrastructure;

/// <summary>
/// Partida salva em um arquivo JSON com versão de formato. Ao mudar o formato, aumente
/// <see cref="CurrentVersion"/> e converta as versões antigas em <see cref="Parse"/>.
/// </summary>
public sealed class SaveFile(string path)
{
    public const int CurrentVersion = 3;

    /// <summary>Até a versão 2, um ano de vida durava uma estação.</summary>
    private const int DaysPerYearOfLifeInVersion2 = 3;

    private const int DaysPerYearOfLife = 12;

    private readonly string _backupPath = path + ".bak";

    public bool Exists => File.Exists(path) || File.Exists(_backupPath);

    /// <summary>Grava em um arquivo temporário e troca no fim, para uma falha não destruir o save anterior.</summary>
    public void Write(ColonySnapshot snapshot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, Serialize(snapshot));
        if (File.Exists(path))
        {
            File.Move(path, _backupPath, overwrite: true);
        }

        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>Lê o save e, se ele estiver ausente ou danificado, a cópia anterior.</summary>
    public ColonySnapshot Read()
    {
        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (Exception error) when (
            error is FormatException or FileNotFoundException && File.Exists(_backupPath))
        {
            return Parse(File.ReadAllText(_backupPath));
        }
    }

    public static string Serialize(ColonySnapshot snapshot) =>
        new JsonObject
        {
            ["version"] = CurrentVersion,
            ["game"] = JsonSerializer.SerializeToNode(snapshot, GameJson.Options),
        }.ToJsonString();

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

        if (envelope.Version != CurrentVersion)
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
