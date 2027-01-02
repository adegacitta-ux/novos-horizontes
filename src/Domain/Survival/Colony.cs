using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Estado da partida e os comandos do jogador. A simulação avança em <see cref="Tick"/>, um minuto por vez,
/// e o acaso do clima vem de uma semente: o mesmo estado com os mesmos comandos dá sempre o mesmo resultado.
/// </summary>
public sealed partial class Colony
{
    private const int MaxEvents = 100;

    private readonly List<Person> _people = [];
    private readonly List<WorkCoverage> _workCoverages = [];
    private readonly List<ResourceNode> _nodes = [];

    /// <summary>A fonte de cada célula: quem escolhe um lugar pergunta isso para a ilha inteira.</summary>
    private readonly Dictionary<GridPosition, ResourceNode> _nodeByCell = [];
    private readonly List<Building> _buildings = [];
    private readonly Dictionary<ResourceKind, int> _stock =
        Enum.GetValues<ResourceKind>().ToDictionary(kind => kind, _ => 0);
    private readonly List<GameEvent> _events = [];
    private int _nextBuildingId = 1;

    private Colony(GameRules rules, WorldMap map, string scenarioId, GridPosition camp, GameTime time, int seed)
    {
        rules.Validate();
        Rules = rules;
        Map = map;
        ScenarioId = scenarioId;
        Camp = camp;
        Time = time;
        Seed = seed;
    }

    public GameRules Rules { get; }

    public WorldMap Map { get; }

    public string ScenarioId { get; }

    /// <summary>Acampamento, onde o grupo guarda recursos; na praia do desembarque até o jogador escolher o lugar.</summary>
    public GridPosition Camp { get; private set; }

    public GameTime Time { get; private set; }

    public IReadOnlyList<Person> People => _people;

    /// <summary>Coberturas temporárias de trabalho ainda ativas ou concluídas nesta partida.</summary>
    public IReadOnlyList<WorkCoverage> WorkCoverages => _workCoverages;

    public IReadOnlyList<ResourceNode> Nodes => _nodes;

    public IReadOnlyList<Building> Buildings => _buildings;

    public IReadOnlyDictionary<ResourceKind, int> Stock => _stock;

    /// <summary>Fatos recentes, do mais antigo ao mais novo.</summary>
    public IReadOnlyList<GameEvent> Events => _events;

    public Person Founder => _people.Find(p => p.IsFounder)!;

    /// <summary>A partida só termina quando quem lidera morre e não há ninguém para assumir.</summary>
    public bool IsOver => !Founder.IsAlive && PendingSuccession is null;

    public bool IsNight => Time.Hour >= Rules.NightStartHour || Time.Hour < Rules.NightEndHour;

    public int StorageCapacity =>
        Rules.BaseStorage + _buildings.Where(b => b.IsComplete).Sum(b => Rules.Buildings[b.Kind].StorageBonus);

    public static Colony Start(GameRules rules, WorldMap map, Scenario scenario, int seed = 0, string? founderName = null, int? founderLook = null, Address founderAddress = Address.Masculine)
    {
        var colony = new Colony(
            rules, map, scenario.Id, scenario.Camp, new GameTime(scenario.StartHour * 60), seed)
        { _scenario = scenario };
        if (scenario.People.Count == 0)
        {
            throw new FormatException("O cenário precisa de ao menos uma pessoa.");
        }

        if (!Pathfinder.IsWalkable(map, scenario.Camp))
        {
            throw new FormatException("O acampamento precisa ficar em terra firme.");
        }

        foreach (var (resource, amount) in scenario.Stock)
        {
            colony._stock[resource] = amount;
        }

        foreach (var person in scenario.People)
        {
            var id = colony._people.Count + 1;
            colony._people.Add(new Person(id, id == 1 && founderName is not null ? founderName : person.Name, colony.Life.BirthDayFor(person.Age, 1), id == 1, scenario.Camp)
            {
                Aptitudes = person.Aptitudes,
                Habit = person.Gesture,
                IsWoman = id == 1 ? founderLook % 2 == 1 : person.IsWoman,
                Look = id == 1 ? founderLook : null,
                Address = id == 1 ? founderAddress : Address.Masculine,
            });
        }

        foreach (var node in SourcesOf(map, scenario))
        {
            if (!map.Contains(node.Position) || colony.NodeAt(node.Position) is not null)
            {
                throw new FormatException($"Fonte fora do mapa ou repetida em {node.Position}.");
            }

            colony.AddNode(node);
        }

        colony.BuildForests();
        colony.FillOldForest();
        colony.Write(ChronicleKind.Arrival, 0);
        colony._terms.Add(new LeadershipTerm(colony.Founder.Id, null, 1));
        colony.AddTools(scenario);
        colony.AddAnimals(scenario);
        if (scenario.FirstMission)
        {
            colony.BeginMission(scenario);
        }

        foreach (var need in Enum.GetValues<NeedKind>().Where(colony.IsNeedActive))
        {
            colony.Report(new GameEvent(EventKind.ChallengeStarted, colony.Time.TotalMinutes, Need: need));
        }

        return colony;
    }

    /// <summary>Todas as fontes de uma partida nova: as do cenário e as que o terreno define.</summary>
    private static IEnumerable<ScenarioNode> SourcesOf(WorldMap map, Scenario scenario) =>
        scenario.Nodes
            .Concat(map.Positions()
                .Where(p => map.GetTerrain(p) == TerrainType.Forest)
                .Select(p => new ScenarioNode(NodeKind.Tree, p)))
            .Concat(map.Positions()
                .Where(p => map.GetTerrain(p) == TerrainType.Rock && IsReachable(map, p))
                .Select(p => new ScenarioNode(NodeKind.Boulder, p)))
            .Concat(scenario.Arrival.IsWreck ? [new ScenarioNode(NodeKind.Wreck, scenario.Arrival.Mooring)] : []);

    private static bool IsReachable(WorldMap map, GridPosition cell) =>
        Pathfinder.IsWalkable(map, cell with { X = cell.X - 1 }) || Pathfinder.IsWalkable(map, cell with { X = cell.X + 1 })
        || Pathfinder.IsWalkable(map, cell with { Y = cell.Y - 1 }) || Pathfinder.IsWalkable(map, cell with { Y = cell.Y + 1 });

    private void AddNode(ScenarioNode node) => AddNode(new ResourceNode(
        _nodes.Select(n => n.Id).DefaultIfEmpty(0).Max() + 1, node.Kind, node.Position, Rules.Nodes[node.Kind].Capacity));

    private void AddNode(ResourceNode node)
    {
        _nodes.Add(node);
        _nodeByCell.TryAdd(node.Position, node);
    }

    private void AddTools(Scenario scenario)
    {
        foreach (var tool in scenario.Tools)
        {
            _tools.Add(new Tool(_nextToolId++, tool.Kind, tool.Uses));
        }
    }

    public ResourceNode? NodeAt(GridPosition position) => _nodeByCell.GetValueOrDefault(position);

    public Building? BuildingAt(GridPosition position) => _buildings.Find(b => DistanceTo(b, position) == 0);

    /// <summary>A barraca da pessoa, pronta ou em obra. Quem ainda não tem a sua mora na dos pais.</summary>
    public Building? TentOf(Person person) =>
        OwnTentOf(person) ?? (person.IsVisitor ? null : HomeWithOthers(person));

    /// <summary>Se a pessoa está dentro da barraca em que mora.</summary>
    public bool IsInTent(Person person) =>
        person is { IsAlive: true, StepTarget: null, Order: null or { Kind: OrderKind.Rest } }
        && TentOf(person) is { IsComplete: true } tent && tent.Position == person.Position;

    /// <summary>Onde o grupo guarda o que divide: o armazém central ou, antes dele, o acampamento.</summary>
    public GridPosition StoragePosition =>
        _buildings.Find(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true })?.Position ?? Camp;

    /// <summary>O armazém pronto mais perto; o estoque é um só, mas a entrega pode ser em qualquer um.</summary>
    private GridPosition StorageNear(GridPosition from) =>
        _buildings.Where(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true })
            .MinBy(b => b.Position.DistanceTo(from))?.Position ?? Camp;

    /// <summary>Quantas construções do tipo o grupo pode ter; o segundo armazém vem com o crescimento.</summary>
    public int LimitOf(BuildingKind kind) =>
        kind == BuildingKind.Storehouse ? 1 + (LivingCount / Rules.Settlement.PeoplePerStorehouse)
        : kind == BuildingKind.Torch ? Rules.Torches.Max
        : kind == BuildingKind.Field ? FieldsWanted : 1;

    public bool IsInfinite(ResourceNode node) => Rules.Nodes[node.Kind].Capacity == 0;

    public bool IsEmpty(ResourceNode node) => !IsInfinite(node) && node.Amount == 0;

    /// <summary>Se o desafio já começou. Cada um começa ao amanhecer do seu dia.</summary>
    public bool IsNeedActive(NeedKind need) =>
        Rules.Needs[need].StartDay == 1 || Time.TotalMinutes >= StartMinute(need);

    /// <summary>Se o jogador já foi avisado do desafio.</summary>
    public bool IsNeedKnown(NeedKind need) =>
        IsNeedActive(need) || Time.TotalMinutes >= NoticeMinute(need) || (need == NeedKind.Food && _headStart != HeadStart.None);

    public bool IsAvailable(BuildingKind kind) =>
        Mission != MissionStage.Landing
        && (Time.Day >= Rules.Buildings[kind].AvailableDay || (kind == BuildingKind.Tent && Mission == MissionStage.Camping) || (kind == BuildingKind.Storehouse && _headStart == HeadStart.Storehouse))
        && (SpeciesOf(kind) is null || IsLivestockKnown) && (kind != BuildingKind.Market || AreTradesKnown) && (kind != BuildingKind.Workshop || AreBusinessesKnown)
        && (kind != BuildingKind.Field || IsFieldKnown) && kind != BuildingKind.Bank;

    /// <summary>As tarefas aparecem junto com os desafios que elas ajudam a resolver.</summary>
    public bool IsAvailable(Assignment assignment) => Mission != MissionStage.Landing && assignment switch
    {
        Assignment.Food => IsNeedKnown(NeedKind.Food),
        Assignment.Wood when IsCraftingKnown => true,
        Assignment.Wood or Assignment.Build => Enum.GetValues<BuildingKind>().Any(IsAvailable),
        Assignment.Stone => IsCraftingKnown,
        Assignment.Hunt => IsHuntingKnown,
        Assignment.Fish => HasWorkbench || _tools.Exists(t => Rules.Tools[t.Kind].Node == NodeKind.FishSpot),
        Assignment.Tend => IsLivestockKnown,
        Assignment.Farm => IsFieldKnown,
        _ => true,
    };

    /// <summary>Problemas atuais, dos mais graves aos menos graves.</summary>
    public IReadOnlyList<Alert> GetAlerts()
    {
        var alerts = new List<Alert>();
        var living = _people.Where(p => p.IsAlive).ToList();
        foreach (var person in living)
        {
            foreach (var need in Enum.GetValues<NeedKind>().Where(n => person.GetNeed(n).Value == 0))
            {
                alerts.Add(new Alert(AlertKind.PersonInDanger, person.Id, need));
            }
        }

        foreach (var need in new[] { NeedKind.Water, NeedKind.Food }.Where(IsNeedActive))
        {
            var resource = ResourceFor(need);
            if (StillUnloading > 0)
            {
                // Os pertences do barco ainda estão nas mãos do grupo.
                continue;
            }

            if (_stock[resource] == 0)
            {
                alerts.Add(new Alert(AlertKind.OutOfStock, Need: need, Resource: resource));
            }
            else if (!IsSettlement && _stock[resource] * 2 < DailyConsumption(need) * living.Count)
            {
                alerts.Add(new Alert(AlertKind.LowStock, Need: need, Resource: resource, Amount: _stock[resource]));
            }
        }

        if (IsSettlement)
        {
            alerts.AddRange(ShortageWarnings());
            alerts.AddRange(MoodWarnings());
            alerts.AddRange(LivestockWarnings());
            alerts.AddRange(FieldWarnings());
            alerts.AddRange(UpkeepWarnings());
            alerts.AddRange(PromiseReminders());
        }

        alerts.AddRange(ForestWarnings());
        alerts.AddRange(living.Where(IsFarewell).Select(p => new Alert(AlertKind.PersonDying, p.Id, Amount: DaysLeftOf(p))));
        if (IsFamilyKnown && !IsRegency && Heir is null && StageOf(Founder) == LifeStage.Elder && living.Exists(p => CanNameHeir(p.Id) == CommandResult.Ok))
        {
            alerts.Add(new Alert(AlertKind.NoHeirNamed, Founder.Id));
        }

        if (IsLeaderHoarding)
        {
            alerts.Add(new Alert(AlertKind.LeaderHoards, Amount: LeaderSharePercent));
        }

        alerts.AddRange(ShoalWarnings());
        var missing = living.Count(p => TentOf(p) is not { IsComplete: true });
        if (IsNeedKnown(NeedKind.Shelter) && missing > 0)
        {
            alerts.Add(new Alert(AlertKind.NotEnoughShelter, Need: NeedKind.Shelter, Amount: missing));
        }

        foreach (var (resource, amount) in _stock.Where(s => s.Value >= StorageCapacity))
        {
            alerts.Add(new Alert(AlertKind.StorageFull, Resource: resource, Amount: amount));
        }

        foreach (var tool in _tools.Where(t => IsCraftingKnown && !Rules.Tools[t.Kind].IsClothing && IsWorn(t)))
        {
            if (_tools.Count(t => t.Kind == tool.Kind) == 1 && !_craftJobs.Exists(j => j.Kind == tool.Kind) && !_people.Exists(p => ToolBeingMendedBy(p) == tool))
            {
                alerts.Add(new Alert(AlertKind.ToolWorn, Tool: tool.Kind, Amount: tool.UsesLeft));
            }
        }

        if (Season == Season.Autumn)
        {
            alerts.AddRange(WinterPreparations());
        }

        foreach (var person in living.Where(p => Season == Season.Winter
            && p.GetNeed(NeedKind.Shelter).Value is > 0 and var warmth && warmth < Rules.Rain.WarmUpBelow))
        {
            alerts.Add(new Alert(AlertKind.PersonCold, person.Id));
        }

        if (AreWolvesKnown && !IsNight && _stock[ResourceKind.Wood] < FirewoodPerNight)
        {
            alerts.Add(new Alert(AlertKind.NotEnoughFirewood, Amount: FirewoodPerNight));
        }
        else if (!IsNight && HomesWithoutWoodTonight is > 0 and var dark)
        {
            alerts.Add(new Alert(AlertKind.NotEnoughHearthWood, Amount: dark, Target: WoodForTonight));
        }

        alerts.AddRange(ClothesWarnings());

        return [.. alerts.OrderBy(a => a.IsCritical ? 0 : 1)];
    }

    /// <summary>Anda na direção informada enquanto ela for mantida; (0, 0) para. Substitui a ordem atual.</summary>
    public void SteerFounder(int dx, int dy)
    {
        _heading = new GridPosition(Math.Sign(dx), Math.Sign(dy));
        if (_heading != default && Founder.IsAlive)
        {
            Founder.SetOrder(null);
            TakeOrders();
        }
    }

    public CommandResult MoveFounder(GridPosition cell) =>
        !IsRevealed(cell) && NearestReachable(cell) is var closest ? GiveFounderOrder(new Order(OrderKind.Move, closest), closest, p => p == closest)
            : !Pathfinder.IsWalkable(Map, cell) ? CommandResult.Unreachable
            : IsCircleAt(cell) ? SitWithFounder(cell)
            : GiveFounderOrder(new Order(OrderKind.Move, cell), cell, p => p == cell);

    public CommandResult GatherWithFounder(int nodeId)
    {
        if (_nodes.Find(n => n.Id == nodeId) is not { } node)
        {
            return CommandResult.InvalidTarget;
        }

        if (Mission == MissionStage.Landing)
        {
            return CommandResult.ChooseCampFirst;
        }

        if (!IsRevealed(node.Position))
        {
            return CommandResult.NotExplored;
        }

        if (Rules.Nodes[node.Kind].RequiresTool && !HasFreeTool(Founder, node.Kind))
        {
            return CommandResult.NeedsTool;
        }

        return IsEmpty(node) || !(node.Kind != NodeKind.Wreck || WreckRecord.IsBreaking) ? CommandResult.NothingToDo
            : GiveFounderOrder(
                new Order(OrderKind.Gather, TargetId: nodeId, Cutting: node.Kind == NodeKind.Tree ? CuttingStep.Asked : null), node.Position, p => p.DistanceTo(node.Position) <= 1);
    }

    public CommandResult DepositWithFounder()
    {
        if (Founder.Cargo is { Use: CargoUse.ForSite })
        {
            // O material volta para a pilha de onde saiu.
            HandBack(Founder);
            Founder.SetOrder(null);
            TakeOrders();
            return CommandResult.Ok;
        }

        if (Founder.Cargo is not { } cargo)
        {
            return CommandResult.NothingToDo;
        }

        if (Mission == MissionStage.Landing)
        {
            return CommandResult.ChooseCampFirst;
        }

        // Quem mudou de ideia no caminho da banca entrega ao grupo.
        Founder.Cargo = cargo with { Use = cargo.Use == CargoUse.Belongings ? cargo.Use : CargoUse.Group, BusinessId = null };
        return GiveFounderOrder(
            new Order(OrderKind.Deposit), StorageNear(Founder.Position), p => p.DistanceTo(StorageNear(Founder.Position)) <= 1);
    }

    /// <summary>Trabalha na obra ou, se for a barraca do fundador, entra nela.</summary>
    public CommandResult UseBuildingWithFounder(int buildingId)
    {
        if (_buildings.Find(b => b.Id == buildingId) is not { } building)
        {
            return CommandResult.InvalidTarget;
        }

        // À noite, a casa em obra ainda é onde ele dorme.
        if (building.IsUnderWork && !(IsNight && building.IsComplete && TentOf(Founder) == building))
        {
            return GiveFounderOrder(
                new Order(OrderKind.Build, TargetId: buildingId), WorkPlaceOf(building),
                p => p.DistanceTo(WorkPlaceOf(building)) <= 1);
        }

        if (NeedsRepair(building) && CanPayRepair(building))
        {
            return GiveFounderOrder(
                new Order(OrderKind.Repair, TargetId: buildingId), WorkPlaceOf(building),
                p => p.DistanceTo(WorkPlaceOf(building)) <= 1);
        }

        if (SpeciesOf(building.Kind) is not null)
        {
            return TendWithFounder(buildingId);
        }

        if (building.Kind == BuildingKind.Field)
        {
            return FarmWithFounder(buildingId);
        }

        if (building.Kind == BuildingKind.Market)
        {
            return UseMarketWithFounder(building);
        }

        if (building.Kind == BuildingKind.Workshop)
        {
            return UseWorkshopWithFounder(building);
        }

        if (building.Kind == BuildingKind.Benches)
        {
            return SitWithFounder(building.Position);
        }

        if (building.Kind == BuildingKind.Board)
        {
            return ReadWithFounder(building);
        }

        if (building.Kind != BuildingKind.Tent)
        {
            return MoveFounder(building.Position);
        }

        return TentOf(Founder) != building
            ? CommandResult.NotYours
            : GiveFounderOrder(
                new Order(OrderKind.Rest, TargetId: buildingId), building.Position, p => p == building.Position);
    }

    public CommandResult Assign(int personId, Assignment assignment)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (_people.Find(p => p.Id == personId) is not { IsAlive: true, IsFounder: false } person)
        {
            return CommandResult.InvalidTarget;
        }

        if (IsSettlement)
        {
            return CommandResult.ChoosesAlone;
        }

        if (!IsAvailable(assignment))
        {
            return CommandResult.NotAvailableYet;
        }

        // A ferramenta pode estar com outro morador: isso não significa que inexista no inventário compartilhado.
        // Só recusamos quando nenhuma arma do grupo serve a uma espécie da ilha e não há carcaça para aproveitar.
        if (assignment == Assignment.Hunt && _carcasses.Count == 0
            && !_animals.Any(animal => Rules.Animals[animal.Kind].CatchMinutes > 0
                && _tools.Any(tool => Rules.Tools[tool.Kind].Prey.Contains(animal.Kind))))
        {
            return CommandResult.NeedsWeapon;
        }

        if (person.Assignment != assignment)
        {
            person.Assignment = assignment;
            if (person.Order?.Kind != OrderKind.Rest)
            {
                person.SetOrder(null);
            }
        }

        return CommandResult.Ok;
    }

    /// <summary>Verifica se a construção pode ser colocada, sem alterar nada.</summary>
    public CommandResult CanPlace(BuildingKind kind, GridPosition cell)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (!IsAvailable(kind))
        {
            return CommandResult.NotAvailableYet;
        }

        if (HasReachedLimit(kind))
        {
            return CommandResult.AlreadyBuilt;
        }

        if (kind == BuildingKind.Workshop && PurseOf(Founder) < Rules.Businesses.OpenCoins)
        {
            return CommandResult.NotEnoughCoins;
        }

        return CheckGround(kind, cell) is not CommandResult.Ok and var problem
            ? problem : CheckMaterials(Rules.Buildings[kind].WoodCost, Rules.Buildings[kind].StoneCost, 0);
    }

    /// <summary>Se o terreno e o que está em volta deixam a construção ficar ali.</summary>
    private CommandResult CheckGround(BuildingKind kind, GridPosition cell)
    {
        var size = Rules.Buildings[kind].Size;
        var ground = Enumerable.Range(0, size * size).Select(i => new GridPosition(cell.X + (i % size), cell.Y + (i / size)));
        if (!ground.All(IsRevealed))
        {
            return CommandResult.NotExplored;
        }

        if (!ground.All(IsFree) || Pathfinder.Find(Map, Camp, p => p == cell) is null)
        {
            return CommandResult.InvalidPlace;
        }

        if ((kind == BuildingKind.Benches && (!Around(cell).All(IsFree) || _buildings.Exists(b => b.Kind == BuildingKind.Storehouse && IsCircleAgainstStorehouse(cell, b.Position))))
            || (kind == BuildingKind.Storehouse && _buildings.Exists(b => b.Kind == BuildingKind.Benches && IsCircleAgainstStorehouse(b.Position, cell))))
        {
            return CommandResult.NeedsRoom;
        }

        if (size > 1 && !IsFree(GateAt(cell, size)))
        {
            return CommandResult.NeedsGate;
        }

        if ((kind is BuildingKind.Market or BuildingKind.Bank && (!IsFree(CounterAt(cell)) || _buildings.Exists(b => b.Kind == BuildingKind.Storehouse && IsYardOf(b.Position, CounterAt(cell)))))
            || (kind == BuildingKind.Storehouse && _buildings.Exists(b => b.Kind is BuildingKind.Market or BuildingKind.Bank && IsYardOf(cell, CounterAt(b.Position)))))
        {
            return CommandResult.NeedsCounter;
        }

        if (kind == BuildingKind.Board && !FrontOf(cell).All(IsFree))
        {
            return CommandResult.NeedsFront;
        }

        return kind == BuildingKind.Workshop && !YardOf(cell).All(IsFree) ? CommandResult.NeedsYard : CommandResult.Ok;
    }

    /// <summary>Se já existe tudo o que dá para ter desta construção; a barraca é a de quem lidera.</summary>
    public bool HasReachedLimit(BuildingKind kind) =>
        kind == BuildingKind.Tent ? TentOf(Founder) is not null
        : kind == BuildingKind.Workshop ? FounderBusiness is not null : _buildings.Count(b => b.Kind == kind) >= LimitOf(kind);

    /// <summary>Paga o custo e abre a obra. Barracas marcadas pelo jogador são do fundador.</summary>
    public CommandResult Place(BuildingKind kind, GridPosition cell)
    {
        var result = CanPlace(kind, cell);
        if (result == CommandResult.Ok)
        {
            TakeFromStock(ResourceKind.Wood, Rules.Buildings[kind].WoodCost, StockFlow.Construction);
            TakeFromStock(ResourceKind.Stone, Rules.Buildings[kind].StoneCost, StockFlow.Construction);
            _buildings.Add(new Building(
                _nextBuildingId++, kind, cell, kind == BuildingKind.Tent ? Founder.Id : null)
            {
                WoodToCarry = Rules.Buildings[kind].WoodCost,
                StoneToCarry = Rules.Buildings[kind].StoneCost,
                ProposedBy = Proposal is { } proposal && proposal.Building == kind ? proposal.PersonId : null,
            });
            ClearTheWay();
            Proposal = Proposal?.Building == kind ? null : Proposal;
            SavingFor = SavingFor == kind ? null : SavingFor;
            if (kind == BuildingKind.Workshop)
            {
                StartBusiness(Founder, GoodMostWanted(), _buildings[^1]);
            }
        }

        return result;
    }

    /// <summary>Remove a construção. Obras devolvem o custo inteiro; prontas, só uma parte.</summary>
    public CommandResult Demolish(int buildingId)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (_buildings.Find(b => b.Id == buildingId) is not { } building)
        {
            return CommandResult.InvalidTarget;
        }

        if (BusinessIn(building) is { } business)
        {
            if (!IsFoundersOwn(business))
            {
                return CommandResult.NotYours;
            }

            Close(business, BusinessEnd.Dismantled);
        }

        if (Bank?.BuildingId == buildingId)
        {
            return CommandResult.NotYours;
        }

        TakeDown(building);
        return CommandResult.Ok;
    }

    /// <summary>Tira a construção do lugar, devolve o material que se salva e solta quem trabalhava nela.</summary>
    private void TakeDown(Building building)
    {
        var rule = Rules.Buildings[building.Kind];
        var refund = building.IsComplete ? Rules.DemolitionRefundPercent : 100;
        foreach (var animal in AnimalsIn(building).ToList())
        {
            (animal.PenId, animal.Home) = (null, animal.Position);
        }

        foreach (var person in _people.Where(p => p.Cargo is { Use: CargoUse.ForSite } cargo && cargo.SiteId == building.Id))
        {
            person.Cargo = null;
        }

        _buildings.Remove(building);
        RecordGone(building);
        AddToStock(ResourceKind.Wood, building.Wood, StockFlow.Salvaged);
        ClearMarket(building);
        AddToStock(ResourceKind.Wood, rule.WoodCost * refund / 100, StockFlow.Salvaged);
        AddToStock(ResourceKind.Stone, rule.StoneCost * refund / 100, StockFlow.Salvaged);
        if (building.Stage != HomeStage.Tent)
        {
            var raised = Rules.Homes.RuleFor(building.Stage, HomeStage.Tent);
            AddToStock(ResourceKind.Wood, raised.WoodCost * refund / 100, StockFlow.Salvaged);
            AddToStock(ResourceKind.Stone, raised.StoneCost * refund / 100, StockFlow.Salvaged);
        }

        if (building.Rebuild is not null)
        {
            var begun = WorkRuleOf(building);
            AddToStock(ResourceKind.Wood, begun.WoodCost, StockFlow.Salvaged);
            AddToStock(ResourceKind.Stone, begun.StoneCost, StockFlow.Salvaged);
        }

        foreach (var person in _people.Where(
            p => p.Order is { Pastime: PastimeKind.Home } care && care.TargetId == building.Id))
        {
            person.SetOrder(null);
        }

        foreach (var person in _people.Where(
            p => p.Order is { Kind: OrderKind.Build or OrderKind.Rest or OrderKind.Repair or OrderKind.Tend or OrderKind.Slaughter or OrderKind.Shop or OrderKind.Write or OrderKind.Bank or OrderKind.Farm } order && order.TargetId == building.Id))
        {
            person.SetOrder(null);
        }
    }

    private bool IsFree(GridPosition cell) =>
        Map.Contains(cell) && IsRevealed(cell)
        && Map.GetTerrain(cell) is TerrainType.Grass or TerrainType.Sand
        && cell != Camp && cell != Vow?.Place && !IsBoardAt(cell) && NodeAt(cell) is null && BuildingAt(cell) is null
        && !_buildings.Exists(b => (Rules.Buildings[b.Kind].Size > 1 && GateOf(b) == cell)
            || (b.Kind is BuildingKind.Market or BuildingKind.Bank && CounterAt(b.Position) == cell)
            || (b.Kind == BuildingKind.Board && FrontOf(b.Position).Contains(cell))
            || (b.Kind == BuildingKind.Workshop && IsYardOf(b.Position, cell))
            || (b.Kind == BuildingKind.Benches && b.Position.DistanceTo(cell) <= 1));

    private static ResourceKind ResourceFor(NeedKind need) => need switch
    {
        NeedKind.Water => ResourceKind.Water,
        NeedKind.Food => ResourceKind.Food,
        _ => throw new ArgumentOutOfRangeException(nameof(need), need, "Necessidade sem recurso."),
    };

    private long StartMinute(NeedKind need) =>
        ((Rules.Needs[need].StartDay - 1L) * GameTime.MinutesPerDay) + (Rules.NightEndHour * 60);

    /// <summary>O aviso chega ao meio-dia da véspera; na primeira missão, o da comida espera o acampamento de pé.</summary>
    private long NoticeMinute(NeedKind need) =>
        need == NeedKind.Food && Mission != MissionStage.None ? Rules.FirstMission.FoodNoticeHour * 60L :
        ((Rules.Needs[need].StartDay - 2L) * GameTime.MinutesPerDay) + (GameTime.MinutesPerDay / 2);

    /// <summary>Unidades que uma pessoa consome por dia.</summary>
    private double DailyConsumption(NeedKind need) =>
        (double)Rules.Needs[need].LossPerMinute * GameTime.MinutesPerDay / Rules.Needs[need].RestoredPerUnit;

    private CommandResult GiveFounderOrder(Order order, GridPosition target, Func<GridPosition, bool> isGoal)
    {
        if (!Founder.IsAlive)
        {
            return CommandResult.GameOver;
        }

        if (Founder.Order is { } current && IsSameOrder(current, order))
        {
            // Insistir no mesmo alvo não desfaz o que ele já fez ali, nem encurta o descanso.
            Founder.Order = order;
            TakeOrders();
            Founder.Refreshing = null;
            return CommandResult.Ok;
        }

        var start = Founder.StepTarget ?? Founder.Position;
        if (PathTo(start, target, isGoal, IsAvoided) is not { } path)
        {
            return CommandResult.Unreachable;
        }

        // Uma ordem nova é atendida na hora: quem estava parado por cansaço vai até lá e, se o fôlego não der, descansa lá.
        Founder.SetOrder(order);
        TakeOrders();
        Founder.Refreshing = null;
        Founder.Gesture = null;
        Founder.IsTakingBreak = false;
        if (order.Kind is not (OrderKind.Gather or OrderKind.Hunt or OrderKind.Capture))
        {
            Founder.Path = path;
            Founder.PathTarget = target;
        }

        return CommandResult.Ok;
    }

    /// <summary>Se as duas pedem a mesma coisa no mesmo lugar, seja de quem for a ideia.</summary>
    private static bool IsSameOrder(Order current, Order other) =>
        current with { Cutting = null, IsOwnIdea = false, IsSure = false } == other with { Cutting = null, IsOwnIdea = false, IsSure = false };

    private void Report(GameEvent gameEvent)
    {
        _events.Add(gameEvent);
        if (_events.Count > MaxEvents)
        {
            _events.RemoveAt(0);
        }

        Remember(gameEvent);
    }
}
