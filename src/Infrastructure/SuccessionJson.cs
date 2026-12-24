using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Infrastructure;

/// <summary>Lê <c>data/rules/succession.json</c>.</summary>
public static class SuccessionJson
{
    public static SuccessionRule ParseRules(string json)
    {
        var rule = GameJson.Parse<SuccessionRule>(json);
        rule.Validate();
        return rule;
    }
}
