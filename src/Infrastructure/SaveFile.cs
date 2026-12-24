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
    public const int CurrentVersion = 1;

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
        if (envelope.Version != CurrentVersion)
        {
            throw new FormatException(
                $"Partida salva na versão {envelope.Version}; esta versão do jogo lê a {CurrentVersion}.");
        }

        return GameJson.Parse<ColonySnapshot>(envelope.Game.GetRawText());
    }

    private sealed record Envelope
    {
        public required int Version { get; init; }

        public required JsonElement Game { get; init; }
    }
}
