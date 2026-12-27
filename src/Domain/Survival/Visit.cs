namespace NovosHorizontes.Domain.Survival;

/// <summary>O que um visitante pesa para decidir se fica.</summary>
public enum VisitCause
{
    PlentyOfFood,
    LittleFood,
    HappyPeople,
    UnhappyPeople,

    /// <summary>Deu-se bem com alguém daqui.</summary>
    GoodCompany,

    /// <summary>Estranhou-se com alguém daqui.</summary>
    BadCompany,

    /// <summary>Há uma roda de conversa.</summary>
    Circle,

    /// <summary>Há moradores sem barraca.</summary>
    Homeless,
    RecentDeath,
    CastawaysHelped,
    CastawaysRefused,

    /// <summary>Já mora gente demais para o tamanho do lugar.</summary>
    Crowded,

    /// <summary>No último inverno a comida mal chegou para quem já mora aqui.</summary>
    LeanWinter,

    /// <summary>A própria pessoa procura onde ficar.</summary>
    WantsRoots,

    /// <summary>A própria pessoa gosta de viajar.</summary>
    LikesToTravel,

    /// <summary>Resta tão pouca gente que cada mão faz diferença.</summary>
    FewPeople,
}

/// <summary>Peso de uma causa na vontade de ficar: positivo atrai, negativo afasta.</summary>
public sealed record VisitFactor(VisitCause Cause, int Amount, int? PersonId = null);

/// <summary>
/// O barco de passagem. Aparece no horizonte antes de <paramref name="LandsAt"/> e parte em
/// <paramref name="LeftAt"/>, nulo enquanto espera na praia.
/// </summary>
public sealed record PassingBoat(long LandsAt, long? LeftAt = null);
