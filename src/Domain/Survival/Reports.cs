using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public enum EventKind
{
    /// <summary>Um desafio começa no dia seguinte.</summary>
    ChallengeAnnounced,
    ChallengeStarted,
    PersonDied,
    BuildingCompleted,
    NodeDepleted,

    /// <summary>Alguém parou para descansar pela primeira vez; ensina o cansaço.</summary>
    FirstBreak,
    SeasonStarted,
    RainStarted,
    CraftingLearned,
    ToolCrafted,
    ToolBroke,
    HuntingLearned,
    AnimalCaught,
    HunterHurt,

    /// <summary>Resta só um casal da espécie.</summary>
    SpeciesScarce,

    /// <summary>A espécie não tem mais como se reproduzir.</summary>
    SpeciesDoomed,
    WolvesAnnounced,
    WolvesCame,
    WolfBite,
    WolfScared,
    WolfStole,
    FireWentOut,
    DecisionMade,

    /// <summary>O inverno começa no dia seguinte.</summary>
    WinterNear,

    /// <summary>O acampamento virou assentamento, e cada um passa a escolher o próprio trabalho.</summary>
    SettlementFounded,

    /// <summary>O humor passa a contar.</summary>
    MoodLearned,

    /// <summary>Alguém muito estressado largou o trabalho por umas horas.</summary>
    PersonBrokeDown,

    /// <summary>Duas pessoas viraram amigas, rivais ou um casal.</summary>
    BondFormed,

    /// <summary>Surgiu a primeira trilha.</summary>
    TrailFormed,

    /// <summary>Um barco apareceu no horizonte.</summary>
    BoatSighted,

    /// <summary>O barco chegou; os visitantes, se houver, são <c>PersonId</c> e <c>OtherId</c>.</summary>
    BoatLanded,
    VisitorJoined,

    /// <summary>O jogador não deixou o visitante ficar.</summary>
    VisitorDeclined,

    /// <summary>O visitante não quis ficar; a causa diz o que pesou contra.</summary>
    VisitorLeft,

    /// <summary>Um morador pensa em ir embora e ainda dá tempo de ajudar.</summary>
    LeavingConsidered,

    /// <summary>Um morador vai embora no próximo barco.</summary>
    LeavingDecided,

    /// <summary>Um morador melhorou e desistiu de partir.</summary>
    LeavingGivenUp,

    /// <summary>Um morador foi embora; <c>OtherId</c> é o par que ele seguiu, se for o caso.</summary>
    ResidentLeft,

    /// <summary>O tempo passa a gastar telhados e cercas.</summary>
    UpkeepLearned,

    /// <summary>Uma construção ficou tão gasta que falha.</summary>
    BuildingWorn,

    /// <summary>Galinhas soltas apareceram na ilha.</summary>
    HensSighted,

    /// <summary>Alguém viu ao longe um lugar alto da ilha.</summary>
    OverlookSighted,

    /// <summary>Alguém subiu a um lugar alto e viu dali um bom pedaço da ilha; a quantidade é o quanto dela já se conhece, em cem.</summary>
    IslandOverlooked,
    AnimalPenned,
    AnimalBorn,

    /// <summary>Um bicho fugiu; a quantidade 1 quer dizer que foi pela cerca caída, e 0, por falta de trato.</summary>
    AnimalEscaped,
    AnimalSlaughtered,
    WolfTookAnimal,

    /// <summary>A confiança no fundador passa a contar.</summary>
    TrustLearned,

    /// <summary>Alguém pegou comida escondido; a causa diz o que pesava.</summary>
    FoodStolen,
    FeastHeld,

    /// <summary>O fundador deu a palavra; a quantidade é o último dia do prazo.</summary>
    PromiseMade,
    PromiseKept,
    PromiseBroken,
    PromiseRefused,
    MilestoneReached,

    /// <summary>Faltou madeira para acender as tochas.</summary>
    TorchesOut,

    /// <summary>A barraca de alguém ficou mais acolhedora; a quantidade é o número de melhorias, e o outro é quem fez.</summary>
    HomeImproved,

    /// <summary>Uma moradia entrou em obra: <c>Stage</c> é o que ela vai ser.</summary>
    HomeStarted,
    HomeRaised,

    /// <summary>Um casal passou a morar em uma casa que já existia.</summary>
    HomeShared,

    /// <summary>Alguém ganhou um talento com as lições do outro.</summary>
    SkillLearned,

    /// <summary>A primeira pedra de calçamento.</summary>
    FirstPaving,

    /// <summary>Casar e ter filhos passam a fazer parte da partida.</summary>
    FamilyLearned,
    ChildBorn,

    /// <summary>Uma gravidez começou; a pessoa é a mãe, e a outra, o pai.</summary>
    ChildExpected,

    /// <summary>Um casal acolheu uma criança; <see cref="GameEvent.Amount"/> é 1 se ela veio do mar.</summary>
    ChildAdopted,

    /// <summary>Uma criança sem família desceu do barco de passagem.</summary>
    OrphanLanded,

    /// <summary>Ninguém pôde acolher a criança, e ela segue viagem.</summary>
    OrphanLeft,

    /// <summary>Alguém que nasceu aqui virou jovem ou adulto; a quantidade é a idade.</summary>
    ChildGrew,

    /// <summary>Alguém está no fim da vida; a quantidade são os dias que restam.</summary>
    FarewellNear,
    HeirNamed,

    /// <summary>Alguém assumiu o comando no lugar de <c>OtherId</c>.</summary>
    LeaderChanged,

    /// <summary>Uma casa passou a se dedicar a uma meta; <c>OtherId</c> é o par que foi junto.</summary>
    TradeStarted,

    /// <summary>Alguém jovem seguiu o ofício de <c>OtherId</c>.</summary>
    TradeLearned,

    /// <summary>Alguém subiu de nível no ofício; a quantidade é o nível.</summary>
    TradeImproved,

    /// <summary>O ofício ficou sem serviço, e a pessoa voltou a fazer de tudo.</summary>
    TradeLeft,

    /// <summary>O jogador passa a ver o que entra e sai do estoque.</summary>
    LedgerLearned,

    /// <summary>O material guardado já paga a obra.</summary>
    SavingsReady,

    /// <summary>A banca ficou pronta, e as moedas foram divididas; a quantidade é o que cada um recebeu.</summary>
    MarketOpened,

    /// <summary>A primeira venda entre casas: <c>PersonId</c> vendeu a <c>OtherId</c>.</summary>
    FirstSale,

    /// <summary>Alguém foi à banca comprar para o estoque com a caixa comum; a quantidade são as moedas.</summary>
    ChestSpent,

    /// <summary>Alguém juntou moedas e marcou o lugar da oficina do seu negócio.</summary>
    BusinessPlanned,

    /// <summary>As casas já podem abrir negócios.</summary>
    BusinessesLearned,
    BusinessOpened,

    /// <summary>Alguém passou a trabalhar no negócio de <c>OtherId</c>; a quantidade é o salário.</summary>
    WorkerHired,

    /// <summary>Alguém deixou o emprego no negócio de <c>OtherId</c>; a quantidade é o <see cref="JobEnd"/>.</summary>
    WorkerLeft,

    /// <summary>Alguém ficou com o negócio que era de <c>OtherId</c>.</summary>
    BusinessInherited,

    /// <summary>Um negócio fechou; a quantidade é o <see cref="BusinessEnd"/>.</summary>
    BusinessClosed,

    /// <summary>Moedas divididas com as outras casas; sem <c>PersonId</c>, saíram da caixa comum. A quantidade é a parte de cada um.</summary>
    CoinsShared,

    /// <summary>O fundador reconheceu algo em volta: água, árvores, frutas ou bichos.</summary>
    SightFound,

    /// <summary>O lugar do acampamento está escolhido.</summary>
    CampChosen,
    FireLit,

    /// <summary>Amanheceu o segundo dia; a quantidade é quantos dormiram sob um teto.</summary>
    FirstNightOver,

    /// <summary>Alguém contou de onde veio, com o grupo em volta do fogo.</summary>
    StoryTold,
    WishGranted,

    /// <summary>A abertura terminou; daí em diante o jogador escolhe os próprios objetivos.</summary>
    FirstWeekOver,

    /// <summary>Começou a nevar.</summary>
    SnowStarted,

    /// <summary>O grupo já pode ter um jornal.</summary>
    NewspaperLearned,

    /// <summary>Uma edição foi para o mural; a quantidade é o número dela, e a pessoa é quem escreveu.</summary>
    EditionPublished,

    /// <summary>A notícia que quem lidera mandou tirar se espalhou.</summary>
    NewsLeaked,

    /// <summary>Uma casa marcou o lugar de um banco.</summary>
    BankPlanned,
    BankOpened,

    /// <summary>Quem lidera guardou moedas no banco; a quantidade é quantas. As idas dos outros só aparecem nas contas dele.</summary>
    CoinsSaved,
    CoinsWithdrawn,

    /// <summary>O cofre não tinha tudo o que alguém foi tirar; a quantidade é o que saiu.</summary>
    VaultRanShort,

    /// <summary>O banco, de <c>OtherId</c>, emprestou; a quantidade é quanto.</summary>
    LoanGranted,

    /// <summary>O banco disse não; o motivo está em <see cref="Bank.Answers"/>.</summary>
    LoanRefused,

    /// <summary>A prestação do dia não veio; a quantidade é o que falta pagar ao todo.</summary>
    LoanLate,
    LoanRepaid,

    /// <summary>O banco desistiu de receber; a quantidade é o que faltou.</summary>
    LoanLost,

    /// <summary>Alguém passou a cuidar do banco que era de <c>OtherId</c>.</summary>
    BankInherited,

    /// <summary>O banco parou de emprestar e devolve o que guardou; a quantidade é o <see cref="BankEnd"/>.</summary>
    BankClosing,

    /// <summary>O banco acabou; a quantidade é o que não deu para devolver.</summary>
    BankClosed,

    /// <summary>Quem lidera foi ajudar sozinho pela primeira vez.</summary>
    FounderHelps,

    /// <summary>Um cardume ficou ralo: saiu mais peixe do que nasceu.</summary>
    ShoalThinned,

    /// <summary>Alguém achou as primeiras pegadas de lobo, na véspera da primeira visita.</summary>
    WolfTracksFound,

    /// <summary>Saiu a última tábua do casco.</summary>
    WreckGone,

    /// <summary>A vila prometeu algo a quem vem depois.</summary>
    VowMade,
    VowBroken,

    /// <summary>Quem herdou a promessa disse o que faz com ela.</summary>
    VowInherited,

    /// <summary>A vila contou às crianças de onde veio.</summary>
    TaleTold,

    /// <summary>Quem cresceu com a versão bonita achou a verdade sozinho.</summary>
    TaleUncovered,

    /// <summary>O vento mudou: a noite seguinte é a mais fria do inverno.</summary>
    ColdNightNear,

    /// <summary>A noite mais fria do primeiro inverno acabou.</summary>
    ColdNightOver,

    /// <summary>A vila descobriu algo sobre o barco ou a ilha, por um objeto ou por uma conversa.</summary>
    Discovered,

    /// <summary>A primeira muda que nasceu sozinha perto de um toco.</summary>
    SeedlingSprouted,

    /// <summary>Uma mata ganhou nome pelo que a vila fez com ela.</summary>
    ForestNamed,

    /// <summary>Alguém passou a conhecer bem um lugar; <c>Amount</c> 1 se foi quem abriu ou recuperou o conhecimento.</summary>
    PlaceLearned,

    /// <summary>Quem conhece bem um lugar percebeu que ele está acabando.</summary>
    PlaceFading,

    /// <summary>Morreu ou partiu a última pessoa que conhecia bem um lugar.</summary>
    PlaceForgotten,

    /// <summary>Alguém chegou pela primeira vez à toca dos lobos.</summary>
    WolfDenFound,

    /// <summary>Quem conhece a trilha avisa, na véspera, que os lobos vêm.</summary>
    WolvesForeseen,

    /// <summary>Todos começam a se juntar para um casamento.</summary>
    WeddingNear,

    /// <summary>Duas pessoas se casaram; <see cref="GameEvent.Amount"/> diz quantas foram à festa, zero se não houve.</summary>
    WeddingHeld,

    /// <summary>Um morador recebeu na praia quem chegou de barco.</summary>
    GuestsGreeted,

    /// <summary>Um pai ou uma mãe mostrou ao filho um lugar que conhece.</summary>
    ChildShownPlace,
    StreetNamed,

    /// <summary>A semente está na terra; a quantidade é o dia em que amadurece.</summary>
    FieldSown,

    /// <summary>Algo tirou vigor da lavoura pela primeira vez no ano; <c>Crop</c> diz o quê.</summary>
    CropHurt,

    /// <summary>A lavoura está no ponto; a quantidade é o que há para colher.</summary>
    CropRipe,

    /// <summary>O último cesto do ano saiu da lavoura; a quantidade é a colheita inteira.</summary>
    HarvestDone,

    /// <summary>A praga apareceu em um canteiro.</summary>
    PestFound,

    /// <summary>A vila já não cabe em volta de uma fogueira: cada casa vai ter o seu fogo; a quantidade é o primeiro dia que gasta lenha.</summary>
    HearthsLearned,

    /// <summary>Faltou lenha, e casas passaram a noite sem fogo; a quantidade é quantas.</summary>
    HearthsOut,

    /// <summary>As roupas de pele passam a gastar.</summary>
    ClothesLearned,

    /// <summary>O inverno acabou com o que ficou no pé; a quantidade é o que se salvou.</summary>
    CropLost,

    /// <summary>Saber ou não um serviço passa a fazer diferença.</summary>
    LearningStarted,

    /// <summary>Alguém aprendeu um serviço; a outra pessoa, se houver, é quem ensinava.</summary>
    CraftLearned,

    /// <summary>O serviço pesado passa a poder machucar.</summary>
    RiskLearned,

    /// <summary>Alguém escapou por pouco no serviço da meta: o aviso antes do ferimento.</summary>
    WorkScare,

    /// <summary>Alguém se machucou no serviço da meta; a quantidade é 1 se foi grave.</summary>
    WorkerHurt,

    /// <summary>O ferimento sarou; a quantidade é 1 se era grave.</summary>
    WorkerHealed,

    /// <summary>Limpar, carregar pedra e vigiar passam a pesar em quem faz.</summary>
    ChoresLearned,

    /// <summary>Alguém se queixa de fazer sempre o serviço ruim; a quantidade são quantos se queixam.</summary>
    ChoreComplaint,

    /// <summary>O vigia espantou os lobos antes que chegassem aos bichos.</summary>
    WatchDroveWolves,
}

/// <summary>Fato registrado no histórico. Os campos opcionais dependem do tipo.</summary>
public sealed record GameEvent(
    EventKind Kind,
    long Minute,
    int? PersonId = null,
    NeedKind? Need = null,
    BuildingKind? Building = null,
    NodeKind? Node = null,
    Season? Season = null,
    ToolKind? Tool = null,
    AnimalKind? Animal = null,
    int Amount = 0,
    DilemmaChoice? Choice = null,
    BondKind? Bond = null,
    int? OtherId = null,
    MoodCause? Mood = null,
    VisitCause? Visit = null,
    PromiseKind? Promise = null,
    MilestoneKind? Milestone = null,
    SkillKind? Skill = null,
    SuccessionKind? Succession = null,
    Goal? Goal = null,
    ResourceKind? Good = null,
    int? BusinessId = null,
    Sight? Sight = null,
    int? NodeId = null,
    HomeStage? Stage = null,
    int? BuildingId = null,
    DiscoveryKind? Discovery = null,
    Grievance? Grievance = null,
    ForestName? Forest = null,
    GridPosition? Place = null,
    GreetingCause? Greeting = null,
    CropCause? Crop = null, IReadOnlyList<RiskCause>? Risks = null, ChoreKind? Chore = null);

public enum AlertKind
{
    /// <summary>Uma necessidade de alguém zerou e a saúde está caindo.</summary>
    PersonInDanger,
    OutOfStock,
    LowStock,
    NotEnoughShelter,
    StorageFull,

    /// <summary>A única ferramenta de um tipo está perto de quebrar, e nenhuma outra está na fila.</summary>
    ToolWorn,

    /// <summary>A madeira do estoque não mantém a fogueira acesa a noite toda.</summary>
    NotEnoughFirewood,

    /// <summary>A madeira não chega para o fogo de todas as casas hoje; a quantidade é quantas ficam sem, e a meta, a madeira da noite.</summary>
    NotEnoughHearthWood,

    /// <summary>Roupas de pele por um fio; a causa diz o que resolver.</summary>
    ClothesWorn,

    /// <summary>No outono, algo ainda falta para atravessar o inverno; pele quer dizer roupa quente.</summary>
    NotReadyForWinter,

    /// <summary>Alguém esfriou e ainda dá tempo de agir.</summary>
    PersonCold,

    /// <summary>No assentamento, o estoque vai acabar logo; a causa diz o que resolver.</summary>
    RunningOut,

    /// <summary>Alguém está muito estressado; a causa diz o que aliviar.</summary>
    PersonStressed,

    /// <summary>Alguém está no limite há tanto tempo que pensa em ir embora.</summary>
    PersonMayLeave,

    /// <summary>Alguém vai embora no próximo barco, se nada melhorar.</summary>
    PersonLeaving,

    /// <summary>Construções tão gastas que falham; a causa diz o que resolver.</summary>
    BuildingsWorn,

    /// <summary>Bichos sem trato hoje; a causa diz o que resolver.</summary>
    AnimalsUntended,

    /// <summary>Uma promessa em aberto, com o andamento e o último dia.</summary>
    PromiseOpen,

    /// <summary>Alguém está nos últimos dias de vida; a quantidade são os dias que restam.</summary>
    PersonDying,

    /// <summary>Quem lidera está velho, e nenhum herdeiro foi anunciado.</summary>
    NoHeirNamed,

    /// <summary>A casa de quem lidera guarda moedas demais; a quantidade é a parte dela, em porcentagem.</summary>
    LeaderHoards,

    /// <summary>Um cardume em que se pesca está ralo; a quantidade são quantos estão assim.</summary>
    ShoalThin,

    /// <summary>Uma mata está severa ou crítica e em declínio; o lugar é a âncora e a quantidade, a disponibilidade.</summary>
    ForestDegrading,

    /// <summary>A lavoura pede um trabalho que não pode esperar; <c>Farm</c> diz qual, e a causa, o que resolver.</summary>
    FieldWaiting,

    /// <summary>O chão da vila está sujo; a quantidade são os montes, e a causa, o que resolver.</summary>
    VillageDirty,
}

/// <summary>Por que um estoque está acabando.</summary>
public enum ShortageCause
{
    /// <summary>O jogador mandou parar.</summary>
    Stopped,

    /// <summary>Não há fonte com alguma coisa para tirar, nem ferramenta livre para outra.</summary>
    NoSource,

    /// <summary>Todos estão ocupados com outra coisa.</summary>
    NoWorkers,

    /// <summary>Alguém já está cuidando disso.</summary>
    BeingSolved,
}

/// <summary>Problema atual, calculado a partir do estado.</summary>
public sealed record Alert(
    AlertKind Kind,
    int? PersonId = null,
    NeedKind? Need = null,
    ResourceKind? Resource = null,
    int Amount = 0,
    ToolKind? Tool = null,
    int Target = 0,
    ShortageCause? Cause = null,
    MoodCause? Mood = null,
    BuildingKind? Building = null,
    PromiseKind? Promise = null,
    int LastDay = 0,
    int? NodeId = null,
    GridPosition? Place = null,
    int? BuildingId = null,
    FarmTask? Farm = null)
{
    public bool IsCritical => Kind is AlertKind.PersonInDanger or AlertKind.OutOfStock;
}

public enum CommandResult
{
    Ok,
    GameOver,

    /// <summary>Restam poucos da espécie: só com a confirmação do jogador.</summary>
    EndangersSpecies,
    NotAvailableYet,
    InvalidPlace,

    /// <summary>Ninguém daqui viu esse lugar ainda.</summary>
    NotExplored,

    /// <summary>Os bancos precisam de chão livre nos quatro lados da mesa.</summary>
    NeedsRoom,

    /// <summary>O cercado precisa de chão livre diante da porteira.</summary>
    NeedsGate,

    /// <summary>Falta chão livre diante do mural.</summary>
    NeedsFront,

    /// <summary>Nenhuma edição saiu ainda.</summary>
    NothingToRead,

    /// <summary>Falta chão livre diante do balcão.</summary>
    NeedsCounter,
    NotEnoughWood,
    NotEnoughStone,
    NotEnoughFood,
    NeedsWorkbench,

    /// <summary>A moradia só cresce depois de ajeitada e sem goteira.</summary>
    NeedsCare,
    NeedsTool,
    NeedsWeapon,
    NotEnoughHide,
    EnoughAlready,
    QueueFull,
    Unreachable,
    NothingToDo,
    AlreadyBuilt,

    /// <summary>Falta um cercado com lugar para o bicho.</summary>
    NeedsPen,

    /// <summary>A festa acontece na roda de conversa.</summary>
    NeedsCircle,

    /// <summary>Já é noite.</summary>
    TooLate,

    /// <summary>Não há bicho nenhum para criar por perto.</summary>
    NoAnimals,
    AlreadyTended,

    /// <summary>A lavoura já teve o cuidado de hoje.</summary>
    AlreadyFarmed,

    /// <summary>O tempo de semear deste ano passou.</summary>
    WaitsForSpring,
    NotEnoughWater,

    /// <summary>O estoque está cheio, e a colheita não teria onde ficar.</summary>
    NoRoom,
    NotYours,

    /// <summary>No assentamento, cada um escolhe o próprio trabalho.</summary>
    ChoosesAlone,
    InvalidTarget,

    /// <summary>Só amigos se casam.</summary>
    NeedsFriendship,
    SameFamily,

    /// <summary>Um dos dois é novo demais, ou a diferença de idade é grande demais.</summary>
    AgesDoNotMatch,
    AlreadyPaired,
    TooYoung,

    /// <summary>A banca está cheia daquilo.</summary>
    MarketFull,

    /// <summary>Quem foi à banca não leva o que vender nem tem fome.</summary>
    NothingToTrade,

    /// <summary>Faltam moedas em casa.</summary>
    NotEnoughCoins,

    /// <summary>A oficina precisa de chão livre na frente para o serviço.</summary>
    NeedsYard,

    /// <summary>Em volta deste lugar não cabem as barracas de todos.</summary>
    NeedsCampRoom,

    /// <summary>Antes é preciso escolher onde o grupo vai ficar.</summary>
    ChooseCampFirst,

    /// <summary>Antes dos negócios vem a banca, onde eles vendem.</summary>
    NeedsMarket,

    /// <summary>Todos os bancos da roda estão ocupados.</summary>
    NoSeat,

    /// <summary>O banco só atende no horário da banca, com a casa pronta.</summary>
    BankClosed,

    /// <summary>O cofre está vazio: as moedas estão emprestadas.</summary>
    VaultEmpty,
}
