using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Infrastructure;

/// <summary>Lê os arquivos JSON de <c>data/</c>.</summary>
public static class GameJson
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        ReadCommentHandling = JsonCommentHandling.Skip,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        RespectNullableAnnotations = true,
    };

    public static GameRules ParseRules(string json)
    {
        var rules = Parse<GameRules>(json);
        rules.Validate();
        return rules;
    }

    /// <summary>
    /// Lê um cenário. Com <c>extends</c>, ele só traz o que muda em relação a outro: cada propriedade que ele tem toma o
    /// lugar da mesma propriedade do outro, inteira.
    /// </summary>
    /// <param name="read">Dá o texto de um cenário pelo nome.</param>
    public static Scenario ParseScenario(string json, Func<string, string>? read = null) =>
        ReadObject(json)["extends"]?.GetValue<string>() is { } name
            ? Parse<Scenario>(Extend(json, (read ?? throw new FormatException($"Falta o cenário {name}."))(name)))
            : Parse<Scenario>(json);

    private static string Extend(string json, string basis)
    {
        var whole = ReadObject(basis);
        foreach (var (key, value) in ReadObject(json).Where(p => p.Key != "extends"))
        {
            whole[key] = value?.DeepClone();
        }

        return whole.ToJsonString();
    }

    private static JsonObject ReadObject(string json)
    {
        try
        {
            return JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }) as JsonObject
                ?? throw new FormatException("O cenário precisa ser um objeto.");
        }
        catch (JsonException error)
        {
            throw new FormatException($"JSON inválido: {error.Message}", error);
        }
    }

    internal static T Parse<T>(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options)
                ?? throw new FormatException("O arquivo está vazio.");
        }
        catch (JsonException error)
        {
            throw new FormatException($"JSON inválido: {error.Message}", error);
        }
    }
}
