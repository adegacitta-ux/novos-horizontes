namespace NovosHorizontes.Domain.Rules;

/// <summary>Quando os moradores do assentamento propõem a próxima obra.</summary>
public sealed record ProposalRule
{
    /// <summary>Hora em que alguém vem falar, uma vez por dia.</summary>
    public required int Hour { get; init; }

    /// <summary>Dias sem voltar ao assunto depois de um "agora não".</summary>
    public required int DaysAfterNo { get; init; }

    /// <summary>Com um recurso a partir desta parte do que cabe, em porcentagem, já se pensa em outro armazém.</summary>
    public required int FullPercent { get; init; }

    /// <summary>Confiança que quem propôs ganha ao ver a obra pronta.</summary>
    public required int Trust { get; init; }

    /// <summary>Até que distância do acampamento o grupo procura lugar.</summary>
    public required int Reach { get; init; }

    public void Validate()
    {
        if (Hour is < 6 or > 17 || DaysAfterNo < 1 || FullPercent is < 1 or > 100 || Trust < 0 || Reach < 3)
        {
            throw new ArgumentException("Regras das propostas fora dos limites.");
        }
    }
}
