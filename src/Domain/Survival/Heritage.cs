namespace NovosHorizontes.Domain.Survival;

/// <summary>Como a vila contou às crianças de onde veio.</summary>
public enum TaleKind
{
    /// <summary>O papel, os caixotes vazios e o nome trocado, como foram.</summary>
    Truth,

    /// <summary>Uma viagem em busca de terra boa, sem a mentira de quem os mandou.</summary>
    Pretty,
}

/// <summary>A versão que ficou.</summary>
/// <param name="ChildId">Quem perguntou.</param>
/// <param name="TellerId">Quem respondeu.</param>
/// <param name="UncoveredAt">Quando alguém que cresceu com a versão bonita achou a verdade.</param>
public sealed record Tale(TaleKind Kind, long Minute, int ChildId, int TellerId, long? UncoveredAt = null, int? UncoveredById = null);

/// <summary>De onde vem a opinião de alguém. Cada uma aponta para um fato da vida da pessoa.</summary>
public enum ConvictionKind
{
    /// <summary>Perdeu alguém da família para a fome.</summary>
    Hunger,

    /// <summary>Viveu um inverno de comida racionada.</summary>
    Rationing,

    /// <summary>Foi recebido aqui, ou quem o criou foi.</summary>
    Welcome,

    /// <summary>Tem olho para a mata.</summary>
    Forest,

    /// <summary>Veio no Constância.</summary>
    Boat,

    /// <summary>Cresceu sabendo da mentira do papel.</summary>
    Truth,

    /// <summary>Cresceu com a versão bonita.</summary>
    Believer,

    /// <summary>Descobriu que a versão que ouviu era outra.</summary>
    Deceived,

    /// <summary>Não perdoou quem fez a promessa.</summary>
    Grudge,

    /// <summary>É filho, par ou amigo de quem a fez.</summary>
    Loyalty,

    /// <summary>Cresceu em uma família conhecida por esse valor.</summary>
    Upbringing,
}

/// <summary>Um fato da vida que pesa no que a pessoa pensa.</summary>
/// <param name="OtherId">Quem mais fez parte dele.</param>
/// <param name="Day">O dia, quando ele tem um.</param>
public sealed record Conviction(ConvictionKind Kind, int? OtherId = null, int? Day = null);

/// <summary>O que a pessoa faria com a promessa, e por quê.</summary>
public sealed record VowOpinion(VowTurnKind Leaning, Conviction Cause);

/// <summary>Pelo que uma família é lembrada. Cada valor é a soma de fatos, e não um número que sobe sozinho.</summary>
public enum FamilyValue
{
    /// <summary>Quem foi recebido e quem foi mandado embora.</summary>
    Hospitality,

    /// <summary>A mata poupada e a mata derrubada.</summary>
    Forest,

    /// <summary>As promessas cumpridas e as quebradas.</summary>
    Word,

    /// <summary>A comida dividida e quem morreu sem ela.</summary>
    Sharing,

    /// <summary>O que passou de uma pessoa para outra: ofícios e lugares.</summary>
    Teaching,
}

/// <summary>Os fatos de um valor, a favor e contra, com o dia do último.</summary>
public sealed record ValueRecord(FamilyValue Value, int For, int Against, int LastDay);
