namespace NovosHorizontes.Domain.Survival;

/// <summary>Aptidões que mudam o rendimento no trabalho. Crescem com a prática.</summary>
public enum SkillKind
{
    /// <summary>Carregar água, cortar madeira e quebrar pedra.</summary>
    Strength,

    /// <summary>Construir e fabricar.</summary>
    Handcraft,

    /// <summary>Colher, pescar e caçar.</summary>
    Nature,
}

/// <summary>O que o assentamento busca. Cada morador escolhe a qual atender e de que jeito.</summary>
public enum Goal
{
    Water,
    Food,
    Wood,
    Stone,

    /// <summary>Peles para as roupas que faltam.</summary>
    Hides,

    /// <summary>Construções, consertos e fabricação de ferramentas.</summary>
    Works,

    /// <summary>Galinhas e porcos.</summary>
    Animals,

    /// <summary>A lavoura.</summary>
    Fields,

    /// <summary>Varrer a vila.</summary>
    Cleaning,
}

public enum PriorityLevel
{
    /// <summary>Ninguém trabalha nisso.</summary>
    Stopped,
    Low,
    Normal,
    High,
}

/// <summary>O que mais pesou na escolha de um morador, do mais forte ao mais fraco.</summary>
public enum ChoiceReason
{
    /// <summary>O estoque dura menos de um dia.</summary>
    Shortage,

    /// <summary>O jogador pediu prioridade alta.</summary>
    PlayerPriority,

    /// <summary>Preparação para o inverno.</summary>
    Winter,

    /// <summary>O estoque está abaixo da meta.</summary>
    BelowTarget,

    /// <summary>Há obra ou ferramenta para terminar.</summary>
    WorkToFinish,

    /// <summary>Os bichos precisam de alguém.</summary>
    AnimalsWaiting,

    /// <summary>A pessoa não confia no fundador e ignora as prioridades dele.</summary>
    OwnWill,

    /// <summary>É o ofício da pessoa.</summary>
    OwnTrade,

    /// <summary>A lavoura tem dia certo para cada trabalho.</summary>
    FieldWaiting,

    /// <summary>A vila está suja.</summary>
    LitterWaiting,
}

/// <summary>Escolha de trabalho de um morador, com o motivo que a interface mostra.</summary>
public sealed record WorkChoice(Goal Goal, ChoiceReason Reason, bool IsTalented);
