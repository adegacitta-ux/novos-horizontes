using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Cópia do estado de uma partida, para salvar e carregar. Regras e mapa vêm dos dados do jogo.</summary>
public sealed record ColonySnapshot
{
    public required string ScenarioId { get; init; }

    /// <summary>Semente do clima; saves anteriores às estações usam zero.</summary>
    public int Seed { get; init; }

    public required long Minute { get; init; }

    public required GridPosition Camp { get; init; }

    public required int NextBuildingId { get; init; }

    public required IReadOnlyDictionary<ResourceKind, int> Stock { get; init; }

    public required IReadOnlyList<PersonSnapshot> People { get; init; }

    public required IReadOnlyList<NodeSnapshot> Nodes { get; init; }

    public required IReadOnlyList<BuildingSnapshot> Buildings { get; init; }

    /// <summary>Nulo em saves anteriores às ferramentas: o grupo recebe as do barco.</summary>
    public IReadOnlyList<ToolSnapshot>? Tools { get; init; }

    public IReadOnlyList<CraftJobSnapshot> CraftJobs { get; init; } = [];

    public int NextToolId { get; init; } = 1;

    /// <summary>Nulo em saves anteriores à caça: a ilha recebe os animais do cenário.</summary>
    public IReadOnlyList<AnimalSnapshot>? Animals { get; init; }

    public IReadOnlyList<Carcass> Carcasses { get; init; } = [];

    public bool IsWolfDenFound { get; init; }

    /// <summary>O último dia em que alguém leu as pegadas dos lobos.</summary>
    public int TracksReadDay { get; init; }

    public int NextAnimalId { get; init; } = 1;

    public HeadStart HeadStart { get; init; }

    /// <summary>Em partidas anteriores à primeira missão, o acampamento e a fogueira já estavam lá.</summary>
    public MissionStage Mission { get; init; }

    public IReadOnlyList<Sight> Sights { get; init; } = [];

    /// <summary>A parte da ilha já vista, um bit por célula; nulo com ela inteira à vista, como em saves anteriores à cobertura.</summary>
    public string? Revealed { get; init; }

    public bool IsFireBuilt { get; init; } = true;

    public bool HasFireWood { get; init; }

    public int FireWork { get; init; }

    public FirstNight? FirstNight { get; init; }

    public int FireFuel { get; init; }

    public DilemmaKind? PendingDilemma { get; init; }

    public IReadOnlyList<Decision> Decisions { get; init; } = [];

    public bool IsSettlement { get; init; }

    public IReadOnlyDictionary<Goal, PriorityLevel> Priorities { get; init; } = new Dictionary<Goal, PriorityLevel>();

    public bool IsMoodKnown { get; init; }

    public int EveningDay { get; init; }

    public IReadOnlyList<Bond> Bonds { get; init; } = [];

    public IReadOnlyList<PersonSnapshot> Visitors { get; init; } = [];

    public IReadOnlyList<PersonSnapshot> Departed { get; init; } = [];

    public PassingBoat? Boat { get; init; }

    public int NextBoatDay { get; init; }

    /// <summary>Só as células já pisadas.</summary>
    public IReadOnlyList<TrailCell> Ground { get; init; } = [];

    public bool IsFirstTrailKnown { get; init; }

    public bool IsLivestockKnown { get; init; }

    public bool IsFieldKnown { get; init; }

    /// <summary>Nulo antes do primeiro inverno como assentamento, e em saves anteriores à lavoura.</summary>
    public int? WinterFoodLow { get; init; }

    /// <summary>O mesmo, de um inverno até o fim do verão seguinte.</summary>
    public int? YearFoodLow { get; init; }

    /// <summary>Canteiros combinados e ainda não abertos.</summary>
    public int FieldsToOpen { get; init; }

    /// <summary>O dia em que a vila soube do fogo em cada casa; nulo antes disso e em saves anteriores à 0.51.</summary>
    public int? HearthsDay { get; init; }

    /// <summary>O dia em que as roupas passaram a gastar; nulo antes disso e em saves anteriores à 0.51.</summary>
    public int? ClothesDay { get; init; }

    public int? LearningDay { get; init; }

    /// <summary>Nulo em saves anteriores ao risco no trabalho.</summary>
    public int? RiskDay { get; init; }

    /// <summary>Nulo em saves anteriores ao serviço ruim.</summary>
    public ChoresSnapshot? Chores { get; init; }

    public IReadOnlyDictionary<FoodSource, int> FoodDays { get; init; } = new Dictionary<FoodSource, int>();

    /// <summary>Nulo em saves anteriores à crônica: ela é recontada pelo que ficou registrado.</summary>
    public IReadOnlyList<ChronicleEntry>? Chronicle { get; init; }

    /// <summary>Nulo em saves anteriores a este registro.</summary>
    public Beginnings? Beginnings { get; init; }

    /// <summary>Nulo em saves anteriores a este registro: só se sabe o que está de pé.</summary>
    public IReadOnlyList<BuildingRecord>? BuildingRecords { get; init; }

    public IReadOnlyList<YearMark> YearMarks { get; init; } = [];

    public IReadOnlyList<Promise> Promises { get; init; } = [];

    public IReadOnlyList<int> Followed { get; init; } = [];

    public int? ThiefId { get; init; }

    /// <summary>Vazio em saves anteriores à sucessão: o fundador lidera desde o primeiro dia.</summary>
    public IReadOnlyList<LeadershipTerm> Terms { get; init; } = [];

    public int? HeirId { get; init; }

    public int HeirNamedDay { get; init; }

    /// <summary>Horas de falta acumuladas em cada meta, que levam uma casa a um ofício.</summary>
    public IReadOnlyDictionary<Goal, int> TradeNeed { get; init; } = new Dictionary<Goal, int>();

    public int LastTradeDay { get; init; }

    /// <summary>O que entrou e saiu do estoque nos últimos dias.</summary>
    public IReadOnlyList<LedgerEntry> Ledger { get; init; } = [];

    /// <summary>Zero em saves anteriores às contas: elas começam no dia em que a partida é aberta.</summary>
    public int LedgerSince { get; init; }

    public BuildingKind? SavingFor { get; init; }

    public bool AreSavingsReported { get; init; }

    public Proposal? Proposal { get; init; }

    /// <summary>Nulo antes de alguém mexer no casco e em partidas sem naufrágio.</summary>
    public WreckRecord? Wreck { get; init; }

    public Vow? Vow { get; init; }

    /// <summary>Se quem herdou ainda precisa responder à promessa. Só existe a partir da 0.49, como o que vem abaixo.</summary>
    public bool IsVowTurnDue { get; init; }

    /// <summary>O que a vila contou às crianças sobre a origem dela.</summary>
    public Tale? Tale { get; init; }

    public bool IsTaleDue { get; init; }

    public int TalePostponedUntil { get; init; }

    public IReadOnlyList<long> TurnedAway { get; init; } = [];

    /// <summary>Vazio em partidas de antes da versão 0.40.</summary>
    public IReadOnlyList<Discovery> Discoveries { get; init; } = [];

    /// <summary>Casamentos combinados; só existem a partir da 0.46. Casais de antes já estão casados.</summary>
    public IReadOnlyList<Wedding> Weddings { get; init; } = [];

    /// <summary>A criança que espera a resposta de quem lidera, e as que ele não quis acolher.</summary>
    public int? AdoptionId { get; init; }

    public IReadOnlyList<int> DeclinedAdoptions { get; init; } = [];

    /// <summary>Dia em que chegou a última criança sem família.</summary>
    public int? LastOrphanDay { get; init; }

    /// <summary>Só existem a partir da 0.47.</summary>
    public Greeting? Greeting { get; init; }

    public Street? Street { get; init; }

    public bool IsVowDue { get; init; }

    public int VowPostponedUntil { get; init; }

    public ColdNight? ColdNight { get; init; }

    public bool IsColdNightDue { get; init; }

    public IReadOnlyList<PostponedWork> PostponedWorks { get; init; } = [];

    public IReadOnlyList<PlaceNotice> PlaceNotices { get; init; } = [];

    /// <summary>Moedas da caixa comum.</summary>
    public int Chest { get; init; }

    /// <summary>Todas as moedas que existem; zero enquanto a banca não abriu.</summary>
    public int CoinsIssued { get; init; }

    public bool IsFirstSaleDone { get; init; }

    public IReadOnlyList<MarketLot> ForSale { get; init; } = [];

    /// <summary>Os negócios, inclusive os que já fecharam.</summary>
    public IReadOnlyList<Business> Businesses { get; init; } = [];

    public int LastBusinessDay { get; init; }

    public bool HasFounderHelped { get; init; }

    public bool AreBusinessesAnnounced { get; init; }

    /// <summary>O banco aberto ou o último que houve.</summary>
    public Bank? Bank { get; init; }

    public IReadOnlyList<Edition> Editions { get; init; } = [];

    public int? EditorId { get; init; }

    public bool IsNewspaperAnnounced { get; init; }

    public IReadOnlyDictionary<ResourceKind, int> Prices { get; init; } = new Dictionary<ResourceKind, int>();

    public IReadOnlyList<MarketDay> MarketDays { get; init; } = [];

    public required IReadOnlyList<GameEvent> Events { get; init; }

    /// <summary>Vazio em saves anteriores à mata que lembra: tendência desconhecida e nenhum pousio.</summary>
    public IReadOnlyList<ForestSnapshot> Forests { get; init; } = [];
}

public sealed record PersonSnapshot
{
    public required int Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Só em saves anteriores à sucessão: a idade no primeiro dia, com um ano de vida por ano do calendário.</summary>
    public int StartAge { get; init; }

    /// <summary>Nulo em saves anteriores à sucessão.</summary>
    public int? BirthDay { get; init; }

    /// <summary>De onde a idade é contada, só quando não é do dia do nascimento.</summary>
    public int? AgeFromDay { get; init; }

    public IReadOnlyList<int> ParentIds { get; init; } = [];

    /// <summary>Nulo antes da 0.46: vem do nome, no cenário.</summary>
    public bool? IsWoman { get; init; }

    public IReadOnlyList<int> AdopterIds { get; init; } = [];

    public int? NamesakeId { get; init; }

    public Pregnancy? Expecting { get; init; }

    public LeaderView? LeaderView { get; init; }

    public required bool IsFounder { get; init; }

    public required GridPosition Position { get; init; }

    public GridPosition? StepTarget { get; init; }

    public int StepElapsed { get; init; }

    public required IReadOnlyDictionary<NeedKind, Need> Needs { get; init; }

    public required int Health { get; init; }

    /// <summary>Saves anteriores ao cansaço não têm este campo: todos voltam descansados.</summary>
    public int Energy { get; init; } = GameRules.Full;

    /// <summary>Saves anteriores à disposição ficam sem ela até a próxima manhã.</summary>
    public Disposition? Disposition { get; init; }

    public int? SleptHundredths { get; init; }

    public int Strain { get; init; }

    public bool IsTakingBreak { get; init; }

    public NeedKind? DeathCause { get; init; }

    public Goal? FatalWork { get; init; }

    public Wound? Wound { get; init; }

    public long? ScaredAt { get; init; }

    public IReadOnlyDictionary<ChoreKind, int>? Chores { get; init; }

    public int ChoresToday { get; init; }

    public ChoreKind? Resents { get; init; }

    public int RewardedDay { get; init; }

    public long? DiedAt { get; init; }

    /// <summary>Saves anteriores ao humor começam com o de uma partida nova.</summary>
    public int Stress { get; init; } = Person.DefaultStress;

    public int Leisure { get; init; } = Person.DefaultLeisure;

    public bool IsTakingTimeOff { get; init; }

    public bool IsVisitor { get; init; }

    public bool IsAskingToStay { get; init; }

    public bool IsBoarding { get; init; }

    public bool WantsToLeave { get; init; }

    public int UnhappyMinutes { get; init; }

    public long? DepartedAt { get; init; }

    public int Trust { get; init; } = Person.DefaultTrust;

    public IReadOnlyList<PlaceLore> Lore { get; init; } = [];

    public long? PunishedAt { get; init; }

    public int StrolledDay { get; init; }

    public int Coins { get; init; }

    public int MealDay { get; init; }

    public int ReadEdition { get; init; }

    public Assignment Assignment { get; init; }

    public WorkChoice? Choice { get; init; }

    /// <summary>Nulo em saves anteriores ao assentamento: a pessoa recebe as aptidões do cenário.</summary>
    public IReadOnlyDictionary<SkillKind, int>? Aptitudes { get; init; }

    public IReadOnlyDictionary<SkillKind, int> Practice { get; init; } = new Dictionary<SkillKind, int>();

    /// <summary>Nulo em saves anteriores ao aprender: a pessoa recebe o que já praticou.</summary>
    public IReadOnlyDictionary<Goal, int>? Crafts { get; init; }

    public long? SpoiledAt { get; init; }

    public Trade? Trade { get; init; }

    public IReadOnlyDictionary<Goal, int> GoalMinutes { get; init; } = new Dictionary<Goal, int>();

    public int TradeMinutesToday { get; init; }

    public Order? Order { get; init; }

    public IdleCause? CuttingHalt { get; init; }

    /// <summary>Quando enfrentou um lobo com a lança; só existe a partir da 0.45.</summary>
    public long? FoughtAt { get; init; }

    public int WaitedMinutes { get; init; }

    public bool IsStaying { get; init; }

    public Cargo? Cargo { get; init; }

    public int GatherProgress { get; init; }

    public Refreshment? Refreshing { get; init; }

    /// <summary>Nulo também em partidas anteriores aos gestos: vale o do cenário.</summary>
    public GestureKind? Habit { get; init; }

    public int? Look { get; init; }

    public Address Address { get; init; }

    public Feeling? Feeling { get; init; }

    public Gesture? Gesture { get; init; }

    public int GestureDay { get; init; }

    public int TentsChecked { get; init; }

    public int StoringMinutes { get; init; }

    public int LoadsToday { get; init; }

    public IReadOnlyList<GridPosition> Path { get; init; } = [];

    public GridPosition? PathTarget { get; init; }
}

public sealed record ToolSnapshot(int Id, ToolKind Kind, int UsesLeft, int? HolderId = null, bool IsOnRack = false, int MendWork = 0);

public sealed record AnimalSnapshot(
    int Id, AnimalKind Kind, GridPosition Home, GridPosition Position, GridPosition? StepTarget = null,
    int StepElapsed = 0, GridPosition? FleeTarget = null, bool IsLeaving = false, int? PenId = null, int? LeaderId = null, int BornDay = 0,
    bool IsStalking = false);

public sealed record CraftJobSnapshot(int Id, ToolKind Kind, int WorkDone);

public sealed record NodeSnapshot(
    int Id, NodeKind Kind, GridPosition Position, int Amount, int RegrowProgress, bool IsPlanted = false,
    bool IsThin = false, int? AmountBefore = null, int? AmountAtMidnight = null, TreeStage? Stage = null);

/// <summary>Contadores, janela e pousio de uma mata, pela âncora. Nenhum estoque: ele mora nos nós.</summary>
public sealed record ForestSnapshot(
    GridPosition Anchor,
    int ExtractedInWindow,
    int RegeneratedInWindow,
    long WindowStartMinute,
    ForestTrend Trend,
    bool IsFallow,
    int FallowStartPercent,
    bool IsDegraded,
    ForestName? Name = null,
    IReadOnlyList<int>? Trees = null);

public sealed record BuildingSnapshot(
    int Id, BuildingKind Kind, GridPosition Position, int WorkDone, bool IsComplete, int? OwnerId = null, int Condition = 100,
    int TendedDay = 0, int Eggs = 0, int CaredDay = 0, int Comfort = 0, int ComfortWork = 0, int Wood = 0,
    int WoodToCarry = 0, int StoneToCarry = 0, IReadOnlyList<int>? Builders = null, int? ProposedBy = null,
    int? PartnerId = null, HomeStage? Stage = null, HomeStage? Rebuild = null, CropSnapshot? Crop = null, int DarkDay = 0);

/// <summary>O serviço ruim: desde quando pesa, como se divide, a sujeira no chão e a última noite de vigia.</summary>
public sealed record ChoresSnapshot(int Day, ChoreShare Share, bool KeepsWatch, IReadOnlyList<Litter> Litter, int NewsDay, int WatchDay, int? WatcherId, int ShoutDay, int? NewsId = null);
