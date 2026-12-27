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

    /// <summary>Quem veio depois a deixou de lado, em voz alta.</summary>
    Abandoned,

    /// <summary>O que ela guardava já não existe. Não é culpa de quem a recebeu.</summary>
    Impossible,
}

/// <summary>O que quem herdou fez com a promessa.</summary>
public enum VowTurnKind
{
    Kept,

    /// <summary>A palavra encolhe para o que dá para cumprir, e continua podendo ser conferida.</summary>
    Adapted,
    Abandoned,
    Impossible,
}

/// <summary>A resposta de um líder à promessa que recebeu.</summary>
/// <param name="PersonId">Quem liderava.</param>
/// <param name="Amount">Na mata adaptada, quantas árvores estavam de pé no dia: metade delas é o limite.</param>
public sealed record VowTurn(VowTurnKind Kind, long Minute, int PersonId, int Amount = 0);

/// <summary>Uma promessa sem prazo, gravada em um lugar da vila.</summary>
/// <param name="Place">Onde está a tábua gravada.</param>
/// <param name="BrokenAt">Quando a palavra deixou de valer.</param>
public sealed record Vow(VowKind Kind, long Minute, int PersonId, GridPosition Place, VowState State = VowState.Standing, long? BrokenAt = null)
{
    /// <summary>O que cada herdeiro fez com ela, na ordem.</summary>
    public IReadOnlyList<VowTurn> Turns { get; init; } = [];

    /// <summary>Se vale a versão mais curta, que um herdeiro propôs.</summary>
    public bool IsAdapted => Turns.Any(t => t.Kind == VowTurnKind.Adapted);

    /// <summary>A última vez que alguém falou dela: ao gravar, ao herdar ou ao faltar.</summary>
    public long LastMinute => BrokenAt ?? (Turns.Count > 0 ? Turns[^1].Minute : Minute);

    /// <summary>A lista conta pelo conteúdo, e não por ser o mesmo objeto.</summary>
    public bool Equals(Vow? other) => other is not null
        && (Kind, Minute, PersonId, Place, State, BrokenAt) == (other.Kind, other.Minute, other.PersonId, other.Place, other.State, other.BrokenAt)
        && Turns.SequenceEqual(other.Turns);

    public override int GetHashCode() => HashCode.Combine(Kind, Minute, PersonId, Place, State, BrokenAt, Turns.Count);
}

/// <summary>O que houve com o casco do barco depois do naufrágio.</summary>
/// <param name="IsBreaking">Se quem lidera mandou tirar as tábuas.</param>
/// <param name="Workers">Quem trabalhou nele, na ordem em que chegou.</param>
/// <param name="GoneAt">Quando saiu a última tábua.</param>
public sealed record WreckRecord(bool IsBreaking = false, long? GoneAt = null)
{
    public IReadOnlyList<int> Workers { get; init; } = [];
}
