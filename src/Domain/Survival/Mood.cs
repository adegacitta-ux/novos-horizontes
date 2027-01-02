namespace NovosHorizontes.Domain.Survival;

/// <summary>Humor de um morador, do melhor ao pior. Muda o rendimento e as escolhas dele.</summary>
public enum MoodLevel
{
    Content,
    Calm,
    Tense,
    Stressed,
}

/// <summary>O que mexe com o humor.</summary>
public enum MoodCause
{
    /// <summary>Muito trabalho e pouco lazer.</summary>
    Overwork,
    Thirst,
    Hunger,
    Cold,
    Homeless,
    Hurt,
    Grief,

    /// <summary>Alguém querido foi embora.</summary>
    Missing,
    Rival,
    CastawaysRefused,
    Rationing,

    /// <summary>Dias curtos e escuros.</summary>
    Winter,
    Friend,
    Partner,
    Rested,
    CastawaysHelped,
    AteWell,

    /// <summary>A própria barraca tem goteira.</summary>
    LeakyTent,

    /// <summary>A casa passou a noite sem fogo.</summary>
    ColdHearth,

    /// <summary>A própria roupa está puída.</summary>
    WornClothes,

    /// <summary>Sempre a mesma comida.</summary>
    SameFood,
    VariedFood,

    /// <summary>O fundador cumpriu o que prometeu.</summary>
    WordKept,
    WordBroken,
    Feast,

    /// <summary>Foi punido na frente de todos.</summary>
    Punished,

    /// <summary>O ritmo apertado antes do inverno.</summary>
    Pushed,
    RestKept,

    /// <summary>A mata em volta está sendo derrubada.</summary>
    ForestLost,

    /// <summary>A própria barraca ajeitada; pesa por melhoria.</summary>
    CozyHome,

    /// <summary>Gostou de quem assumiu o comando.</summary>
    NewLeaderLiked,
    NewLeaderDoubted,

    /// <summary>Tem um ofício que é seu.</summary>
    OwnTrade,

    /// <summary>Comeu algo escolhido na banca.</summary>
    GoodMeal,

    /// <summary>O salário não veio.</summary>
    Unpaid,

    /// <summary>O negócio que era seu fechou.</summary>
    LostBusiness,

    /// <summary>A casa de quem lidera juntou quase todas as moedas.</summary>
    LeaderHoards,

    /// <summary>Faz sempre o serviço que ninguém quer.</summary>
    AlwaysBadWork,

    /// <summary>O chão da vila está sujo.</summary>
    DirtyVillage,

    /// <summary>Alguém passa a noite de vigia, e dá para dormir em paz.</summary>
    SafeNight,
}

/// <summary>Peso de uma causa no estresse: positivo piora, negativo alivia.</summary>
public sealed record MoodFactor(MoodCause Cause, int Amount, int? PersonId = null);

public enum BondKind
{
    None,
    Friends,
    Rivals,
    Couple,
}

/// <summary>Relação entre duas pessoas; a afinidade cresce ou cai com a convivência.</summary>
/// <param name="Grievance">O fato que uma não perdoa na outra; nulo sem mágoa e em rivalidades de partidas antigas.</param>
public sealed record Bond(int FirstId, int SecondId, int Affinity, BondKind Kind = BondKind.None, Grievance? Grievance = null)
{
    public bool Has(int personId) => FirstId == personId || SecondId == personId;

    public int Other(int personId) => FirstId == personId ? SecondId : FirstId;
}
