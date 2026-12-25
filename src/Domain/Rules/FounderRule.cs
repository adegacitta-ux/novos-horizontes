namespace NovosHorizontes.Domain.Rules;

/// <summary>Quem lidera sem ordem do jogador.</summary>
public sealed record FounderRule
{
    /// <summary>Minutos de jogo parado, de dia, até procurar algo útil.</summary>
    public required int HelpAfterMinutes { get; init; }

    internal void Validate()
    {
        if (HelpAfterMinutes < 1)
        {
            throw new InvalidDataException("Regra da espera do fundador inválida.");
        }
    }
}
