using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Os primeiros negócios. Quem já vive bem de um ofício junta moedas, paga ao grupo o material de uma oficina e
/// contrata. Uma carga preparada na oficina rende mais, e é essa sobra que paga o salário. Tudo sai de moedas que já
/// existiam: se a venda não paga, o emprego acaba e o negócio fecha.
/// </summary>
public sealed partial class Colony
{
    private readonly List<Business> _businesses = [];
    private int _lastBusinessDay;
    private bool _areBusinessesAnnounced;

    /// <summary>Se já se pode abrir um negócio: é preciso ter onde vender.</summary>
    public bool AreBusinessesKnown => AreCoinsKnown && Market is not null && Time.Day >= Rules.Businesses.StartDay;

    /// <summary>Todos os negócios, na ordem em que foram abertos, inclusive os que fecharam.</summary>
    public IReadOnlyList<Business> Businesses => _businesses;

    /// <summary>O negócio da casa de quem lidera, se houver.</summary>
    public Business? FounderBusiness => _businesses.Find(IsFoundersOwn);

    public Business? FindBusiness(int id) => _businesses.Find(b => b.Id == id);

    /// <summary>O negócio que ocupa a oficina; nulo se ela está vazia.</summary>
    public Business? BusinessIn(Building workshop) => _businesses.Find(b => !b.IsClosed && b.WorkshopId == workshop.Id);

    /// <summary>Se a oficina ficou pronta e o negócio já funciona.</summary>
    public bool IsRunning(Business business) =>
        !business.IsClosed && _buildings.Exists(b => b.Id == business.WorkshopId && b.IsComplete);

    /// <summary>O negócio em que a pessoa trabalha, como dona, da casa de quem é dono ou por salário.</summary>
    public Business? JobOf(Person person) =>
        !person.IsAlive || person.IsVisitor || _businesses.Count == 0 ? null
        : _businesses.Find(b => !b.IsClosed && (b.OwnerId == person.Id || b.Employees.Any(e => e.PersonId == person.Id)))
            ?? (PartnerOf(person) is { } partner ? _businesses.Find(b => !b.IsClosed && b.OwnerId == partner.Id) : null);

    /// <summary>Quem trabalha no negócio: donos primeiro, depois quem foi contratado há mais tempo.</summary>
    public IReadOnlyList<Person> WorkersOf(Business business) =>
        [.. _people.Where(p => JobOf(p)?.Id == business.Id)
            .OrderBy(p => p.Id == business.OwnerId ? 0 : business.Employees.All(e => e.PersonId != p.Id) ? 1 : 2)
            .ThenBy(p => business.Employees.FirstOrDefault(e => e.PersonId == p.Id)?.SinceDay).ThenBy(p => p.Id)];

    /// <summary>Unidades que uma carga inteira rende depois de passar pela oficina.</summary>
    public int BusinessLoad => Rules.CarryCapacity + Rules.Businesses.ExtraPerLoad;

    /// <summary>Se vender uma carga, no preço de hoje, paga o salário de quem a fez.</summary>
    public bool IsWorthHiring(Business business) => PriceOf(business.Good) * BusinessLoad >= business.Wage;

    /// <summary>O que o negócio pode fazer agora, para a tela explicar por que ele está parado.</summary>
    public BusinessState StateOf(Business business) =>
        !IsRunning(business) ? BusinessState.UnderConstruction
        : Enum.GetValues<Goal>().Any(IsShort) ? BusinessState.GroupComesFirst
        : RoomFor(business.Good) < BusinessLoad ? BusinessState.StallFull
        : business.Employees.Count > 0 && !IsWorthHiring(business) ? BusinessState.PayTooHigh
        : BusinessState.Working;

    /// <summary>Chão da frente da oficina, onde o serviço é feito.</summary>
    public static IReadOnlyList<GridPosition> YardOf(GridPosition workshop) =>
        [new(workshop.X + 1, workshop.Y), new(workshop.X, workshop.Y + 1), new(workshop.X + 1, workshop.Y + 1)];

    /// <summary>Se a pessoa está na oficina preparando uma carga.</summary>
    public bool IsPreparing(Person person) =>
        person is { IsAlive: true, StepTarget: null, IsTakingBreak: false, Refreshing: null, StoringMinutes: > 0, Cargo: { BusinessId: { } id, IsPrepared: false } }
        && OpenBusiness(id) is { } business && person.Position == WorkSpotOf(person, business);

    /// <summary>De 0 a 100, a parte das moedas das casas que está na de quem lidera, com o caixa do negócio dela.</summary>
    public int LeaderSharePercent
    {
        get
        {
            var own = PurseOf(Founder) + SavingsOf(Founder) + (FounderBusiness?.Coins ?? 0);
            var all = _people.Where(p => p.IsAlive).Sum(p => p.Coins) + _businesses.Sum(b => b.Coins)
                + (Bank is { } bank ? bank.Saved - ChestSavings + Math.Max(0, bank.Own) : 0);
            return all == 0 ? 0 : 100 * own / all;
        }
    }

    /// <summary>Antes dos negócios, e em um grupo de quase ninguém, a conta não diz nada.</summary>
    public bool IsLeaderHoarding => AreBusinessesKnown && LivingCount > 3 && LeaderSharePercent > Rules.Businesses.HoardPercent;

    /// <summary>Quanto custa dividir moedas com os adultos das outras casas.</summary>
    public int CostToShare => NeighborsOfLeader().Count * Rules.Businesses.SharePerAdult;

    /// <summary>Divide moedas da casa de quem lidera, ou da caixa comum, com os adultos das outras casas.</summary>
    public CommandResult ShareWithAll(bool fromChest)
    {
        var (people, cost) = (NeighborsOfLeader(), CostToShare);
        if (!AreCoinsKnown || people.Count == 0)
        {
            return CommandResult.InvalidTarget;
        }

        if ((fromChest ? Chest : PurseOf(Founder)) < cost)
        {
            return CommandResult.NotEnoughCoins;
        }

        if (fromChest)
        {
            Chest -= cost;
        }
        else
        {
            TakeCoins(Founder, cost);
        }

        foreach (var person in people)
        {
            person.Coins += Rules.Businesses.SharePerAdult;
        }

        Report(new GameEvent(EventKind.CoinsShared, Time.TotalMinutes, fromChest ? null : Founder.Id, Amount: Rules.Businesses.SharePerAdult));
        return CommandResult.Ok;
    }

    private List<Person> NeighborsOfLeader()
    {
        var home = HouseOf(Founder).Members;
        return [.. _people.Where(p => p.IsAlive && IsAdult(p) && !home.Contains(p))];
    }

    /// <summary>Muda o que o negócio de quem lidera vende. O que já está pronto continua como está.</summary>
    public CommandResult SetGood(ResourceKind good)
    {
        if (FounderBusiness is not { } business || !Rules.Market.Prices.ContainsKey(good))
        {
            return CommandResult.InvalidTarget;
        }

        Update(business with { Good = good });
        return CommandResult.Ok;
    }

    /// <summary>Muda o salário no negócio de quem lidera. Nos outros, quem é dono decide.</summary>
    public CommandResult SetWage(int wage)
    {
        if (FounderBusiness is not { } business || wage < Rules.Businesses.MinWage || wage > Rules.Businesses.MaxWage)
        {
            return CommandResult.InvalidTarget;
        }

        Update(business with { Wage = wage });
        return CommandResult.Ok;
    }

    private bool IsFoundersOwn(Business business) =>
        !business.IsClosed && (business.OwnerId == Founder.Id || PartnerOf(Founder)?.Id == business.OwnerId);

    private Business? OpenBusiness(int? id) => _businesses.Find(b => b.Id == id && !b.IsClosed);

    private Employee? EmployeeRecordOf(Person person) =>
        _businesses.Where(b => !b.IsClosed).SelectMany(b => b.Employees).FirstOrDefault(e => e.PersonId == person.Id);

    private void Update(Business business) => _businesses[_businesses.FindIndex(b => b.Id == business.Id)] = business;

    private static BusinessDay DayOf(Business business, int day) => business.Days.FirstOrDefault(d => d.Day == day) ?? new BusinessDay(day);

    private Business NoteToday(Business business, Func<BusinessDay, BusinessDay> change) => business with
    {
        Days = [.. business.Days.Where(d => d.Day != Time.Day && d.Day > Time.Day - Rules.Businesses.KeepDays), change(DayOf(business, Time.Day))],
    };

    private void Earn(Business business, int amount) =>
        Update(NoteToday(business with { Coins = business.Coins + amount }, d => d with { Income = d.Income + amount }));

    private void CountLoad(Business business, Person person)
    {
        person.LoadsToday++;
        Update(NoteToday(business, d => d with { Loads = d.Loads + 1 }));
    }

    private void UpdateBusinesses()
    {
        if (!AreCoinsKnown || Time.Minute != 0)
        {
            return;
        }

        if (Time.Hour == Rules.Businesses.Hour)
        {
            if (AreBusinessesKnown && !_areBusinessesAnnounced)
            {
                _areBusinessesAnnounced = true;
                Report(new GameEvent(EventKind.BusinessesLearned, Time.TotalMinutes));
            }

            foreach (var business in _businesses.Where(IsRunning).ToList())
            {
                Hire(business);
            }

            if (AreBusinessesKnown && Time.Day - _lastBusinessDay >= Rules.Businesses.DaysBetween)
            {
                OpenByInitiative();
            }
        }
        else if (Time.Hour == Rules.Market.ClosesHour)
        {
            foreach (var business in _businesses.Where(IsRunning).ToList())
            {
                SettleDay(business);
            }

            foreach (var person in _people)
            {
                person.LoadsToday = 0;
            }
        }
    }

    /// <summary>Um morador experiente no ofício, com moedas e de bem com a vida, abre o seu. Um negócio por casa.</summary>
    private void OpenByInitiative()
    {
        var rule = Rules.Businesses;
        if (!HasRoomForBusiness)
        {
            return;
        }

        var owner = _people
            .Where(p => IsReadyToOpen(p) && PurseOf(p) >= rule.OpenCoins)
            .MaxBy(p => (MinutesOn(p, p.Trade!.Goal), -p.Id));
        if (owner is null)
        {
            return;
        }

        var workshop = _buildings.Find(b => b is { Kind: BuildingKind.Workshop, IsComplete: true } && BusinessIn(b) is null);
        if (workshop is null)
        {
            // O material do grupo só é vendido quando sobra.
            var cost = Rules.Buildings[BuildingKind.Workshop];
            if (!IsMet(Goal.Wood) || _stock[ResourceKind.Wood] - ReservedOf(ResourceKind.Wood) < cost.WoodCost + WoodPerNight
                || _stock[ResourceKind.Stone] - ReservedOf(ResourceKind.Stone) < cost.StoneCost || ChooseWorkshopCell() is not { } cell)
            {
                return;
            }

            TakeFromStock(ResourceKind.Wood, cost.WoodCost, StockFlow.Construction);
            TakeFromStock(ResourceKind.Stone, cost.StoneCost, StockFlow.Construction);
            workshop = new Building(_nextBuildingId++, BuildingKind.Workshop, cell, null);
            _buildings.Add(workshop);
        }

        _lastBusinessDay = Time.Day;
        StartBusiness(owner, ResourceOf(owner.Trade!.Goal), workshop);
    }

    private bool HasRoomForBusiness =>
        (_businesses.Count(b => !b.IsClosed && !IsFoundersOwn(b)) + 1) * Rules.Businesses.PeoplePerBusiness <= LivingCount;

    /// <summary>Quem já sabe o ofício e está de bem com a vida, em uma casa sem negócio nem emprego. Faltam só as moedas.</summary>
    private bool IsReadyToOpen(Person person) =>
        person is { IsAlive: true, IsFounder: false, WantsToLeave: false, Trade.Goal: Goal.Food or Goal.Wood }
        && TradeLevelOf(person) != TradeLevel.Beginner && StageOf(person) == LifeStage.Adult && MoodOf(person) != MoodLevel.Stressed
        && HouseOf(person).Members.All(m => JobOf(m) is null && !m.IsFounder && Bank?.OwnerId != m.Id);

    /// <summary>Lugar mais perto da banca com o chão da frente livre, de preferência sem parede nem copa encostada.</summary>
    private GridPosition? ChooseWorkshopCell() => Map.Positions()
        .Where(c => c.DistanceTo(Camp) > 2 && IsFree(c) && YardOf(c).All(IsFree))
        .OrderBy(c => IsTrail(c) || YardOf(c).Any(IsTrail) ? 2 : _buildings.TrueForAll(b => DistanceTo(b, c) >= 2) ? 0 : 1)
        .ThenBy(c => _nodes.Exists(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(c) <= 1))
        .ThenBy(c => c.DistanceTo(Market!.Position))
        .ThenBy(c => c.DistanceTo(Camp))
        .Cast<GridPosition?>()
        .FirstOrDefault(c => CheckGround(BuildingKind.Workshop, c!.Value) == CommandResult.Ok);

    /// <summary>O que mais faltou na banca nos últimos dias; no empate, o que vale mais.</summary>
    private ResourceKind GoodMostWanted() =>
        Goods.MaxBy(g => (_marketDays.Where(d => d.Good == g).Sum(d => d.Missed), PriceOf(g), -(int)g));

    /// <summary>Tira da casa as moedas da abertura: uma parte paga o material ao grupo, se a oficina é nova, e o resto é o caixa.</summary>
    private void StartBusiness(Person owner, ResourceKind good, Building workshop)
    {
        var rule = Rules.Businesses;
        TakeCoins(owner, rule.OpenCoins);
        var material = workshop.IsComplete ? 0 : rule.MaterialCoins;
        Chest += material;
        workshop.OwnerId = owner.Id;
        var business = new Business(
            _businesses.Count + 1, owner.Id, owner.Id, good, workshop.Id, Time.Day, rule.OpenCoins - material, rule.StartWage);
        _businesses.Add(business);
        LeaveJobs(owner);
        Report(new GameEvent(
            workshop.IsComplete ? EventKind.BusinessOpened : EventKind.BusinessPlanned, Time.TotalMinutes, owner.Id, Good: good, BusinessId: business.Id));
    }

    private void OpenWorkshop(Building site)
    {
        if (BusinessIn(site) is { } business)
        {
            Report(new GameEvent(EventKind.BusinessOpened, Time.TotalMinutes, business.OwnerId, Good: business.Good, BusinessId: business.Id));
        }
    }

    /// <summary>Gasta primeiro as moedas da própria pessoa e depois as do resto da casa. Devolve quanto conseguiu.</summary>
    private int TakeCoins(Person person, int amount)
    {
        var due = amount;
        foreach (var member in HouseOf(person).Members.OrderBy(m => m == person ? 0 : 1))
        {
            var part = Math.Min(due, member.Coins);
            (member.Coins, due) = (member.Coins - part, due - part);
        }

        return amount - due;
    }

    /// <summary>
    /// Contrata uma pessoa por dia, quando o preço paga o salário e a banca tem vendido bem. Aceita quem precisa do dinheiro,
    /// quem gosta de quem é dono ou quem já vive do mesmo ofício; ninguém trabalha para um rival.
    /// </summary>
    private void Hire(Business business)
    {
        if (WorkersOf(business).Count >= Rules.Businesses.MaxWorkers || !IsWorthHiring(business)
            || business.Coins < business.Wage * (business.Employees.Count + 1) || !IsSellingWell(business.Good)
            || FindPerson(business.OwnerId) is not { } owner)
        {
            return;
        }

        var goal = GoalOf(business.Good);
        var worker = _people
            .Where(p => HasMood(p) && !p.WantsToLeave && JobOf(p) is null && (p.Trade is null || p.Trade.Goal == goal)
                && BondBetween(p, owner)?.Kind != BondKind.Rivals && !HouseOf(owner).Members.Contains(p)
                && (p.Trade is not null || BondBetween(p, owner)?.Kind == BondKind.Friends || NeedsMoney(p, business.Wage)))
            .OrderBy(p => HouseOf(p).Coins)
            .ThenByDescending(p => SkillPercent(p, SkillFor(goal))).ThenBy(p => p.Id)
            .FirstOrDefault();
        if (worker is null)
        {
            return;
        }

        Update(business with { Employees = [.. business.Employees, new Employee(worker.Id, Time.Day)] });
        Report(new GameEvent(
            EventKind.WorkerHired, Time.TotalMinutes, worker.Id, OtherId: owner.Id, Amount: business.Wage, Good: business.Good, BusinessId: business.Id));
    }

    /// <summary>Se ontem a banca vendeu ao menos o que rende uma carga, ou faltou para alguém.</summary>
    public bool IsSellingWell(ResourceKind good) =>
        _marketDays.Exists(d => d.Good == good && d.Day == Time.Day - 1 && (d.Sold >= BusinessLoad || d.Missed > 0));

    /// <summary>Um salário melhor atrai também quem já tem algumas moedas guardadas.</summary>
    private bool NeedsMoney(Person person, int wage)
    {
        var house = HouseOf(person);
        return house.Coins * Rules.Businesses.StartWage < Rules.Market.ComfortableCoins * house.Members.Count(IsAdult) * wage;
    }

    /// <summary>Quem é dono e já tem o bastante deixa o serviço para quem contratou.</summary>
    public bool LivesOffBusiness(Person person) =>
        HouseOf(person) is var house && house.Coins >= Rules.Market.ComfortableCoins * house.Members.Count(IsAdult);

    private static Goal GoalOf(ResourceKind good) => good == ResourceKind.Food ? Goal.Food : Goal.Wood;

    /// <summary>
    /// A parte do dia que é do emprego: algumas cargas, só enquanto nada falta ao grupo. Quem é contratado para quando
    /// a venda não paga o salário.
    /// </summary>
    private Order? PlanJob(Person person)
    {
        if (_businesses.Count == 0 || person.IsFounder || person.Cargo is not null || person.IsTakingTimeOff || !IsMarketOpen || !CanWork(person)
            || (Time.TotalMinutes + (person.Id * 7)) % IdleDecisionMinutes != 0
            || JobOf(person) is not { } business || AvoidsDanger(person, GoalOf(business.Good)) || !IsRunning(business) || person.LoadsToday >= Rules.Businesses.LoadsPerDay
            || RoomFor(business.Good) < BusinessLoad || Enum.GetValues<Goal>().Any(IsShort)
            || (business.Employees.Any(e => e.PersonId == person.Id) ? !IsWorthHiring(business) : LivesOffBusiness(person)))
        {
            return null;
        }

        return SourceToSell(person, business.Good) is { } node
            ? new Order(OrderKind.Gather, TargetId: node.Id, ForSale: true, Good: business.Good, BusinessId: business.Id) : null;
    }

    /// <summary>Na oficina, a carga é limpa, cortada e separada, e rende mais.</summary>
    private Travel Prepare(Person person, Cargo cargo)
    {
        if (OpenBusiness(cargo.BusinessId) is not { } business || !IsRunning(business))
        {
            person.Cargo = cargo with { BusinessId = null };
            return Travel.OnTheWay;
        }

        var travel = TravelTo(person, WorkSpotOf(person, business), 0);
        if (travel != Travel.Arrived)
        {
            if (travel == Travel.Blocked)
            {
                person.Cargo = cargo with { BusinessId = null };
            }

            return Travel.OnTheWay;
        }

        if (!TryWork(person, Rules.Businesses.PrepareEffort))
        {
            return Travel.OnTheWay;
        }

        if (++person.StoringMinutes >= Rules.Businesses.PrepareMinutes)
        {
            person.StoringMinutes = 0;
            person.Cargo = cargo with
            {
                Amount = cargo.Amount + (cargo.Amount * Rules.Businesses.ExtraPerLoad / Rules.CarryCapacity),
                IsPrepared = true,
            };
        }

        return Travel.OnTheWay;
    }

    /// <summary>Cada um tem o seu canto na frente da oficina.</summary>
    private GridPosition WorkSpotOf(Person person, Business business)
    {
        var yard = YardOf(_buildings.Find(b => b.Id == business.WorkshopId)!.Position);
        var turn = WorkersOf(business).TakeWhile(p => p != person).Count();
        return yard[turn % yard.Count];
    }

    /// <summary>
    /// Fim do dia: paga quem trabalhou, com o caixa e, se faltar, com o bolso de quem é dono; revê o salário; guarda o
    /// lucro e conta os dias parados.
    /// </summary>
    private void SettleDay(Business business)
    {
        var rule = Rules.Businesses;
        var owner = FindPerson(business.OwnerId)!;
        var (coins, wages) = (business.Coins, 0);
        var employees = new List<Employee>();
        var left = new List<(Employee Employee, JobEnd Reason)>();
        foreach (var record in business.Employees)
        {
            var worker = FindPerson(record.PersonId)!;
            var due = worker.LoadsToday * business.Wage;
            var fromCash = Math.Min(due, coins);
            var paid = fromCash + TakeCoins(owner, due - fromCash);
            coins -= fromCash;
            worker.Coins += paid;
            wages += paid;
            var next = record with
            {
                UnpaidDays = paid < due ? record.UnpaidDays + 1 : due > 0 ? 0 : record.UnpaidDays,
                IdleDays = worker.LoadsToday > 0 ? 0 : record.IdleDays + 1,
            };
            if (next.UnpaidDays > record.UnpaidDays)
            {
                Resent(owner, new Grievance(GrievanceKind.Unpaid, Time.TotalMinutes, owner.Id), p => p == worker);
            }

            if (next.UnpaidDays >= rule.UnpaidDays)
            {
                left.Add((next, JobEnd.Unpaid));
            }
            else if (BondBetween(worker, owner)?.Kind == BondKind.Rivals)
            {
                left.Add((next, JobEnd.Rivalry));
            }
            else if (next.IdleDays >= rule.IdleDays)
            {
                left.Add((next, JobEnd.NoWork));
            }
            else
            {
                employees.Add(next);
            }
        }

        business = NoteToday(business with { Employees = employees, Coins = coins }, d => d with { Wages = wages });
        var today = DayOf(business, Time.Day);
        business = business with { IdleDays = today is { Income: 0, Loads: 0 } ? business.IdleDays + 1 : 0 };
        if (!IsFoundersOwn(business))
        {
            business = ReviewWage(business, owner);
        }

        // Fica no caixa o que paga os próximos dias e o que se deve ao banco; o resto é o ganho da casa.
        var kept = rule.KeepCoins + (2 * business.Wage * business.Employees.Count) + (LoanOf(owner)?.Left ?? 0);
        if (business.Coins > kept)
        {
            owner.Coins += business.Coins - kept;
            business = business with { Coins = kept };
        }

        Update(business);
        foreach (var (record, reason) in left)
        {
            Report(new GameEvent(
                EventKind.WorkerLeft, Time.TotalMinutes, record.PersonId, OtherId: owner.Id, Amount: (int)reason, Good: business.Good, BusinessId: business.Id));
        }

        if (business.IdleDays >= rule.CloseDays)
        {
            Close(business, BusinessEnd.NoWork);
        }
    }

    /// <summary>
    /// O pagamento acompanha, uma moeda por vez, o preço do que se vende. Quem já tem a casa abastecida deixa todo o
    /// ganho da carga com quem a fez: sem isso, as moedas acabariam em uma casa só, e ninguém mais compraria.
    /// </summary>
    private Business ReviewWage(Business business, Person owner)
    {
        var rule = Rules.Businesses;
        if ((Time.Day - business.OpenedDay) % rule.WageDays != 0)
        {
            return business;
        }

        var fair = Math.Clamp(PriceOf(business.Good) * BusinessLoad * (LivesOffBusiness(owner) ? 100 : rule.WagePercent) / 100, rule.MinWage, rule.MaxWage);
        return business with { Wage = business.Wage + Math.Sign(fair - business.Wage) };
    }

    /// <summary>O caixa volta para a casa de quem é dono, e a oficina fica vazia, à espera de outro.</summary>
    private void Close(Business business, BusinessEnd reason, Person? receiver = null)
    {
        receiver ??= FindPerson(business.OwnerId) is { IsAlive: true } owner ? owner : null;
        if (receiver is null)
        {
            Chest += business.Coins;
        }
        else
        {
            receiver.Coins += business.Coins;
        }

        for (var i = 0; i < _forSale.Count; i++)
        {
            _forSale[i] = _forSale[i].BusinessId == business.Id ? _forSale[i] with { BusinessId = null } : _forSale[i];
        }

        if (_buildings.Find(b => b.Id == business.WorkshopId) is { } workshop)
        {
            workshop.OwnerId = null;
        }

        Update(business with { Coins = 0, Employees = [], ClosedDay = Time.Day, End = reason });
        Report(new GameEvent(
            EventKind.BusinessClosed, Time.TotalMinutes, business.OwnerId, Amount: (int)reason, Good: business.Good, BusinessId: business.Id));
    }

    /// <summary>
    /// Quando alguém morre ou vai embora: deixa o emprego, e o que era seu passa ao par ou ao filho adulto mais velho.
    /// Sem ninguém para assumir, o negócio fecha.
    /// </summary>
    private void PassOnBusiness(Person person, bool isDeath)
    {
        LeaveJobs(person);
        foreach (var business in _businesses.Where(b => !b.IsClosed && b.OwnerId == person.Id).ToList())
        {
            var family = HeirsOf(person);
            if (family.Find(p => IsAdult(p) || p.IsFounder) is not { } heir)
            {
                Close(business, isDeath ? BusinessEnd.NoHeir : BusinessEnd.OwnerLeft, isDeath ? family.FirstOrDefault() : person);
                continue;
            }

            LeaveJobs(heir);
            Update(FindBusiness(business.Id)! with { OwnerId = heir.Id, IdleDays = 0 });
            GiveLots(person, heir.Id);
            if (_buildings.Find(b => b.Id == business.WorkshopId) is { } workshop)
            {
                workshop.OwnerId = heir.Id;
            }

            Report(new GameEvent(
                EventKind.BusinessInherited, Time.TotalMinutes, heir.Id, OtherId: person.Id, Good: business.Good, BusinessId: business.Id));
        }
    }

    /// <summary>O par e os filhos que ficam, do mais velho ao mais novo.</summary>
    private List<Person> HeirsOf(Person person) =>
    [
        .. new[] { PartnerOf(person) }.Concat(ChildrenOf(person)).OfType<Person>()
            .Where(p => p is { IsAlive: true, IsVisitor: false, WantsToLeave: false } && p != person && _people.Contains(p)),
    ];

    private void LeaveJobs(Person person)
    {
        foreach (var job in _businesses.Where(b => b.Employees.Any(e => e.PersonId == person.Id)).ToList())
        {
            Update(job with { Employees = [.. job.Employees.Where(e => e.PersonId != person.Id)] });
        }
    }

    /// <summary>
    /// Na própria oficina, quem lidera prepara o que carrega e leva à banca pelo negócio. Uma oficina vazia pode ser
    /// ocupada por quem ainda não tem a sua.
    /// </summary>
    private CommandResult UseWorkshopWithFounder(Building workshop)
    {
        if (BusinessIn(workshop) is not { } business)
        {
            if (FounderBusiness is not null)
            {
                return CommandResult.AlreadyBuilt;
            }

            if (!AreBusinessesKnown)
            {
                return CommandResult.NeedsMarket;
            }

            if (PurseOf(Founder) < Rules.Businesses.OpenCoins)
            {
                return CommandResult.NotEnoughCoins;
            }

            StartBusiness(Founder, GoodMostWanted(), workshop);
            return CommandResult.Ok;
        }

        if (!IsFoundersOwn(business))
        {
            return CommandResult.NotYours;
        }

        if (Market is null)
        {
            return CommandResult.NeedsMarket;
        }

        if (Founder.Cargo is not { Hides: 0 } cargo || cargo.Resource != business.Good)
        {
            return CommandResult.NothingToTrade;
        }

        if (OnSale(cargo.Resource) >= Rules.Market.Capacity)
        {
            return CommandResult.MarketFull;
        }

        var spot = WorkSpotOf(Founder, business);
        var result = GiveFounderOrder(new Order(OrderKind.Deposit), spot, p => p == spot);
        if (result == CommandResult.Ok && !cargo.IsPrepared)
        {
            Founder.Cargo = cargo with { Use = CargoUse.ForSale, BusinessId = business.Id };
        }

        return result;
    }
}
