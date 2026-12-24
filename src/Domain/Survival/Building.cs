using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Construção pronta ou em obra.</summary>
public sealed class Building
{
    internal Building(int id, BuildingKind kind, GridPosition position)
    {
        Id = id;
        Kind = kind;
        Position = position;
    }

    public int Id { get; }

    public BuildingKind Kind { get; }

    public GridPosition Position { get; }

    public int WorkDone { get; internal set; }

    public bool IsComplete { get; internal set; }
}
