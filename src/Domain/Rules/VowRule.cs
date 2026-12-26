namespace NovosHorizontes.Domain.Rules;

/// <summary>A promessa para quem vem depois e o casco do naufrágio.</summary>
public sealed record VowRule
{
    /// <summary>Hora do dia em que o grupo, já junto do fogo, fala do que deixar.</summary>
    public required int Hour { get; init; }

    /// <summary>Dias de assentamento antes da primeira conversa.</summary>
    public required int DaysSettled { get; init; }

    /// <summary>Dias sem voltar ao assunto depois de um "ainda não".</summary>
    public required int DaysAfterNo { get; init; }

    /// <summary>Confiança que a promessa traz, e a mais para quem ela toca de perto.</summary>
    public required int Trust { get; init; }

    public required int TrustOfTouched { get; init; }

    /// <summary>Confiança que se perde quando a palavra não vale.</summary>
    public required int BrokenTrust { get; init; }

    public required int BrokenTrustOfTouched { get; init; }

    /// <summary>Quantas pessoas trabalham ao mesmo tempo no casco.</summary>
    public required int WreckHands { get; init; }

    public void Validate()
    {
        if (Hour is < 17 or > 22 || DaysSettled < 1 || DaysAfterNo < 1 || WreckHands < 1
            || Trust < 0 || TrustOfTouched < 0 || BrokenTrust < 0 || BrokenTrustOfTouched < 0)
        {
            throw new ArgumentException("Regras da promessa fora dos limites.");
        }
    }
}
