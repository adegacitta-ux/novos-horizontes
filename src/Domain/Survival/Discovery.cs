using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O que a vila descobre sobre o barco e sobre a ilha. Cada uma nasce de um fato da partida, nunca de uma data.</summary>
public enum DiscoveryKind
{
    /// <summary>O papel dos náufragos, igual ao que o grupo assinou e com data mais nova.</summary>
    Paper,

    /// <summary>O nome que o barco tinha antes, por baixo da tinta.</summary>
    OldName,

    /// <summary>Os caixotes que embarcaram vazios: contado por quem os carregou ou, sem essa pessoa, por um caixote.</summary>
    Crates,

    /// <summary>A tábua de quem viveu na ilha antes, com lenha seca do lado.</summary>
    OldBoard,

    /// <summary>Quem procurava alguém achou o nome na tábua.</summary>
    Brother,
}

/// <summary>Uma descoberta. O texto que ela guarda é da apresentação; aqui fica quem, quando e onde.</summary>
/// <param name="Minute">Quando passou a existir para ser achada.</param>
/// <param name="Place">Onde está o objeto ou, em uma conversa, onde ela aconteceu.</param>
/// <param name="FoundAt">Nulo enquanto ninguém a viu.</param>
/// <param name="PersonId">Quem achou, contou ou reconheceu.</param>
/// <param name="OtherId">Quem ouviu.</param>
/// <param name="IsTold">Se foi contada por alguém, e não achada: não há objeto no mapa.</param>
public sealed record Discovery(
    DiscoveryKind Kind, long Minute, GridPosition Place, long? FoundAt = null, int? PersonId = null, int? OtherId = null, bool IsTold = false)
{
    public bool HasObject => !IsTold && Kind != DiscoveryKind.Brother;
}
