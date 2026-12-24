using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Succession;

/// <summary>As regras de sucessão que vão com o jogo.</summary>
internal static class SuccessionData
{
    public static SuccessionRule Rule { get; } = SuccessionJson.ParseRules(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "rules", "succession.json")));
}
