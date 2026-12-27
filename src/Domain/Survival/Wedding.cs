namespace NovosHorizontes.Domain.Survival;

/// <summary>Um casamento combinado e ainda não terminado.</summary>
/// <param name="FirstId">Quem pediu.</param>
/// <param name="SecondId">Quem disse sim.</param>
/// <param name="AskedDay">Dia em que os dois combinaram.</param>
/// <param name="GathersAt">Minuto em que todos começaram a se juntar; nulo enquanto a hora não chega.</param>
/// <param name="VowsAt">Minuto em que os votos começaram; nulo até os dois estarem no lugar.</param>
public sealed record Wedding(int FirstId, int SecondId, int AskedDay, long? GathersAt = null, long? VowsAt = null)
{
    public bool Has(int personId) => personId == FirstId || personId == SecondId;
}

/// <summary>Em que parte está o casamento.</summary>
public enum WeddingStage
{
    /// <summary>Combinado, à espera do fim da tarde.</summary>
    Planned,

    /// <summary>O casal e os convidados vão para junto do fogo.</summary>
    Gathering,

    /// <summary>Os dois frente a frente, de mãos dadas.</summary>
    Vows,

    /// <summary>A festa.</summary>
    Feast,
}
