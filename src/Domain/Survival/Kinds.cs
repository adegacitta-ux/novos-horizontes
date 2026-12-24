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

public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

public enum NodeKind
{
    FreshWater,
    BerryBush,
    Tree,
}

public enum BuildingKind
{
    /// <summary>Barraca de uma pessoa.</summary>
    Tent,

    /// <summary>Armazém central, onde fica o que o grupo divide.</summary>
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

/// <summary>Ação em andamento. <paramref name="TargetId"/> é a fonte ou a construção, conforme o tipo.
/// <paramref name="ForHome"/> marca o trabalho por conta própria, na barraca de quem o faz.</summary>
public sealed record Order(
    OrderKind Kind, World.GridPosition? Cell = null, int? TargetId = null, bool ForHome = false);
