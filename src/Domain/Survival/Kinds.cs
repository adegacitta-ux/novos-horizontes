namespace NovosHorizontes.Domain.Survival;

public enum ResourceKind
{
    Water,
    Food,
    Wood,
}

public enum NeedKind
{
    Water,
    Food,
    Shelter,
}

public enum NodeKind
{
    FreshWater,
    BerryBush,
    Tree,
}

public enum BuildingKind
{
    Shelter,
    Storehouse,
}

/// <summary>Tarefa que o jogador dá a um habitante; ele escolhe sozinho onde cumpri-la.</summary>
public enum Assignment
{
    None,
    Water,
    Food,
    Wood,
    Build,
}

public enum OrderKind
{
    Move,
    Gather,
    Deposit,
    Build,
    Rest,
}

/// <summary>Ação em andamento. <paramref name="TargetId"/> é a fonte ou a construção, conforme o tipo.</summary>
public sealed record Order(OrderKind Kind, World.GridPosition? Cell = null, int? TargetId = null);
