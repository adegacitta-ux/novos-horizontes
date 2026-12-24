using System.Text.Json;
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

    public static Scenario ParseScenario(string json) => Parse<Scenario>(json);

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
