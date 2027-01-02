using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Rules;

/// <summary>
/// Números de balanceamento, lidos de <c>data/rules</c>. Necessidades e saúde vão de 0 a <see cref="Full"/>;
/// taxas são por minuto de jogo.
/// </summary>
public sealed record GameRules
{
    public const int Full = 10_000;

    public const int MonthsPerYear = 12;

    private const int ArrivalMonth = 9;

    /// <summary>Dias de um ano no calendário. A idade das pessoas tem ritmo próprio, em <see cref="SuccessionRule.DaysPerYearOfLife"/>.</summary>
    public required int DaysPerYear { get; init; }

    public required int NightStartHour { get; init; }

    public required int NightEndHour { get; init; }

    /// <summary>A partir desta hora, quem ainda não tem barraca deixa a tarefa e trabalha na sua.</summary>
    public required int FreeTimeHour { get; init; }

    public required int MinutesPerStraightStep { get; init; }

    public required int CarryCapacity { get; init; }

    /// <summary>Minutos diante do estoque para guardar a carga.</summary>
    public int StoreMinutes { get; init; }

    public required int BaseStorage { get; init; }

    /// <summary>Parte do custo devolvida ao demolir uma construção pronta, em porcentagem.</summary>
    public required int DemolitionRefundPercent { get; init; }

    public required HealthRule Health { get; init; }

    public required EnergyRule Energy { get; init; }

    public required RainRule Rain { get; init; }

    public required ClimateRule Climate { get; init; }

    public required IReadOnlyDictionary<Season, SeasonRule> Seasons { get; init; }

    /// <summary>Dias de cada uma das quatro estações.</summary>
    public int DaysPerSeason => Math.Max(1, DaysPerYear / 4);

    /// <summary>Ano do calendário em um dia da partida, a partir de 1.</summary>
    public int YearOf(int day) => ((day - 1) / DaysPerYear) + 1;

    public Season SeasonOf(int day) => (Season)((day - 1) / DaysPerSeason % Enum.GetValues<Season>().Length);

    /// <summary>Mês de um dia da partida, de 1 a 12. O grupo chega em setembro, começo da primavera no hemisfério sul.</summary>
    public int MonthOf(int day) => ((((day - 1) % DaysPerYear * MonthsPerYear / DaysPerYear) + ArrivalMonth - 1) % MonthsPerYear) + 1;

    /// <summary>
    /// Um número das estações ao longo do dia <paramref name="day"/>: o meio de cada estação tem o valor dela, e entre uma e
    /// outra ele muda aos poucos. Antes do meio da primeira primavera não há inverno de onde vir, e vale o dela.
    /// </summary>
    public int GradualPercent(int day, Func<SeasonRule, int> valueOf)
    {
        var count = Enum.GetValues<Season>().Length;
        var position = ((day - 0.5) / DaysPerSeason) - 0.5;
        if (position <= 0)
        {
            return valueOf(Seasons[Season.Spring]);
        }

        var from = (int)position;
        var t = position - from;
        var (a, b) = (valueOf(Seasons[(Season)(from % count)]), valueOf(Seasons[(Season)((from + 1) % count)]));
        return (int)Math.Round(a + ((b - a) * t * t * (3 - (2 * t))));
    }

    public required IReadOnlyDictionary<NeedKind, NeedRule> Needs { get; init; }

    public required IReadOnlyDictionary<NodeKind, NodeRule> Nodes { get; init; }

    public required IReadOnlyDictionary<BuildingKind, BuildingRule> Buildings { get; init; }

    /// <summary>Dia em que o grupo aprende a fabricar ferramentas.</summary>
    public required int CraftingDay { get; init; }

    /// <summary>Hora desse dia em que isso acontece, para não chegar junto com os outros desafios.</summary>
    public required int CraftingHour { get; init; }

    public required IReadOnlyDictionary<ToolKind, ToolRule> Tools { get; init; }

    /// <summary>Dia em que o grupo aprende a caçar e a costurar peles.</summary>
    public required int HuntingDay { get; init; }

    /// <summary>Frio que passa pela roupa de pele, em porcentagem.</summary>
    public required int CoatColdPercent { get; init; }

    public required IReadOnlyDictionary<AnimalKind, AnimalRule> Animals { get; init; }

    public required WolfRule Wolves { get; init; }

    public required DilemmaRule Dilemmas { get; init; }

    public required SettlementRule Settlement { get; init; }

    public required MoodRule Mood { get; init; }

    public required VisitRule Visits { get; init; }

    public required TrailRule Trails { get; init; }

    public required ForestRule Forest { get; init; }

    public required PlaceRule Places { get; init; }

    public required FieldRule Fields { get; init; }

    public required GrowthRule Growth { get; init; }

    public required UpkeepRule Upkeep { get; init; }

    public required MendingRule Mending { get; init; }

    public required HomeRule Homes { get; init; }

    public required ConsumptionRule Consumption { get; init; }

    public required DispositionRule Disposition { get; init; }

    public required LearningRule Learning { get; init; }

    public required RiskRule Risk { get; init; }

    public required ChoreRule Chores { get; init; }

    public required HusbandryRule Husbandry { get; init; }

    /// <summary>Bichos de criação; a chave é a espécie já no cercado.</summary>
    public required IReadOnlyDictionary<AnimalKind, LivestockRule> Livestock { get; init; }

    public required MemoryRule Memory { get; init; }

    public required TrustRule Trust { get; init; }

    public required SuccessionRule Succession { get; init; }

    public required CommunityRule Community { get; init; }

    public required PastimeRule Pastimes { get; init; }

    public required TradeRule Trades { get; init; }

    public required LedgerRule Ledger { get; init; }

    public required MarketRule Market { get; init; }

    public required BusinessRule Businesses { get; init; }

    public required NewspaperRule Newspaper { get; init; }

    public required BankRule Bank { get; init; }

    public required FounderRule Founder { get; init; }

    public required ShoalRule Shoals { get; init; }

    public required TorchRule Torches { get; init; }

    public required FirstMissionRule FirstMission { get; init; }

    public required ExplorationRule Exploration { get; init; }

    public required FirstWeekRule FirstWeek { get; init; }

    public required EveningRule Evening { get; init; }

    public required WeddingRule Weddings { get; init; }

    public required AdoptionRule Adoptions { get; init; }

    public required ProposalRule Proposals { get; init; }

    public required VowRule Vow { get; init; }

    public required HeritageRule Heritage { get; init; }

    public required DiscoveryRule Discoveries { get; init; }

    public required ColdNightRule ColdNight { get; init; }

    public required HaulingRule Hauling { get; init; }

    /// <summary>Falha cedo, com uma mensagem clara, se os dados estiverem incompletos ou incoerentes.</summary>
    public void Validate()
    {
        RequireAll(Needs, nameof(Needs));
        RequireAll(Seasons, nameof(Seasons));
        RequireAll(Nodes, nameof(Nodes));
        RequireAll(Tools, nameof(Tools));
        Require(
            Tools.Values.All(t => t is { Power: > 0, Uses: > 0, WorkMinutes: > 0 }
                && new[] { t.Node is not null, t.ForBuilding, t.Prey.Count > 0, t.IsClothing }.Count(isUse => isUse) == 1),
            "Cada ferramenta precisa de força, usos e um único trabalho.");
        RequireAll(Animals, nameof(Animals));
        Require(Animals.Values.All(a => a.StepMinutes > 0), "StepMinutes deve ser positivo.");
        Require(Animals.Values.All(a => a.CatchMinutes == 0 || (a.DressMinutes > 0 && a.DressMinutes < a.CatchMinutes)), "Aproveitar o bicho leva parte do tempo da caça.");
        Require(Wolves.IsValid, "A lança ajuda contra os lobos, mas não é garantia.");
        Require(
            Wolves is { MinutesPerWood: > 0, FireRadius: > 0, StalkStepMinutes: > 0 }
                && Wolves.DepartHour >= NightStartHour,
            "Os lobos saem da toca à noite, antes da meia-noite, e a lenha precisa durar.");
        RequireAll(Buildings, nameof(Buildings));
        RequireAll(Settlement.ReservePerPerson, nameof(Settlement.ReservePerPerson));
        RequireAll(Settlement.Weights, nameof(Settlement.Weights));
        RequireAll(Settlement.PriorityPercent, nameof(Settlement.PriorityPercent));
        RequireAll(Settlement.TargetPercent, nameof(Settlement.TargetPercent));
        Require(
            Settlement is { DecisionMinutes: > 0, PracticeMinutesPerPercent: > 0 },
            "DecisionMinutes e PracticeMinutesPerPercent devem ser positivos.");
        RequireAll(Mood.Weights, nameof(Mood.Weights));
        RequireAll(Mood.WorkPercent, nameof(Mood.WorkPercent));
        Require(
            Mood.CalmFrom < Mood.TenseFrom && Mood.TenseFrom < Mood.StressedFrom && Mood.StressedFrom < Full,
            "Os níveis de humor devem crescer até menos do que o máximo.");
        Require(
            Mood is { ChangePerMinute: > 0, MemoryDays: > 0, LeisureByFire: > 0, BondFrom: > 0 }
                && Mood.TimeOffBelow <= Mood.StressedTimeOffBelow && Mood.StressedTimeOffBelow < Mood.TimeOffUntil
                && Mood.StressedTimeOffBelow < Mood.LeisureByFireUntil
                && Mood.TimeOffUntil <= Full,
            "A folga deve começar com pouco lazer e terminar com bastante.");
        RequireAll(Visits.Weights, nameof(Visits.Weights));
        Require(
            Visits is { SailMinutes: > 0, StayDays: > 0, MaxParty: > 0, MinDaysBetween: > 0 }
                && Visits.GreetingAffinity >= 0 && Visits.GreetWithinMinutes > 0 && Visits.MinDaysBetween <= Visits.MaxDaysBetween && Visits.TravelerMinAge <= Visits.TravelerMaxAge
                && Visits.WarnAfterMinutes > 0 && Visits.WarnAfterMinutes < Visits.LeaveAfterMinutes
                && (Visits.ArrivalHour * 60) - Visits.SailMinutes >= NightEndHour * 60 && Visits.ArrivalHour < NightStartHour,
            "Os barcos chegam de dia, e quem vai embora avisa antes.");
        Require(
            Trails is { SpeedPercent: >= 100, FadesBelow: > 0 } && Trails.FadesBelow < Trails.AppearsFrom
                && Trails is { TrafficDays: > 0, StreetSteps: > 0 } && Trails.StreetSteps < Trails.MainSteps
                && Trails.AppearsFrom <= Trails.MaxWear,
            "Uma trilha some com menos uso do que precisa para surgir.");
        Require(
            Forest is { WindowDays: > 0 }
                && Forest.CriticalBelowPercent > 0
                && Forest.CriticalBelowPercent < Forest.SevereBelowPercent
                && Forest.SevereBelowPercent < Forest.AttentionBelowPercent
                && Forest.AttentionBelowPercent <= 100
                && Forest is { StumpDays: > 0, SeedlingDays: > 0, YoungDays: > 0, YoungWood: > 0, SeedReach: > 0, OldForestWood: >= 0 },
            "Os limiares da mata devem crescer de crítico até atenção, dentro de 0 a 100.");
        Require(Fields.IsValid && Buildings[BuildingKind.Field].Size == 2, "A lavoura precisa de quatro quadrados, e o cuidado sempre vale a pena.");
        Require(
            Growth.IsValid && Growth.MaxPeople >= Visits.MaxPeople && Growth.MaxPeople >= Succession.Births.MaxPeople,
            "A vila cresce a partir do tamanho que já aceitava, e com mais canteiros.");
        Require(Places.IsValid, "Conhecer um lugar pede mais trabalho do que já ter estado nele, e nunca castiga.");
        Require(
            Settlement is { PeoplePerStorehouse: > 0, TripsPerWorker: > 0 },
            "PeoplePerStorehouse e TripsPerWorker devem ser positivos.");
        Require(
            Upkeep is { WearPerDay: > 0, RepairMinutes: > 0, VarietyDays: > 0 } && Upkeep.LeaksBelow < Upkeep.RepairBelow && Upkeep.RepairBelow <= 100,
            "O conserto precisa começar antes de a construção falhar.");
        Require(Chores.IsValid, "O serviço ruim precisa de prazos, gente e quantidades possíveis.");
        Require(Risk.IsValid, "Nenhum acidente nasce de uma causa só, e todo ferimento sara.");
        Require(Learning.IsValid, "Quem começa um serviço rende menos, e aprender sempre resolve.");
        Require(Disposition.IsValid, "Acordar mal atrapalha o dia, mas não impede de trabalhar.");
        Require(Consumption.IsValid, "O que a vila grande gasta precisa avisar antes, e o cuidado sempre vale a pena.");
        Require(
            Mending is { BelowPercent: > 0 and < 100, CostPercent: > 0 and < 100, WorkPercent: > 0 and < 100 },
            "Consertar uma ferramenta deve sair mais barato e mais rápido do que fazer outra.");
        Require(
            Livestock.ContainsKey(AnimalKind.Hen) && Livestock.All(l => l.Value is { Capacity: > 2, HungryDays: > 0, TendMinutes: > 0, CaptureMinutes: > 0 }
                && Buildings[l.Value.Pen].Size > 1),
            "Cada bicho de criação precisa de um cercado com lugar para mais de um casal.");
        Require(
            Pastimes is { TurnMinutes: > 0, TurnsPerRest: > 0, HomeMinutes: > 0, LessonMinutes: > 0, AnimalMinutes: > 0, StrollMinutes: > 0 }
                && Pastimes.StrollFrom <= Pastimes.StrollTo,
            "Os passatempos precisam ter duração.");
        Require(
            Memory is { Capacity: > 0, FadePerDay: > 0, LastingFrom: > 0 and <= 100 },
            "A memória guarda ao menos um fato e só o marcante para sempre.");
        Trades.Validate();
        Ledger.Validate();
        Market.Validate();
        Businesses.Validate();
        Newspaper.Validate();
        Bank.Validate();
        Founder.Validate();
        Shoals.Validate();
        Evening.Validate();
        Require(Weddings.IsValid, "Os números do casamento são inválidos.");
        Require(Adoptions.IsValid, "Os números da adoção são inválidos.");
        Proposals.Validate();
        Vow.Validate();
        Heritage.Validate();
        Discoveries.Validate();
        ColdNight.Validate();
        Homes.Validate();
        Require(Evening.StartHour < NightStartHour, "O fim da tarde vem antes da noite.");
        Succession.Validate();
        RequireAll(Trust.DailyChange, nameof(Trust.DailyChange));
        Require(
            Trust is { DistrustsBelow: > 0, TrustsFrom: < 100, DaysToKeep: > 0, FeastMinutes: > 0 } && Trust.DistrustsBelow < Trust.TrustsFrom,
            "A confiança precisa ter um meio entre desconfiar e confiar, e as promessas, um prazo.");
        Require(
            Community is { ForestDays: > 0, RhythmDays: > 0, FoodStolen: > 0 } && Community.RepeatDays > Community.ForestDays,
            "Um acordo termina antes de o mesmo dilema voltar.");
        Require(Torches is { Max: > 0, Radius: > 0 } && Torches.SafeFrom <= Torches.Max, "SafeFrom não pode passar do máximo de tochas.");
        Require(Buildings.Values.All(b => b.Size > 0), "Size deve ser positivo.");
        Require(DaysPerYear > 0, "DaysPerYear deve ser positivo.");
        Require(MinutesPerStraightStep > 0, "MinutesPerStraightStep deve ser positivo.");
        Require(CarryCapacity > 0, "CarryCapacity deve ser positivo.");
        Require(
            NightEndHour is >= 0 and < 24 && NightStartHour is > 0 and < 24 && NightEndHour < NightStartHour,
            "A noite deve começar depois da hora em que termina.");
        Require(DemolitionRefundPercent is >= 0 and <= 100, "DemolitionRefundPercent deve ir de 0 a 100.");
        Require(Needs.Values.All(n => n.StartDay >= 1), "StartDay deve ser 1 ou mais.");
        Require(FreeTimeHour is >= 0 and < 24, "FreeTimeHour deve ir de 0 a 23.");
        Require(
            Buildings[BuildingKind.Tent].WoodCost <= CarryCapacity,
            "Uma pessoa precisa conseguir carregar a madeira da própria barraca.");
        Require(
            Rain.MinHours > 0 && Rain.MinHours <= Rain.MaxHours && Rain.MaxHours <= 22 - NightEndHour,
            "A chuva precisa caber entre o amanhecer e a meia-noite.");
        Require(Seasons.Values.All(s => s.FirewoodPercent > 0), "FirewoodPercent deve ser positivo.");
        Require(Rain.MinutesPerWaterUnit > 0, "MinutesPerWaterUnit deve ser positivo.");
        Require(Climate is { ColdestHour: >= 0, DailySwing: >= 0, DayVariation: >= 0, RainCoolingMinutes: > 0, SnowPerHour: >= 0, MeltPerHourPerDegree: > 0, TrendPerHour: > 0 }
            && Climate.ColdestHour < Climate.WarmestHour && Climate.WarmestHour < 24, "Clima inválido.");
        Require(Rain.WarmUpBelow < Rain.WarmUntil && Rain.WarmUntil <= Full, "WarmUntil deve passar de WarmUpBelow.");
        Require(
            Energy.RestBelow > 0 && Energy.RestBelow < Energy.TiredBelow && Energy.RestBelow < Energy.RestUntil
                && Energy.RestUntil <= Full && Energy.RestRecovery > 0,
            "A pausa deve começar com o cansaço e terminar com o fôlego recuperado.");
        Require(Nodes.Values.All(n => n.MinutesPerUnit > 0), "MinutesPerUnit deve ser positivo.");
        Require(Buildings.Values.All(b => b.WorkMinutes > 0), "WorkMinutes deve ser positivo.");
    }

    private static void RequireAll<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> values, string name)
        where TKey : struct, Enum
    {
        foreach (var key in Enum.GetValues<TKey>())
        {
            Require(values.ContainsKey(key), $"{name}: falta {key}.");
        }
    }

    internal static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new FormatException($"Regras inválidas. {message}");
        }
    }
}

public sealed record HealthRule
{
    /// <summary>Saúde perdida para cada necessidade zerada.</summary>
    public required int LossPerMinute { get; init; }

    public required int RecoveryPerMinute { get; init; }

    /// <summary>A saúde só se recupera com todas as necessidades acima deste valor.</summary>
    public required int RecoverAbove { get; init; }
}

/// <summary>Chuva e como o grupo reage a ela.</summary>
public sealed record RainRule
{
    /// <summary>Dia da primeira chuva.</summary>
    public required int FirstDay { get; init; }

    public required int MinHours { get; init; }

    public required int MaxHours { get; init; }

    /// <summary>Calor perdido por minuto por quem está na chuva.</summary>
    public required int ColdPerMinute { get; init; }

    /// <summary>Calor recuperado por minuto dentro da própria barraca.</summary>
    public required int WarmUpPerMinute { get; init; }

    /// <summary>Com menos calor do que isto, a pessoa vai se aquecer na barraca.</summary>
    public required int WarmUpBelow { get; init; }

    public required int WarmUntil { get; init; }

    /// <summary>Minutos de chuva para o armazém recolher uma unidade de água.</summary>
    public required int MinutesPerWaterUnit { get; init; }
}

/// <summary>Efeitos de uma estação, em porcentagem do normal.</summary>
public sealed record SeasonRule
{
    /// <summary>Chance de chover em cada dia.</summary>
    public required int RainPercent { get; init; }

    /// <summary>Temperatura média no meio da estação, em décimos de °C.</summary>
    public required int Temperature { get; init; }

    /// <summary>Ritmo de crescimento das frutas, de 0 a 100.</summary>
    public required int BerryGrowthPercent { get; init; }

    /// <summary>Ritmo com que os cardumes se refazem, de 0 a 100.</summary>
    public required int FishGrowthPercent { get; init; }

    public required int ColdPercent { get; init; }

    public required int HungerPercent { get; init; }

    /// <summary>Chance de os lobos aparecerem em cada noite.</summary>
    public required int WolfPercent { get; init; }

    /// <summary>Lenha que a fogueira gasta por noite.</summary>
    public int FirewoodPercent { get; init; } = 100;

    /// <summary>Calor perdido por minuto da noite dentro da barraca por quem não tem roupa de pele.</summary>
    public int TentColdPerMinute { get; init; }

    /// <summary>O mesmo, com as brasas da fogueira acesa aquecendo as barracas.</summary>
    public int TentColdWithFirePerMinute { get; init; }
}

/// <summary>Fôlego: o trabalho gasta conforme o esforço da fonte ou da obra; parar e dormir recuperam.</summary>
public sealed record EnergyRule
{
    /// <summary>Abaixo deste valor a pessoa mostra cansaço, mas continua trabalhando.</summary>
    public required int TiredBelow { get; init; }

    /// <summary>Abaixo deste valor a pessoa para o trabalho e descansa.</summary>
    public required int RestBelow { get; init; }

    /// <summary>A pausa termina ao chegar neste valor.</summary>
    public required int RestUntil { get; init; }

    public required int WalkingLoss { get; init; }

    public required int IdleRecovery { get; init; }

    public required int RestRecovery { get; init; }

    /// <summary>Recuperação de quem dorme na própria barraca.</summary>
    public required int SleepRecovery { get; init; }
}

public sealed record NeedRule
{
    /// <summary>Dia em que o desafio começa. Antes disso, a necessidade não cai.</summary>
    public required int StartDay { get; init; }

    public required int LossPerMinute { get; init; }

    /// <summary>Recuperação por minuto. Usada só pelo abrigo; comida e água recuperam por unidade.</summary>
    public int RecoveryPerMinute { get; init; }

    /// <summary>Quanto uma unidade de recurso repõe.</summary>
    public int RestoredPerUnit { get; init; }

    /// <summary>O habitante consome quando a necessidade cai abaixo deste valor.</summary>
    public int ConsumeBelow { get; init; }

    /// <summary>Quanto dura a pausa para beber ou comer.</summary>
    public int ConsumeMinutes { get; init; }
}

public sealed record NodeRule
{
    public required ResourceKind Resource { get; init; }

    /// <summary>Quantidade máxima; zero significa inesgotável.</summary>
    public required int Capacity { get; init; }

    public required int MinutesPerUnit { get; init; }

    /// <summary>Se é impossível coletar com as mãos.</summary>
    public bool RequiresTool { get; init; }

    /// <summary>Fôlego gasto por minuto de coleta.</summary>
    public required int Effort { get; init; }

    /// <summary>Minutos para repor uma unidade; zero significa que não se renova.</summary>
    public required int RegrowMinutes { get; init; }
}

public sealed record BuildingRule
{
    /// <summary>Dia em que a construção é liberada para o jogador.</summary>
    public required int AvailableDay { get; init; }

    public required int WoodCost { get; init; }

    public int StoneCost { get; init; }

    public required int WorkMinutes { get; init; }

    /// <summary>Fôlego gasto por minuto de trabalho na obra.</summary>
    public required int Effort { get; init; }

    public int StorageBonus { get; init; }

    /// <summary>Lado do quadrado que ela ocupa, em células; a posição é o canto de menor x e y.</summary>
    public int Size { get; init; } = 1;
}

/// <summary>Uma espécie. Só as que têm <see cref="CatchMinutes"/> são caçadas.</summary>
public sealed record AnimalRule
{
    /// <summary>Quantos cabem na ilha; zero para quem não nasce nela.</summary>
    public int Capacity { get; init; }

    /// <summary>Chance de nascer um filhote a cada amanhecer.</summary>
    public int BirthPercent { get; init; }

    /// <summary>Até quantas células de casa o animal passeia.</summary>
    public int Range { get; init; }

    public required int StepMinutes { get; init; }

    /// <summary>Chance de dar um passo em cada minuto parado.</summary>
    public int WanderPercent { get; init; }

    public int CatchMinutes { get; init; }

    /// <summary>Parte desse tempo em que, com o bicho no chão, se separam a carne e a pele.</summary>
    public int DressMinutes { get; init; }

    public int CatchPercent { get; init; }

    public int Effort { get; init; }

    public int Meat { get; init; }

    public int Hides { get; init; }

    /// <summary>Saúde perdida por quem é ferido pelo animal.</summary>
    public int Bite { get; init; }
}

/// <summary>Quando os dilemas aparecem e o preço de cada opção.</summary>
public sealed record DilemmaRule
{
    public required int Hour { get; init; }

    public required int WinterFoodDay { get; init; }

    /// <summary>Do segundo inverno em diante, a pergunta da comida volta quando há menos que esta parte do necessário.</summary>
    public required int ShortWinterPercent { get; init; }

    public required int CastawaysDay { get; init; }

    /// <summary>Fome no inverno de quem divide a comida, no lugar da porcentagem da estação.</summary>
    public required int RationHungerPercent { get; init; }

    /// <summary>Quanto o descanso rende para quem come pouco.</summary>
    public required int RationRestPercent { get; init; }

    /// <summary>Comida dada aos náufragos que seguem viagem.</summary>
    public required int FoodGift { get; init; }

    public required int CastawayHealth { get; init; }

    /// <summary>Nível da fome com que os náufragos chegam.</summary>
    public required int CastawayFood { get; init; }
}

/// <summary>O que os moradores guardam da história. O peso de um fato vai de 0 a 100.</summary>
public sealed record MemoryRule
{
    public required int Capacity { get; init; }

    /// <summary>A partir deste peso, a lembrança nunca some.</summary>
    public required int LastingFrom { get; init; }

    public required int FadePerDay { get; init; }
}

/// <summary>Confiança no fundador, de 0 a 100, promessas e festas.</summary>
public sealed record TrustRule
{
    public required int StartDay { get; init; }

    /// <summary>Até este valor, a pessoa ignora as prioridades do jogador.</summary>
    public required int DistrustsBelow { get; init; }

    public required int TrustsFrom { get; init; }

    public required int TrustedWorkPercent { get; init; }

    public required IReadOnlyDictionary<MoodLevel, int> DailyChange { get; init; }

    public required int KeptForAll { get; init; }

    public required int KeptForAsker { get; init; }

    public required int BrokenForAll { get; init; }

    public required int BrokenForAsker { get; init; }

    public required int RefusedForAsker { get; init; }

    public required int DaysToKeep { get; init; }

    public required int DaysBetweenRequests { get; init; }

    /// <summary>Parte da reserva de comida que se pede para guardar, em porcentagem.</summary>
    public required int FoodPercent { get; init; }

    public required int FeastFoodPerPerson { get; init; }

    public required int FeastLeisure { get; init; }

    public required int FeastMinutes { get; init; }

    public required int DaysBetweenFeasts { get; init; }
}

/// <summary>Dilemas de quem vive junto e por quanto tempo cada acordo vale.</summary>
public sealed record PastimeRule
{
    public required int StartDay { get; init; }

    /// <summary>De quanto em quanto tempo a pessoa muda de ideia sobre o que fazer.</summary>
    public required int TurnMinutes { get; init; }

    /// <summary>Uma a cada tantas rodadas é de descanso na roda.</summary>
    public required int TurnsPerRest { get; init; }

    /// <summary>Lazer ganho por minuto em boa companhia ou com os bichos.</summary>
    public required int Leisure { get; init; }

    public required int HomeLevels { get; init; }

    public required int HomeMinutes { get; init; }

    public required int HomeWoodCost { get; init; }

    public required int HomeEffort { get; init; }

    /// <summary>Diferença de rendimento, em pontos, para uma lição valer a pena.</summary>
    public required int TeachesFrom { get; init; }

    public required int LessonMinutes { get; init; }

    /// <summary>Quanto um minuto de lição vale em minutos de prática.</summary>
    public required int LessonPractice { get; init; }

    public required int LessonWithin { get; init; }

    public required int AnimalMinutes { get; init; }

    public required int CaredEggsPercent { get; init; }

    public required int PaveDay { get; init; }

    /// <summary>Uso da trilha a partir do qual vale a pena calçar.</summary>
    public required int PaveWear { get; init; }

    public required int PaveMinutes { get; init; }

    public required int PaveStoneCost { get; init; }

    public required int PaveEffort { get; init; }

    /// <summary>Pedra a mais que o grupo junta enquanto houver trilha para calçar.</summary>
    public required int PaveStoneReserve { get; init; }

    public required int PavedSpeedPercent { get; init; }

    public required int PlantMinutes { get; init; }

    public required int PlantEffort { get; init; }

    public required int PlantWithin { get; init; }

    /// <summary>Quantas vezes mais depressa cresce a árvore plantada.</summary>
    public required int PlantedGrowth { get; init; }

    public required int StrollMinutes { get; init; }

    public required int StrollFrom { get; init; }

    public required int StrollTo { get; init; }

    public required int StrollHoursBeforeNight { get; init; }
}

public sealed record CommunityRule
{
    public required int FirstDay { get; init; }

    /// <summary>Folga entre um pedido ou dilema e o seguinte.</summary>
    public required int DaysBetween { get; init; }

    public required int RepeatDays { get; init; }

    public required int FoodStolen { get; init; }

    /// <summary>Estresse menos quarenta vezes a confiança; a partir daqui alguém rouba.</summary>
    public required int ThiefFrom { get; init; }

    public required int PunishedTrust { get; init; }

    public required int ForgivenTrust { get; init; }

    public required int SharedFoodPerPerson { get; init; }

    /// <summary>Árvores já ralas para o dilema da mata, em porcentagem.</summary>
    public required int ForestCutPercent { get; init; }

    public required int ForestDays { get; init; }

    public required int ForestTrust { get; init; }

    public required int SpareWoodPercent { get; init; }

    public required int CutWoodPercent { get; init; }

    public required int RhythmDays { get; init; }

    public required int PushWorkPercent { get; init; }

    /// <summary>Mudança na confiança de todos; o que não está aqui não muda.</summary>
    public required IReadOnlyDictionary<DilemmaChoice, int> TrustChange { get; init; }
}

/// <summary>Tochas: luz contra os lobos em volta do assentamento.</summary>
public sealed record TorchRule
{
    public required int Max { get; init; }

    public required int Radius { get; init; }

    /// <summary>Tochas acesas para as noites serem seguras.</summary>
    public required int SafeFrom { get; init; }
}

/// <summary>Lobos à noite e a fogueira que os afasta.</summary>
public sealed record WolfRule
{
    /// <summary>Dia da primeira visita, que é certa. O aviso chega ao meio-dia.</summary>
    public required int FirstDay { get; init; }

    /// <summary>A toca fica no canto mais longe, até esta quantidade de passos do acampamento.</summary>
    public required int DenWithin { get; init; }

    /// <summary>Quando saem da toca e uivam. Chegam à beira da luz perto de uma hora depois.</summary>
    public required int DepartHour { get; init; }

    /// <summary>Minutos por célula quando vêm andando ou rondam; correndo vale o passo do animal.</summary>
    public required int StalkStepMinutes { get; init; }

    /// <summary>Quanto da ronda a matilha passa parada, olhando.</summary>
    public required int WatchPercent { get; init; }

    public required int PackSize { get; init; }

    /// <summary>Células em volta do acampamento protegidas pela fogueira acesa.</summary>
    public required int FireRadius { get; init; }

    /// <summary>Quanto dura uma unidade de madeira na fogueira.</summary>
    public required int MinutesPerWood { get; init; }

    public required int FoodStolen { get; init; }

    /// <summary>De cada cem lobos que atacam quem tem uma lança, quantos recuam.</summary>
    public required int SpearPercent { get; init; }

    /// <summary>Quanto cada pessoa por perto ajuda, até duas: gente e barulho afugentam.</summary>
    public required int CompanyGain { get; init; }

    /// <summary>Quanto ajuda conhecer bem o caminho deles.</summary>
    public required int TrailGain { get; init; }

    /// <summary>Quanto a fome do inverno os torna mais ousados.</summary>
    public required int HungerLoss { get; init; }

    /// <summary>Quanto a matilha junta atrapalha.</summary>
    public required int PackLoss { get; init; }

    /// <summary>O tamanho da mordida em quem se defendeu com a lança; sem ela, 100.</summary>
    public required int SpearBitePercent { get; init; }

    /// <summary>Minutos parado em cada ponto da trilha, lendo as pegadas.</summary>
    public required int LookMinutes { get; init; }

    /// <summary>Minutos em que a pessoa fica firme no lugar, com a lança apontada para o lobo.</summary>
    public required int FendMinutes { get; init; }

    internal bool IsValid => SpearPercent is > 0 and < 100 && SpearBitePercent is > 0 and <= 100 && LookMinutes > 0 && FendMinutes > 0
        && CompanyGain >= 0 && TrailGain >= 0 && HungerLoss >= 0 && PackLoss >= 0;
}

/// <summary>Uma ferramenta serve a um tipo de fonte, às obras ou à caça; a roupa só é vestida.</summary>
public sealed record ToolRule
{
    public NodeKind? Node { get; init; }

    public bool ForBuilding { get; init; }

    /// <summary>Animais que ela enfrenta.</summary>
    public IReadOnlyList<AnimalKind> Prey { get; init; } = [];

    public bool IsClothing { get; init; }

    /// <summary>Rendimento por minuto; com as mãos é 1.</summary>
    public required int Power { get; init; }

    /// <summary>Esforço do trabalho com ela, em relação ao feito com as mãos.</summary>
    public required int EffortPercent { get; init; }

    public required int Uses { get; init; }

    public required int WoodCost { get; init; }

    public required int StoneCost { get; init; }

    public int HideCost { get; init; }

    public required int WorkMinutes { get; init; }

    /// <summary>Fôlego gasto por minuto para fabricá-la.</summary>
    public required int Effort { get; init; }

    public bool NeedsWorkbench { get; init; }
}

/// <summary>Conserto de ferramentas na bancada, em partes do que custa fazer uma nova.</summary>
public sealed record MendingRule
{
    /// <summary>Com menos do que isto dos usos, vale consertar.</summary>
    public required int BelowPercent { get; init; }

    public required int CostPercent { get; init; }

    public required int WorkPercent { get; init; }

    /// <summary>Arredonda para o mais perto, e nunca sai de graça.</summary>
    public (int Wood, int Stone) CostOf(ToolRule tool)
    {
        if (tool.IsClothing)
        {
            return (0, 0);
        }

        var (wood, stone) = (Part(tool.WoodCost), Part(tool.StoneCost));
        return wood + stone > 0 ? (wood, stone) : (1, 0);
    }

    private int Part(int cost) => ((cost * CostPercent) + 50) / 100;
}

/// <summary>Como os moradores do assentamento escolhem o próprio trabalho.</summary>
public sealed record SettlementRule
{
    /// <summary>Dia em que o acampamento vira assentamento.</summary>
    public required int StartDay { get; init; }

    /// <summary>De quanto em quanto tempo cada morador reavalia o que está fazendo.</summary>
    public required int DecisionMinutes { get; init; }

    /// <summary>Parte da meta abaixo da qual alguém começa a repor o estoque.</summary>
    public required int RefillBelowPercent { get; init; }

    /// <summary>Avisa quando a água ou a comida duram menos do que isto, em décimos de dia.</summary>
    public required int WarnBelowTenthsOfDay { get; init; }

    /// <summary>Meta de estoque por pessoa.</summary>
    public required IReadOnlyDictionary<ResourceKind, int> ReservePerPerson { get; init; }

    /// <summary>Importância de cada meta quando faltam partes iguais.</summary>
    public required IReadOnlyDictionary<Goal, int> Weights { get; init; }

    /// <summary>Quanto a prioridade do jogador muda a chance de alguém escolher a meta.</summary>
    public required IReadOnlyDictionary<PriorityLevel, int> PriorityPercent { get; init; }

    /// <summary>Quanto a prioridade do jogador muda a meta de estoque.</summary>
    public required IReadOnlyDictionary<PriorityLevel, int> TargetPercent { get; init; }

    /// <summary>Minutos de trabalho que rendem um ponto percentual de aptidão.</summary>
    public required int PracticeMinutesPerPercent { get; init; }

    public required int MaxPracticePercent { get; init; }

    /// <summary>Viagens que se espera de cada um; mais gente do que isso pede vai fazer outra coisa.</summary>
    public required int TripsPerWorker { get; init; }

    /// <summary>A cada tantos moradores, o grupo pode erguer mais um armazém.</summary>
    public required int PeoplePerStorehouse { get; init; }
}

/// <summary>Humor, lazer e relações. O estresse caminha até <see cref="BaseStress"/> mais os pesos das causas.</summary>
public sealed record MoodRule
{
    /// <summary>Dia em que o humor entra na partida.</summary>
    public required int StartDay { get; init; }

    public required int BaseStress { get; init; }

    /// <summary>O quanto o estresse muda, no máximo, em um minuto.</summary>
    public required int ChangePerMinute { get; init; }

    public required int CalmFrom { get; init; }

    public required int TenseFrom { get; init; }

    public required int StressedFrom { get; init; }

    /// <summary>Idade em que o humor de uma criança começa a aparecer.</summary>
    public required int ShowsFromAge { get; init; }

    /// <summary>Uma necessidade abaixo deste valor pesa no humor.</summary>
    public required int NeedBelow { get; init; }

    /// <summary>Dias até uma lembrança, boa ou ruim, sumir.</summary>
    public required int MemoryDays { get; init; }

    /// <summary>Peso de cada causa; os negativos aliviam.</summary>
    public required IReadOnlyDictionary<MoodCause, int> Weights { get; init; }

    /// <summary>Rendimento no trabalho em cada humor.</summary>
    public required IReadOnlyDictionary<MoodLevel, int> WorkPercent { get; init; }

    public required int LeisureLossWorking { get; init; }

    /// <summary>Lazer ganho por minuto em volta da fogueira.</summary>
    public required int LeisureByFire { get; init; }

    /// <summary>Até onde a fogueira distrai alguém.</summary>
    public required int LeisureByFireUntil { get; init; }

    /// <summary>O mesmo, na roda de conversa, sem esse limite.</summary>
    public required int LeisureByCircle { get; init; }

    /// <summary>Com menos lazer do que isto, a pessoa tira uma folga, se nada estiver faltando.</summary>
    public required int TimeOffBelow { get; init; }

    /// <summary>O limite de quem está muito estressado, que para mesmo quando falta algo.</summary>
    public required int StressedTimeOffBelow { get; init; }

    public required int TimeOffUntil { get; init; }

    /// <summary>Distância, em células, em que duas pessoas convivem.</summary>
    public required int TogetherWithin { get; init; }

    /// <summary>Afinidade a cada dez minutos no trabalho, perto um do outro.</summary>
    public required int AffinityNearby { get; init; }

    public required int AffinityAtLeisure { get; init; }

    /// <summary>Chance de dois gênios não combinarem.</summary>
    public required int ClashPercent { get; init; }

    /// <summary>Chance de dois gênios combinarem bem; os outros ficam só conhecidos.</summary>
    public required int GetAlongPercent { get; init; }

    /// <summary>Amigos que contam no humor de alguém.</summary>
    public required int FriendsThatCount { get; init; }

    /// <summary>Afinidade que faz amigos; o mesmo valor negativo faz rivais.</summary>
    public required int BondFrom { get; init; }

    public required int CoupleFrom { get; init; }

    public required int AdultAge { get; init; }

    /// <summary>Quanto ter um amigo no mesmo trabalho aumenta a vontade de escolhê-lo.</summary>
    public required int FriendWorkPercent { get; init; }

    /// <summary>O mesmo para um rival; com 0, ela só entra no trabalho dele quando falta para o dia.</summary>
    public required int RivalWorkPercent { get; init; }

    /// <summary>Quanto a afinidade cai quando um fato vira mágoa.</summary>
    public required int GrievanceCost { get; init; }

    public required int GrievancesFromDay { get; init; }

    /// <summary>Dias até o mesmo tipo de fato magoar mais alguém na vila.</summary>
    public required int GrievanceRepeatDays { get; init; }

    /// <summary>A causa do humor só troca quando pesa menos do que isto em relação à mais forte.</summary>
    public required int CauseHoldsPercent { get; init; }
}

/// <summary>Barcos de passagem, visitantes e moradores que vão embora.</summary>
public sealed record VisitRule
{
    /// <summary>Dia a partir do qual o primeiro barco aparece.</summary>
    public required int FirstDay { get; init; }

    public required int ArrivalHour { get; init; }

    /// <summary>Tempo entre o barco ser avistado e chegar, e entre partir e sumir.</summary>
    public required int SailMinutes { get; init; }

    public required int StayDays { get; init; }

    public required int MinDaysBetween { get; init; }

    public required int MaxDaysBetween { get; init; }

    /// <summary>Dias até alguém que já veio poder voltar.</summary>
    public required int ReturnDays { get; init; }

    public required int MaxParty { get; init; }

    /// <summary>Com tantos moradores, ninguém mais quer ficar.</summary>
    public required int MaxPeople { get; init; }

    /// <summary>Idades dos desconhecidos que chegam depois dos visitantes do cenário.</summary>
    public required int TravelerMinAge { get; init; }

    public required int TravelerMaxAge { get; init; }

    /// <summary>Com até este número de moradores, o lugar atrai quem quer ajudar.</summary>
    public required int FewPeopleUpTo { get; init; }

    /// <summary>Soma das causas a partir da qual o visitante pede para ficar.</summary>
    public required int StayFrom { get; init; }

    /// <summary>Comida farta e pouca comida, em décimos de dia.</summary>
    public required int PlentyOfFoodFrom { get; init; }

    public required int LittleFoodBelow { get; init; }

    /// <summary>Estresse médio abaixo do qual o grupo parece feliz.</summary>
    public required int HappyBelow { get; init; }

    /// <summary>Afinidade, boa ou ruim, que o visitante já percebe.</summary>
    public required int NoticesAffinity { get; init; }

    /// <summary>Simpatia com que começam quem recebe na praia e quem chega.</summary>
    public required int GreetingAffinity { get; init; }

    /// <summary>Até quantos minutos depois de o barco encostar ainda é hora de receber alguém.</summary>
    public required int GreetWithinMinutes { get; init; }

    /// <summary>Peso de cada causa; os negativos afastam.</summary>
    public required IReadOnlyDictionary<VisitCause, int> Weights { get; init; }

    /// <summary>Tempo no limite do estresse até a pessoa avisar que pensa em partir.</summary>
    public required int WarnAfterMinutes { get; init; }

    /// <summary>Tempo no limite até ela decidir ir no próximo barco.</summary>
    public required int LeaveAfterMinutes { get; init; }
}

/// <summary>Trilhas, medidas em passos dados sobre uma célula.</summary>
public sealed record TrailRule
{
    public required int AppearsFrom { get; init; }

    public required int FadesBelow { get; init; }

    public required int MaxWear { get; init; }

    /// <summary>Parte do desgaste que o mato recupera a cada dia.</summary>
    public required int RegrowPercent { get; init; }

    /// <summary>Velocidade na trilha, em relação ao chão comum.</summary>
    public required int SpeedPercent { get; init; }

    /// <summary>Quantos dias entram na média de passos que diz o movimento de um caminho.</summary>
    public required int TrafficDays { get; init; }

    /// <summary>Passos por dia a partir dos quais vale calçar a trilha, e ela conta como rua.</summary>
    public required int StreetSteps { get; init; }

    /// <summary>Passos por dia de uma rua principal.</summary>
    public required int MainSteps { get; init; }

    /// <summary>Células de trilha até o grupo comentar a novidade.</summary>
    public required int NoticedFrom { get; init; }
}

/// <summary>
/// A mata que lembra: janela de leitura e limiares de disponibilidade, em porcentagem.
/// O resto diz como a mata cresce: quantos dias uma árvore passa em cada idade e quanta madeira ela tem.
/// </summary>
public sealed record ForestRule
{
    /// <summary>Dias de cada janela de tendência. Três dias são uma estação.</summary>
    public required int WindowDays { get; init; }

    /// <summary>Abaixo disto, a mata pede atenção.</summary>
    public required int AttentionBelowPercent { get; init; }

    /// <summary>Abaixo disto, a mata está severamente explorada.</summary>
    public required int SevereBelowPercent { get; init; }

    /// <summary>Abaixo disto, a mata está crítica.</summary>
    public required int CriticalBelowPercent { get; init; }

    /// <summary>Dias até o toco apodrecer e uma muda nascer por perto.</summary>
    public required int StumpDays { get; init; }

    public required int SeedlingDays { get; init; }

    public required int YoungDays { get; init; }

    /// <summary>Madeira de uma árvore jovem.</summary>
    public required int YoungWood { get; init; }

    /// <summary>Até onde a semente de uma árvore adulta chega, em quadrados.</summary>
    public required int SeedReach { get; init; }

    /// <summary>Até esta distância do acampamento, a mata não avança sobre o campo: lá é lugar de construir.</summary>
    public required int ClearOfCamp { get; init; }

    /// <summary>Quanta madeira a mais tem cada árvore da mata antiga.</summary>
    public required int OldForestWood { get; init; }

    /// <summary>Quantos pontos a mata precisa ganhar no descanso para receber um nome.</summary>
    public required int NamedFromPercent { get; init; }
}

/// <summary>Desgaste das construções, de 100 a 0, e variedade da comida.</summary>
public sealed record UpkeepRule
{
    /// <summary>Dia em que o tempo passa a gastar as construções.</summary>
    public required int StartDay { get; init; }

    /// <summary>Desgaste mínimo por dia; o máximo é quase o dobro.</summary>
    public required int WearPerDay { get; init; }

    /// <summary>Desgaste a mais por hora de chuva ou neve.</summary>
    public required int WearPerWetHour { get; init; }

    public required int RepairBelow { get; init; }

    /// <summary>Abaixo disto o telhado tem goteira, e a cerca cai.</summary>
    public required int LeaksBelow { get; init; }

    public required int WoodCost { get; init; }

    public required int RepairMinutes { get; init; }

    /// <summary>Dia em que a variedade da comida passa a contar no humor.</summary>
    public required int VarietyDay { get; init; }

    /// <summary>Por quantos dias um tipo de comida ainda é lembrado.</summary>
    public required int VarietyDays { get; init; }

    /// <summary>Tipos de comida que alegram.</summary>
    public required int VariedFrom { get; init; }
}

/// <summary>O que vale para todos os bichos de criação.</summary>
public sealed record HusbandryRule
{
    /// <summary>Fôlego gasto por minuto com eles.</summary>
    public required int Effort { get; init; }

    /// <summary>Chance de a cerca inteira segurar um lobo.</summary>
    public required int FenceHoldsPercent { get; init; }
}

/// <summary>Uma espécie de criação.</summary>
public sealed record LivestockRule
{
    public required int StartDay { get; init; }

    public required BuildingKind Pen { get; init; }

    /// <summary>Espécie do mato de onde ela vem, se houver.</summary>
    public AnimalKind? Wild { get; init; }

    public required int Capacity { get; init; }

    public required int CaptureMinutes { get; init; }

    public required int CapturePercent { get; init; }

    public required int TendMinutes { get; init; }

    /// <summary>Décimos de comida por bicho a cada dia.</summary>
    public required int FeedTenths { get; init; }

    /// <summary>No inverno não há pasto.</summary>
    public required int WinterFeedPercent { get; init; }

    /// <summary>Dias sem trato até um deles fugir.</summary>
    public required int HungryDays { get; init; }

    public required int GrowDays { get; init; }

    public required int BirthPercent { get; init; }

    /// <summary>Chance de cada adulto botar um ovo por dia.</summary>
    public int EggsPercent { get; init; }

    public int WinterEggsPercent { get; init; }

    public required int SlaughterMinutes { get; init; }

    public required int Meat { get; init; }

    public int Hides { get; init; }
}
