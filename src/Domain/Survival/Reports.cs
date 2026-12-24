namespace NovosHorizontes.Domain.Survival;

public enum EventKind
{
    /// <summary>Um desafio começa no dia seguinte.</summary>
    ChallengeAnnounced,
    ChallengeStarted,
    PersonDied,
    BuildingCompleted,
    NodeDepleted,

    /// <summary>Alguém parou para descansar pela primeira vez; ensina o cansaço.</summary>
    FirstBreak,
    SeasonStarted,
    RainStarted,
    CraftingLearned,
    ToolCrafted,
    ToolBroke,
    HuntingLearned,
    AnimalCaught,
    HunterHurt,

    /// <summary>Resta só um casal da espécie.</summary>
    SpeciesScarce,

    /// <summary>A espécie não tem mais como se reproduzir.</summary>
    SpeciesDoomed,
    WolvesAnnounced,
    WolvesCame,
    WolfBite,
    WolfScared,
    WolfStole,
    FireWentOut,
    DecisionMade,

    /// <summary>O inverno começa no dia seguinte.</summary>
    WinterNear,
}

/// <summary>Fato registrado no histórico. Os campos opcionais dependem do tipo.</summary>
public sealed record GameEvent(
    EventKind Kind,
    long Minute,
    int? PersonId = null,
    NeedKind? Need = null,
    BuildingKind? Building = null,
    NodeKind? Node = null,
    Season? Season = null,
    ToolKind? Tool = null,
    AnimalKind? Animal = null,
    int Amount = 0,
    DilemmaChoice? Choice = null);

public enum AlertKind
{
    /// <summary>Uma necessidade de alguém zerou e a saúde está caindo.</summary>
    PersonInDanger,
    OutOfStock,
    LowStock,
    NotEnoughShelter,
    StorageFull,

    /// <summary>A única ferramenta de um tipo está perto de quebrar, e nenhuma outra está na fila.</summary>
    ToolWorn,

    /// <summary>A madeira do estoque não mantém a fogueira acesa a noite toda.</summary>
    NotEnoughFirewood,

    /// <summary>No outono, algo ainda falta para atravessar o inverno; pele quer dizer roupa quente.</summary>
    NotReadyForWinter,

    /// <summary>Alguém esfriou e ainda dá tempo de agir.</summary>
    PersonCold,
}

/// <summary>Problema atual, calculado a partir do estado.</summary>
public sealed record Alert(
    AlertKind Kind,
    int? PersonId = null,
    NeedKind? Need = null,
    ResourceKind? Resource = null,
    int Amount = 0,
    ToolKind? Tool = null,
    int Target = 0)
{
    public bool IsCritical => Kind is AlertKind.PersonInDanger or AlertKind.OutOfStock;
}

public enum CommandResult
{
    Ok,
    GameOver,
    NotAvailableYet,
    InvalidPlace,
    NotEnoughWood,
    NotEnoughStone,
    NotEnoughFood,
    NeedsWorkbench,
    NeedsTool,
    NeedsWeapon,
    NotEnoughHide,
    EnoughAlready,
    QueueFull,
    Unreachable,
    NothingToDo,
    AlreadyBuilt,
    NotYours,
    InvalidTarget,
}
