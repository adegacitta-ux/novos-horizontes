namespace NovosHorizontes.Domain.Rules;

/// <summary>O casamento junto da fogueira: quando é, quanto dura e o que deixa em quem foi.</summary>
public sealed record WeddingRule
{
    /// <summary>Hora em que o casal e os convidados começam a se juntar.</summary>
    public required int Hour { get; init; }

    /// <summary>Minutos de espera por quem ainda está a caminho; depois disso, fica para outro dia.</summary>
    public required int GatherMinutes { get; init; }

    /// <summary>Minutos em que os dois ficam frente a frente, de mãos dadas.</summary>
    public required int VowMinutes { get; init; }

    /// <summary>Minutos de festa depois dos votos.</summary>
    public required int FeastMinutes { get; init; }

    /// <summary>Dias em que se tenta juntar todos. Passados eles, os dois se casam sem festa.</summary>
    public required int TriesDays { get; init; }

    /// <summary>Quanto quem foi se aproxima de cada um dos dois.</summary>
    public required int GuestAffinity { get; init; }

    /// <summary>Quanto a festa vale de lazer.</summary>
    public required int Leisure { get; init; }

    internal bool IsValid => Hour is > 0 and < 24 && GatherMinutes > 0 && VowMinutes > 0 && FeastMinutes > 0 && TriesDays > 0
        && GuestAffinity >= 0 && Leisure >= 0;
}
