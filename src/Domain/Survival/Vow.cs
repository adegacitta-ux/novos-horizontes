using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O que a vila pode prometer a quem vem depois. Cada uma sai de algo que aconteceu.</summary>
public enum VowKind
{
    /// <summary>A mata fica de pé.</summary>
    Forest,

    /// <summary>O casco fica na praia.</summary>
    Wreck,

    /// <summary>Quem chega é recebido.</summary>
    OpenDoor,

    /// <summary>Ninguém morre de fome aqui.</summary>
    Table,
}

public enum VowState
{
    Standing,
    Broken,
}

/// <summary>Uma promessa sem prazo, gravada em um lugar da vila.</summary>
/// <param name="Place">Onde está a tábua gravada.</param>
/// <param name="BrokenAt">Quando a palavra deixou de valer.</param>
public sealed record Vow(VowKind Kind, long Minute, int PersonId, GridPosition Place, VowState State = VowState.Standing, long? BrokenAt = null);

/// <summary>O que houve com o casco do barco depois do naufrágio.</summary>
/// <param name="IsBreaking">Se quem lidera mandou tirar as tábuas.</param>
/// <param name="Workers">Quem trabalhou nele, na ordem em que chegou.</param>
/// <param name="GoneAt">Quando saiu a última tábua.</param>
public sealed record WreckRecord(bool IsBreaking = false, long? GoneAt = null)
{
    public IReadOnlyList<int> Workers { get; init; } = [];
}
