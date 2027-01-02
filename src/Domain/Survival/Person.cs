using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Nível de uma necessidade e há quantos minutos ela está zerada.</summary>
public readonly record struct Need(int Value, int MinutesEmpty)
{
    public static readonly Need Satisfied = new(GameRules.Full, 0);
}

/// <summary>De quem é a carga e, por isso, onde ela vai parar.</summary>
public enum CargoUse
{
    /// <summary>Do grupo: vai para o estoque.</summary>
    Group,

    /// <summary>Da casa de quem carrega: vai para a banca.</summary>
    ForSale,

    /// <summary>Comprada para a própria casa.</summary>
    ForHouse,

    /// <summary>Comprada pela caixa comum: vai para o estoque.</summary>
    Bought,

    /// <summary>Material de uma obra: sai da pilha e vai para ela.</summary>
    ForSite,

    /// <summary>O que veio no barco, a caminho do acampamento.</summary>
    Belongings,
}

/// <summary>O que a pessoa carrega; a caça traz também as peles, e a comida lembra de onde veio.
/// O que é de um negócio passa pela oficina antes da banca.</summary>
public readonly record struct Cargo(ResourceKind Resource, int Amount, int Hides = 0, FoodSource? Source = null, CargoUse Use = CargoUse.Group,
    int? BusinessId = null, bool IsPrepared = false, int? SiteId = null);

/// <summary>Pausa curta para beber ou comer, com os minutos que faltam. O consumo já aconteceu, no começo dela.</summary>
public readonly record struct Refreshment(NeedKind Need, int MinutesLeft);

/// <summary>Uma parada que mostra quem a pessoa é: diante de quê, e por quantos minutos ainda.</summary>
public readonly record struct Gesture(GestureKind Kind, GridPosition Cell, int MinutesLeft);

/// <summary>Como o jogo se refere a quem fundou o lugar. É só texto: nenhuma regra olha para isto.</summary>
public enum Address
{
    /// <summary>O fundador, ele.</summary>
    Masculine,

    /// <summary>A fundadora, ela.</summary>
    Feminine,

    /// <summary>Sempre pelo nome.</summary>
    ByName,
}

/// <summary>Um habitante. Só a <see cref="Colony"/> altera seu estado.</summary>
public sealed class Person
{
    internal const int DefaultStress = 2500;
    internal const int DefaultLeisure = 7000;
    internal const int DefaultTrust = 50;

    internal Person(int id, string name, int birthDay, bool isFounder, GridPosition position, int? ageFromDay = null)
    {
        Id = id;
        Name = name;
        BirthDay = birthDay;
        AgeFromDay = ageFromDay ?? birthDay;
        IsFounder = isFounder;
        Position = position;
        Needs = Enum.GetValues<NeedKind>().ToDictionary(kind => kind, _ => Need.Satisfied);
    }

    public int Id { get; }

    public string Name { get; }

    public bool IsWoman { get; internal init; }

    /// <summary>Dia da partida em que nasceu; negativo para quem chegou já crescido.</summary>
    public int BirthDay { get; }

    /// <summary>
    /// Dia a partir do qual a idade é contada. É o do nascimento, salvo em partidas de quando um ano de vida durava três
    /// dias: ali a data em que a pessoa nasceu continua a mesma, e a contagem recua para ninguém rejuvenescer.
    /// </summary>
    public int AgeFromDay { get; }

    /// <summary>Os pais, para quem nasceu aqui; vazio para quem veio de fora.</summary>
    public IReadOnlyList<int> ParentIds { get; internal init; } = [];

    /// <summary>Quem adotou a pessoa; vazio para quem foi criado pelos pais ou chegou adulto.</summary>
    public IReadOnlyList<int> AdopterIds { get; internal set; } = [];

    /// <summary>De quem recebeu o nome, em memória; nulo para quase todos.</summary>
    public int? NamesakeId { get; internal init; }

    /// <summary>A gravidez; nula para quem não espera um filho.</summary>
    public Pregnancy? Expecting { get; internal set; }

    /// <summary>Se é quem o jogador controla: o fundador e, depois dele, quem o sucedeu.</summary>
    public bool IsFounder { get; internal set; }

    /// <summary>Como recebeu quem lidera hoje; nulo se não houve troca desde que chegou.</summary>
    public LeaderView? LeaderView { get; internal set; }

    public GridPosition Position { get; internal set; }

    /// <summary>Célula vizinha para onde está andando, se houver.</summary>
    public GridPosition? StepTarget { get; internal set; }

    /// <summary>Centésimos de minuto já andados no passo atual.</summary>
    public int StepElapsed { get; internal set; }

    public int Health { get; internal set; } = GameRules.Full;

    /// <summary>Fôlego, de 0 a <see cref="GameRules.Full"/>.</summary>
    public int Energy { get; internal set; } = GameRules.Full;

    /// <summary>Como acordou hoje; nulo antes de o grupo se conhecer e para quem ainda não passou uma manhã aqui.</summary>
    public Disposition? Disposition { get; internal set; }

    /// <summary>Quanto dormiu nesta noite, em centésimos de minuto; nulo para quem não a passou aqui desde o começo.</summary>
    internal int? SleptHundredths { get; set; }

    /// <summary>O esforço que fez desde a última manhã.</summary>
    internal int Strain { get; set; }

    /// <summary>Se parou para recuperar o fôlego. A ordem continua guardada e é retomada depois.</summary>
    public bool IsTakingBreak { get; internal set; }

    /// <summary>O que parou um instante para fazer, beber ou comer; nulo se não parou.</summary>
    public Refreshment? Refreshing { get; internal set; }

    /// <summary>O que faz sem perceber, por causa do que viveu; nulo para quem não tem um gesto próprio.</summary>
    public GestureKind? Habit { get; internal init; }

    /// <summary>A aparência escolhida por quem joga; nulo para a que o cenário dá. Não muda nada no que a pessoa sabe ou aguenta.</summary>
    public int? Look { get; internal init; }

    /// <summary>Como o jogo se refere a quem fundou o lugar.</summary>
    public Address Address { get; internal init; }

    /// <summary>O que a fez parar um instante sem ninguém pedir; nulo se não parou.</summary>
    public Gesture? Gesture { get; internal set; }

    /// <summary>Dia do último gesto; um por dia basta.</summary>
    internal int GestureDay { get; set; }

    /// <summary>Barracas que já olhou nesta noite.</summary>
    internal int TentsChecked { get; set; }

    /// <summary>Há quantos minutos está diante do estoque guardando a carga.</summary>
    public int StoringMinutes { get; internal set; }

    /// <summary>Cargas que levou hoje à banca pelo negócio em que trabalha.</summary>
    public int LoadsToday { get; internal set; }

    /// <summary>Necessidade que causou a morte; nulo enquanto vivo, na morte por velhice e no acidente.</summary>
    public NeedKind? DeathCause { get; internal set; }

    /// <summary>O serviço em que sofreu o acidente que a matou; nulo nos outros casos.</summary>
    public Goal? FatalWork { get; internal set; }

    /// <summary>O ferimento de trabalho de que ainda se recupera.</summary>
    public Wound? Wound { get; internal set; }

    /// <summary>Quando escapou por pouco, ou se machucou, no trabalho pela última vez.</summary>
    public long? ScaredAt { get; internal set; }

    /// <summary>Quanto do serviço ruim que fez ainda pesa, em minutos.</summary>
    internal Dictionary<ChoreKind, int> Chores { get; init; } = [];

    /// <summary>Minutos de serviço ruim desde a última manhã.</summary>
    internal int ChoresToday { get; set; }

    /// <summary>De que serviço se queixa, por fazer muito mais do que os outros; nulo para quem não se queixa.</summary>
    public ChoreKind? Resents { get; internal set; }

    /// <summary>Dia da última porção a mais pelo serviço ruim.</summary>
    public int RewardedDay { get; internal set; }

    /// <summary>Minuto da morte, para o luto dos outros.</summary>
    public long? DiedAt { get; internal set; }

    public bool IsAlive => DiedAt is null;

    public Assignment Assignment { get; internal set; }

    /// <summary>No assentamento, o que a pessoa escolheu fazer e por quê; nulo no tempo livre.</summary>
    public WorkChoice? Choice { get; internal set; }

    /// <summary>Aptidões que a pessoa trouxe, em pontos percentuais acima ou abaixo do comum.</summary>
    public IReadOnlyDictionary<SkillKind, int> Aptitudes { get; internal init; } = new Dictionary<SkillKind, int>();

    /// <summary>Minutos já trabalhados com cada aptidão.</summary>
    internal Dictionary<SkillKind, int> Practice { get; init; } = [];

    /// <summary>O que já trabalhou em cada lugar da ilha, em centésimos de minuto.</summary>
    internal Dictionary<GridPosition, int> Lore { get; init; } = [];

    /// <summary>O que já aprendeu de cada serviço, em centésimos de minuto; nulo antes de isso entrar na partida e para crianças.</summary>
    internal Dictionary<Goal, int>? Crafts { get; set; }

    /// <summary>Quando estragou madeira pela última vez, por não saber o serviço.</summary>
    public long? SpoiledAt { get; internal set; }

    /// <summary>O ofício a que se dedica; nulo para quem faz de tudo.</summary>
    public Trade? Trade { get; internal set; }

    /// <summary>Minutos já trabalhados para cada meta do assentamento.</summary>
    internal Dictionary<Goal, int> GoalMinutes { get; init; } = [];

    /// <summary>Minutos no ofício desde a última avaliação do dia.</summary>
    internal int TradeMinutesToday { get; set; }

    /// <summary>De 0, em paz, a <see cref="GameRules.Full"/>.</summary>
    public int Stress { get; internal set; } = DefaultStress;

    /// <summary>Quanto a pessoa está em dia com o lazer, de 0 a <see cref="GameRules.Full"/>.</summary>
    public int Leisure { get; internal set; } = DefaultLeisure;

    /// <summary>Se tirou umas horas de folga na roda.</summary>
    public bool IsTakingTimeOff { get; internal set; }

    /// <summary>Se está aqui de passagem ou a caminho do barco; visitantes não são moradores.</summary>
    public bool IsVisitor { get; internal set; }

    /// <summary>Se pediu para ficar e espera a resposta do jogador.</summary>
    public bool IsAskingToStay { get; internal set; }

    /// <summary>Se está indo para o barco, para partir.</summary>
    public bool IsBoarding { get; internal set; }

    /// <summary>Se o morador vai embora no próximo barco, caso nada melhore.</summary>
    public bool WantsToLeave { get; internal set; }

    /// <summary>Tempo no limite do estresse; diminui quando a pessoa melhora.</summary>
    public int UnhappyMinutes { get; internal set; }

    /// <summary>O que mais pesa no humor e desde quando; nulo antes de o humor entrar na partida.</summary>
    public Feeling? Feeling { get; internal set; }

    /// <summary>Minuto em que foi embora; nulo para quem está aqui.</summary>
    public long? DepartedAt { get; internal set; }

    /// <summary>Confiança no fundador, de 0 a 100.</summary>
    public int Trust { get; internal set; } = DefaultTrust;

    /// <summary>Quando foi punido por roubar; nulo para quem nunca foi.</summary>
    public long? PunishedAt { get; internal set; }

    /// <summary>Moedas no bolso. A casa gasta junto: ver <see cref="Colony.PurseOf"/>.</summary>
    public int Coins { get; internal set; }

    /// <summary>Dia da última refeição comprada na banca.</summary>
    public int MealDay { get; internal set; }

    /// <summary>Número da última edição do jornal que leu; zero se nenhuma.</summary>
    public int ReadEdition { get; internal set; }

    /// <summary>Dia do último passeio; um por dia basta.</summary>
    internal int StrolledDay { get; set; }

    public Order? Order { get; internal set; }

    /// <summary>Por que quem lidera parou de cortar árvores; nulo se não parou ou se já recebeu outra ordem.</summary>
    public IdleCause? CuttingHalt { get; internal set; }

    /// <summary>Quando enfrentou um lobo com a lança pela última vez; nulo se nunca.</summary>
    public long? FoughtAt { get; internal set; }

    /// <summary>Minutos que quem lidera passou parado, de dia, desde a última ordem do jogador.</summary>
    public int WaitedMinutes { get; internal set; }

    /// <summary>Se o jogador mandou quem lidera ficar onde está.</summary>
    public bool IsStaying { get; internal set; }

    public Cargo? Cargo { get; internal set; }

    internal Dictionary<NeedKind, Need> Needs { get; }

    /// <summary>Minutos já gastos na unidade que está coletando.</summary>
    internal int GatherProgress { get; set; }

    internal List<GridPosition> Path { get; set; } = [];

    /// <summary>Destino para o qual <see cref="Path"/> foi calculado.</summary>
    internal GridPosition? PathTarget { get; set; }

    public Need GetNeed(NeedKind kind) => Needs[kind];

    internal void SetOrder(Order? order)
    {
        Order = order;
        GatherProgress = 0;
        StoringMinutes = 0;
        ClearPath();
    }

    internal void ClearPath()
    {
        Path = [];
        PathTarget = null;
    }
}
