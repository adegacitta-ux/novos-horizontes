namespace NovosHorizontes.Domain.Survival;

public enum ToolKind
{
    Axe,
    Hammer,
    Bucket,
    Basket,
    FishingRod,
    Net,
}

/// <summary>Ferramenta do grupo. Quem começa um trabalho pega uma livre; ela se desgasta e um dia quebra.</summary>
public sealed class Tool
{
    internal Tool(int id, ToolKind kind, int usesLeft)
    {
        Id = id;
        Kind = kind;
        UsesLeft = usesLeft;
    }

    public int Id { get; }

    public ToolKind Kind { get; }

    public int UsesLeft { get; internal set; }

    /// <summary>Quem está usando a ferramenta agora.</summary>
    public int? HolderId { get; internal set; }
}

/// <summary>Ferramenta sendo fabricada, com o material já pago.</summary>
public sealed class CraftJob
{
    internal CraftJob(int id, ToolKind kind, int workDone)
    {
        Id = id;
        Kind = kind;
        WorkDone = workDone;
    }

    public int Id { get; }

    public ToolKind Kind { get; }

    public int WorkDone { get; internal set; }
}
