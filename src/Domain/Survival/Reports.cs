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
    ToolKind? Tool = null);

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
}

/// <summary>Problema atual, calculado a partir do estado.</summary>
public sealed record Alert(
    AlertKind Kind,
    int? PersonId = null,
    NeedKind? Need = null,
    ResourceKind? Resource = null,
    int Amount = 0,
    ToolKind? Tool = null)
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
    NeedsWorkbench,
    NeedsTool,
    QueueFull,
    Unreachable,
    NothingToDo,
    AlreadyBuilt,
    NotYours,
    InvalidTarget,
}
