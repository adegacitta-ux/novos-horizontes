using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Tipos de fato da crônica. A ordem entra no arquivo salvo: tipos novos vão para o fim.</summary>
public enum ChronicleKind
{
    Arrival,
    SettlementFounded,
    Joined,
    Left,
    Died,
    Friends,
    Couple,
    Rivals,

    /// <summary>A primeira construção de um tipo.</summary>
    FirstBuilding,

    /// <summary>Uma escolha do jogador em um dilema.</summary>
    Choice,
    PromiseMade,
    PromiseKept,
    PromiseBroken,
    PromiseRefused,
    WinterEndured,

    /// <summary>O primeiro bicho de uma espécie no cercado.</summary>
    FirstTamed,
    Theft,
    Feast,
    Milestone,

    /// <summary>Um nascimento; os pais estão na pessoa.</summary>
    Born,
    HeirNamed,

    /// <summary>Alguém assumiu o comando no lugar de <c>OtherId</c>.</summary>
    LeaderChanged,

    /// <summary>Uma casa passou a viver de um ofício.</summary>
    TradeStarted,
    TradeLearned,
    TradeMastered,

    /// <summary>A primeira venda na banca, de uma casa para outra.</summary>
    FirstSale,

    BusinessOpened,
    BusinessInherited,
    BusinessClosed,

    /// <summary>Alguém contou de onde veio, junto do fogo.</summary>
    StoryTold,

    /// <summary>O que a pessoa contou querer passou a existir.</summary>
    WishGranted,

    /// <summary>Um casal acolheu uma criança sem família.</summary>
    Adopted,

    /// <summary>O casamento, junto da fogueira; a quantidade é a de convidados.</summary>
    Wedding,

    BankOpened,

    /// <summary>O banco desistiu de receber de alguém.</summary>
    LoanLost,
    BankInherited,
    BankClosed,

    /// <summary>O jogador deixou uma mata em pousio; o lugar é a âncora dela.</summary>
    ForestFallow,

    /// <summary>Uma mata entrou em estado severo ou crítico; o lugar é a âncora dela.</summary>
    ForestDegraded,

    /// <summary>Uma mata degradada voltou ao normal, ou o pousio terminou com ganho.</summary>
    ForestRecovered,

    FirstSeedling,
    ForestNamed,
    PlaceKnown,
    PlaceForgotten,

    /// <summary>A casa de um casal, ou a primeira cabana e a primeira casa da vila.</summary>
    HomeRaised,
    HomeShared,

    /// <summary>A primeira semente na terra, a primeira colheita e a lavoura que o inverno levou.</summary>
    FirstSowing,
    FirstHarvest,
    CropLost,

    /// <summary>O pai ou a mãe levou o filho a um lugar que conhece.</summary>
    ChildShownPlace,
    StreetNamed,

    /// <summary>Alguém se machucou gravemente no serviço da meta.</summary>
    WorkerHurt,
}

/// <summary>
/// Um fato que a crônica guarda para sempre. Só tem identificadores e o momento; a frase é escrita na hora de mostrar.
/// </summary>
public sealed record ChronicleEntry(
    int Id,
    ChronicleKind Kind,
    long Minute,
    int? PersonId = null,
    int? OtherId = null,
    GridPosition? Place = null,
    BuildingKind? Building = null,
    AnimalKind? Animal = null,
    NeedKind? Cause = null,
    DilemmaChoice? Choice = null,
    PromiseKind? Promise = null,
    MilestoneKind? Milestone = null,
    SuccessionKind? Succession = null,
    Goal? Goal = null,
    int? BusinessId = null,
    HomeStage? Stage = null,
    int? BuildingId = null,
    Grievance? Grievance = null,
    ForestName? Forest = null)
{
    public bool Involves(int personId) => PersonId == personId || OtherId == personId;
}

/// <summary>O que um morador guarda de um fato. A mesma ocorrência pesa diferente para cada um.</summary>
public sealed record Memory(ChronicleEntry Entry, int Weight, bool IsLasting);

/// <summary>Metas longas, que mostram o assentamento criando raízes.</summary>
public enum MilestoneKind
{
    FirstWinter,
    FirstCouple,

    /// <summary>Galinhas e porcos criados ao mesmo tempo.</summary>
    Herds,

    /// <summary>Tochas acesas em volta das casas.</summary>
    SafeNights,
    WordKept,
    Trusted,
    FullHouse,
}

public enum PromiseKind
{
    /// <summary>Encher o estoque de comida.</summary>
    FoodStore,

    /// <summary>Consertar tudo o que está gasto.</summary>
    Repairs,

    /// <summary>Vestir todos antes do inverno.</summary>
    Coats,

    /// <summary>Uma roda de conversa.</summary>
    Circle,

    /// <summary>Luz perto dos bichos, contra os lobos.</summary>
    Torches,

    /// <summary>Uma festa na roda.</summary>
    Feast,
}

public enum PromiseState
{
    /// <summary>O pedido espera a resposta do jogador.</summary>
    Asked,
    Open,
    Kept,
    Broken,
    Refused,
}

/// <summary>Um pedido de um morador e o que o fundador respondeu. Vale até o fim do último dia.</summary>
public sealed record Promise(PromiseKind Kind, int PersonId, int Target, int LastDay, PromiseState State, long Minute);
