using System.Security.Cryptography;
using System.Text;

namespace NovosHorizontes.Infrastructure;

/// <summary>
/// Identidade determinística dos arquivos de conteúdo que definem uma campanha.
/// Os caminhos expostos são absolutos apenas para permitir que o carregador use o mesmo mapa.
/// </summary>
public sealed class ContentIdentity
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private ContentIdentity(string tag, string mapPath, IReadOnlyList<ContentFileIdentity> files)
    {
        Tag = tag;
        MapPath = mapPath;
        Files = files;
    }

    public string Tag { get; }

    public string MapPath { get; }

    public IReadOnlyList<ContentFileIdentity> Files { get; }

    /// <summary>
    /// Calcula a identidade a partir de data/rules/survival.json, do cenário informado
    /// e do mapa nomeado pelo cenário. O mapa fica em data/maps e é resolvido relativamente
    /// ao diretório do cenário, sem procurar alternativas.
    /// </summary>
    public static ContentIdentity Create(string dataRoot, string scenarioRelativePath, string mapName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioRelativePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(mapName);

        var root = Path.GetFullPath(dataRoot);
        var scenarioPath = ResolveInsideRoot(root, scenarioRelativePath, "cenário");
        var scenarioDirectory = Path.GetDirectoryName(scenarioPath)
            ?? throw new InvalidDataException("O cenário não tem diretório pai.");

        if (Path.IsPathRooted(mapName) || mapName is "." or ".." ||
            mapName.Contains('/') || mapName.Contains('\\'))
        {
            throw new InvalidDataException($"Nome de mapa inválido: {mapName}");
        }

        var mapPath = ResolveInsideRoot(
            root,
            Path.GetRelativePath(root, Path.Combine(scenarioDirectory, "..", "maps", mapName + ".txt")),
            "mapa");

        var entries = new[]
        {
            ReadEntry(root, ResolveInsideRoot(root, Path.Combine("rules", "survival.json"), "regras")),
            ReadEntry(root, scenarioPath),
            ReadEntry(root, mapPath),
        }.OrderBy(entry => entry.Path, StringComparer.Ordinal).ToArray();

        var manifest = new StringBuilder();
        foreach (var entry in entries)
        {
            manifest.Append(entry.Path).Append('\\t').Append(entry.Sha256).Append('\\n');
        }

        var manifestHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(manifest.ToString()))).ToLowerInvariant();

        return new ContentIdentity($"content-v1:{manifestHash}", mapPath, entries);
    }

    private static string ResolveInsideRoot(string root, string relativePath, string description)
    {
        if (Path.IsPathRooted(relativePath))
        {
            throw new InvalidDataException($"O caminho de {description} deve ser relativo à raiz de conteúdo.");
        }

        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        var relative = Path.GetRelativePath(root, fullPath);
        if (relative == "." || relative == ".." ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            Path.IsPathRooted(relative))
        {
            throw new InvalidDataException($"O caminho de {description} escapa da raiz de conteúdo: {relativePath}");
        }

        return fullPath;
    }

    private static ContentFileIdentity ReadEntry(string root, string fullPath)
    {
        var bytes = File.ReadAllBytes(fullPath);
        string text;
        try
        {
            text = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException error)
        {
            throw new InvalidDataException($"O arquivo não contém UTF-8 válido: {fullPath}", error);
        }

        // O BOM é metadado de codificação, não conteúdo. Só o BOM inicial é removido.
        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        // Converter CRLF para LF; preservar LF, CR isolado e todas as quebras finais.
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        var normalizedBytes = Encoding.UTF8.GetBytes(normalized);
        var hash = Convert.ToHexString(SHA256.HashData(normalizedBytes)).ToLowerInvariant();
        var relativePath = Path.GetRelativePath(root, fullPath).Replace('\\', '/');
        return new ContentFileIdentity(relativePath, hash);
    }
}

/// <summary>Hash SHA-256 normalizado de um arquivo incluído na identidade de conteúdo.</summary>
public sealed record ContentFileIdentity(string Path, string Sha256);
