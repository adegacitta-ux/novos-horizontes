using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Construção pronta ou em obra.</summary>
public sealed class Building
{
    internal Building(int id, BuildingKind kind, GridPosition position, int? ownerId)
    {
        Id = id;
        Kind = kind;
        Position = position;
        OwnerId = ownerId;
    }

    public int Id { get; }

    public BuildingKind Kind { get; }

    public GridPosition Position { get; }

    /// <summary>Dono da barraca; nulo para o que é do grupo.</summary>
    public int? OwnerId { get; internal set; }

    public int WorkDone { get; internal set; }

    public bool IsComplete { get; internal set; }
}
