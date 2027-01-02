namespace NovosHorizontes.Domain.Survival;

/// <summary>O que aumenta o perigo de um serviço pesado. Todas dependem de escolha: descansar, ensinar, consertar, esperar.</summary>
public enum RiskCause
{
    /// <summary>Não sabe o serviço, e ninguém ensina ao lado.</summary>
    Novice,

    /// <summary>Está sem fôlego.</summary>
    Tired,

    /// <summary>Acordou sem ânimo.</summary>
    LowSpirits,

    /// <summary>Chuva ou neve: tudo escorrega.</summary>
    Wet,

    /// <summary>A ferramenta está no fim.</summary>
    WornTool,

    /// <summary>A saúde está fraca.</summary>
    Unwell,

    /// <summary>Trabalha machucado.</summary>
    Hurt,
}

/// <param name="Goal">O serviço em que se machucou.</param>
/// <param name="Healed">Quanto já se recuperou.</param>
public sealed record Wound(bool IsGrave, Goal Goal, long Minute, int Healed = 0);
