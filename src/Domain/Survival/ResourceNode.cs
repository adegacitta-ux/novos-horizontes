using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>A idade de uma árvore. As outras fontes são sempre <see cref="Adult"/>.</summary>
public enum TreeStage
{
    Adult,

    /// <summary>Cortada até o fim. Só vira mata de novo com semente por perto ou com uma muda plantada.</summary>
    Stump,
    Seedling,

    /// <summary>Já dá um pouco de madeira, mas o grupo poupa; só a ordem direta do fundador a derruba.</summary>
    Young,
}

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

    /// <summary>Só muda nas árvores: a muda nasce perto do toco, nunca no lugar dele.</summary>
    public GridPosition Position { get; internal set; }

    public TreeStage Stage { get; internal set; }

    /// <summary>Unidades disponíveis. Sem significado para fontes inesgotáveis.</summary>
    public int Amount { get; internal set; }

    /// <summary>Se a muda foi plantada por alguém; ela cresce mais depressa até virar adulta.</summary>
    public bool IsPlanted { get; internal set; }

    /// <summary>Só nos cardumes: caiu tanto que o jogo avisou, e ainda não se recuperou.</summary>
    public bool IsThin { get; internal set; }

    /// <summary>Quanto havia na meia-noite retrasada, para saber a tendência.</summary>
    internal int AmountBefore { get; set; }

    internal int AmountAtMidnight { get; set; }

    internal int RegrowProgress { get; set; }
}
