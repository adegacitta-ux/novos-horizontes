using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation;

public enum ThingKind
{
    Person,
    Animal,
    Building,
    Node,

    /// <summary>A fogueira e o que se guarda em volta dela; só existe uma.</summary>
    Camp,

    /// <summary>O barco em que o grupo chegou (0) ou o de quem está de visita (1).</summary>
    Boat,

    /// <summary>A tábua com a promessa da vila; só existe uma.</summary>
    Vow,

    /// <summary>Um objeto que conta algo do barco ou da ilha; o número é o <see cref="Domain.Survival.DiscoveryKind"/>.</summary>
    Discovery,

    /// <summary>O caminho dos lobos e a toca deles; só existe um.</summary>
    WolfTrail,

    /// <summary>A placa da rua com o nome de quem fundou a vila; só existe uma.</summary>
    StreetSign,
}

/// <summary>Algo do mundo que o jogador pode apontar e escolher, igual no 2D e no 3D.</summary>
public readonly record struct Thing(ThingKind Kind, int Id = 0);

/// <summary>O que está sob um ponto da tela: a coisa que se vê ali, se houver, e a célula dela ou do chão.</summary>
public readonly record struct Pick(GridPosition Cell, Thing? Thing = null);
