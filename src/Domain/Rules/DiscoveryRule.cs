namespace NovosHorizontes.Domain.Rules;

/// <summary>O ritmo das descobertas do primeiro ano.</summary>
public sealed record DiscoveryRule
{
    /// <summary>A que distância, em células, alguém repara em um objeto e vai olhar.</summary>
    public required int SeesWithin { get; init; }

    /// <summary>Dias até alguém sem trabalho ir ver de propósito o que ninguém achou de passagem.</summary>
    public required int DaysUntilSought { get; init; }

    /// <summary>A que distância do acampamento, no mínimo, está a tábua de quem viveu aqui antes.</summary>
    public required int BoardFromCamp { get; init; }

    /// <summary>Dias a mais que a conversa sobre a promessa da vila espera por essa tábua.</summary>
    public required int VowWaitsDays { get; init; }

    /// <summary>Quanto do casco precisa sair, em porcentagem, para a tábua da proa se soltar.</summary>
    public required int ProwLoosePercent { get; init; }

    public void Validate()
    {
        if (SeesWithin < 1 || DaysUntilSought < 1 || BoardFromCamp < 3 || VowWaitsDays < 0 || ProwLoosePercent is < 1 or > 100)
        {
            throw new ArgumentException("Regras das descobertas fora dos limites.");
        }
    }
}
