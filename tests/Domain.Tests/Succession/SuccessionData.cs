using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Tests.Survival;

namespace NovosHorizontes.Domain.Tests.Succession;

/// <summary>As regras de sucessão que vão com o jogo.</summary>
internal static class SuccessionData
{
    public static SuccessionRule Rule => TestGame.Rules.Succession;
}
