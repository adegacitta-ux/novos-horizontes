using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Fonte de recurso no mapa.</summary>
public sealed class ResourceNode
{
    internal ResourceNode(int id, NodeKind kind, GridPosition position, int amount)
    {
        Id = id;
        Kind = kind;
        Position = position;
        Amount = amount;
        AmountBefore = amount;
        AmountAtMidnight = amount;
    }

    public int Id { get; }

    public NodeKind Kind { get; }

    public GridPosition Position { get; }

    /// <summary>Unidades disponíveis. Sem significado para fontes inesgotáveis.</summary>
    public int Amount { get; internal set; }

    /// <summary>Se alguém plantou uma muda aqui; ela cresce mais depressa.</summary>
    public bool IsPlanted { get; internal set; }

    /// <summary>Só nos cardumes: caiu tanto que o jogo avisou, e ainda não se recuperou.</summary>
    public bool IsThin { get; internal set; }

    /// <summary>Quanto havia na meia-noite retrasada, para saber a tendência.</summary>
    internal int AmountBefore { get; set; }

    internal int AmountAtMidnight { get; set; }

    internal int RegrowProgress { get; set; }
}
