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
        Crop = kind == BuildingKind.Field ? new Crop() : null;
    }

    public int Id { get; }

    public BuildingKind Kind { get; }

    public GridPosition Position { get; internal set; }

    /// <summary>Dono da barraca; nulo para o que é do grupo.</summary>
    public int? OwnerId { get; internal set; }

    /// <summary>Quem divide a casa com o dono; nulo enquanto o casal ainda dorme em duas barracas.</summary>
    public int? PartnerId { get; internal set; }

    /// <summary>O que a moradia já é: barraca, cabana ou casa.</summary>
    public HomeStage Stage { get; internal set; }

    /// <summary>A etapa em obra, com a moradia ainda em uso; nula fora de obra.</summary>
    public HomeStage? Rebuild { get; internal set; }

    /// <summary>Se há trabalho de obra a fazer aqui, na primeira vez ou na moradia que cresce.</summary>
    public bool IsUnderWork => !IsComplete || Rebuild is not null;

    /// <summary>Se é a moradia desta pessoa.</summary>
    public bool Shelters(int personId) => OwnerId == personId || PartnerId == personId;

    public int WorkDone { get; internal set; }

    public bool IsComplete { get; internal set; }

    /// <summary>De 0, em ruínas, a 100, como nova.</summary>
    public int Condition { get; internal set; } = 100;

    /// <summary>Último dia em que os bichos deste cercado foram tratados.</summary>
    public int TendedDay { get; internal set; }

    /// <summary>Ovos à espera de quem vier tratar das galinhas.</summary>
    public int Eggs { get; internal set; }

    /// <summary>Último dia em que alguém ficou com os bichos por gosto.</summary>
    public int CaredDay { get; internal set; }

    /// <summary>O quanto a barraca já foi ajeitada: tapete, varal e canteiro.</summary>
    public int Comfort { get; internal set; }

    /// <summary>Trabalho já feito na próxima melhoria.</summary>
    public int ComfortWork { get; internal set; }

    /// <summary>Madeira que a casa comprou para cuidar da própria barraca.</summary>
    public int Wood { get; internal set; }

    /// <summary>A última noite, contada pelo dia em que começou, em que faltou lenha para o fogo desta casa.</summary>
    public int DarkDay { get; internal set; }

    /// <summary>Material já pago que ainda espera na pilha do estoque.</summary>
    public int WoodToCarry { get; internal set; }

    public int StoneToCarry { get; internal set; }

    /// <summary>Quem já trabalhou nesta obra, na ordem em que chegou.</summary>
    internal List<int> Builders { get; init; } = [];

    /// <summary>O que cresce no canteiro; nulo nas outras construções.</summary>
    public Crop? Crop { get; internal set; }

    /// <summary>De quem foi a ideia; nulo quando quem lidera mandou fazer por conta própria.</summary>
    public int? ProposedBy { get; internal set; }
}
