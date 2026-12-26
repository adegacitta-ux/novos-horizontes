namespace NovosHorizontes.Domain.Rules;

/// <summary>Como um cardume responde à pesca. As porcentagens de peixe são da capacidade do ponto.</summary>
public sealed record ShoalRule
{
    /// <summary>Ritmo de volta com metade do cardume, em relação a <see cref="NodeRule.RegrowMinutes"/>: é o melhor que existe.</summary>
    public required int BestRegrowPercent { get; init; }

    /// <summary>Ritmo mínimo de volta, mesmo sem nenhum peixe: sempre chega algum do mar.</summary>
    public required int LeastRegrowPercent { get; init; }

    /// <summary>Daqui para cima, a pesca rende tudo.</summary>
    public required int FullCatchAbove { get; init; }

    /// <summary>Quanto rende a pesca quando quase não há peixe.</summary>
    public required int LeastCatchPercent { get; init; }

    /// <summary>Daqui para baixo, o cardume está ralo, e o jogo avisa.</summary>
    public required int ThinBelow { get; init; }

    /// <summary>Um cardume ralo só deixa de ser ralo ao voltar a isto.</summary>
    public required int RecoveredAt { get; init; }

    internal void Validate()
    {
        if (LeastRegrowPercent < 1 || BestRegrowPercent < LeastRegrowPercent || LeastCatchPercent is < 1 or > 100
            || FullCatchAbove is < 1 or > 100 || ThinBelow < 0 || RecoveredAt <= ThinBelow || RecoveredAt > 100)
        {
            throw new InvalidDataException("Regra dos cardumes inválida.");
        }
    }
}
