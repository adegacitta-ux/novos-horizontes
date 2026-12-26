namespace NovosHorizontes.Domain.Survival;

public enum ToolKind
{
    Axe,
    Hammer,
    Bucket,
    Basket,
    FishingRod,
    Net,
    Knife,
    Spear,

    /// <summary>Roupa de pele. Não é usada em turnos: fica com a pessoa e não se gasta.</summary>
    Coat,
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

    /// <summary>Quem está com a ferramenta ou, com <see cref="IsOnRack"/>, quem vem buscá-la.</summary>
    public int? HolderId { get; internal set; }

    /// <summary>Se quem a reservou ainda está a caminho do lugar das ferramentas.</summary>
    public bool IsOnRack { get; internal set; }

    /// <summary>Trabalho já feito no conserto; acima de zero, o material já foi pago.</summary>
    public int MendWork { get; internal set; }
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
