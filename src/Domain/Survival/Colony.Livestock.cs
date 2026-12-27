using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Criação de galinhas e porcos. Os bichos são pegos vivos e levados ao cercado; com trato todos os dias dão ovos,
/// crias e carne, e sem trato fogem.
/// </summary>
public sealed partial class Colony
{
    private const int LivestockRoll = 3100;

    /// <summary>Se já apareceram os primeiros bichos que dá para criar.</summary>
    public bool IsLivestockKnown { get; private set; }

    /// <summary>O cercado em que a espécie é criada; nulo para bichos do mato.</summary>
    public BuildingKind? PenFor(AnimalKind kind) => Rules.Livestock.TryGetValue(kind, out var rule) ? rule.Pen : null;

    /// <summary>A espécie criada em um cercado; nulo para as outras construções.</summary>
    public AnimalKind? SpeciesOf(BuildingKind pen) =>
        Rules.Livestock.Where(l => l.Value.Pen == pen).Select(l => (AnimalKind?)l.Key).FirstOrDefault();

    public IEnumerable<Animal> AnimalsIn(Building pen) => _animals.Where(a => a.PenId == pen.Id);

    public bool IsYoung(Animal animal) =>
        Rules.Livestock.TryGetValue(animal.Kind, out var rule) && Time.Day - animal.BornDay < rule.GrowDays;

    /// <summary>Se os bichos do cercado já foram tratados hoje.</summary>
    public bool IsTended(Building pen) => pen.TendedDay >= Time.Day;

    /// <summary>Comida do estoque que os bichos do cercado comem hoje.</summary>
    public int FeedFor(Building pen)
    {
        var rule = Rules.Livestock[SpeciesOf(pen.Kind)!.Value];
        var tenths = AnimalsIn(pen).Count() * rule.FeedTenths * (Season == Season.Winter ? rule.WinterFeedPercent : 100) / 100;
        return (tenths + 9) / 10;
    }

    /// <summary>Lugar do lado de fora, junto à porteira, de onde se trata dos bichos.</summary>
    public GridPosition GateOf(Building pen) => GateAt(pen.Position, Rules.Buildings[pen.Kind].Size);

    private static GridPosition GateAt(GridPosition corner, int size) => new(corner.X + 1, corner.Y + size);

    /// <summary>Trata dos bichos ou, se for o caso, leva um solto para o cercado.</summary>
    public CommandResult TendWithFounder(int penId)
    {
        if (_buildings.Find(b => b.Id == penId) is not { IsComplete: true } pen || SpeciesOf(pen.Kind) is not { } kind)
        {
            return CommandResult.InvalidTarget;
        }

        if (!AnimalsIn(pen).Any())
        {
            return CandidatesFor(kind).MinBy(a => a.Position.DistanceTo(Founder.Position)) is { } loose
                ? CaptureWithFounder(loose.Id)
                : CommandResult.NoAnimals;
        }

        return IsTended(pen) ? CommandResult.AlreadyTended
            : _stock[ResourceKind.Food] < FeedFor(pen) ? CommandResult.NotEnoughFood
            : GiveFounderOrder(new Order(OrderKind.Tend, TargetId: penId), GateOf(pen), p => p == GateOf(pen));
    }

    public CommandResult CaptureWithFounder(int animalId, bool isSure = false)
    {
        if (_animals.Find(a => a.Id == animalId) is not { PenId: null } animal || SpeciesFrom(animal.Kind) is not { } species)
        {
            return CommandResult.InvalidTarget;
        }

        return PenWithRoom(species) is null
            ? CommandResult.NeedsPen
            : !isSure && animal.Kind != species && !IsPlentiful(animal.Kind) ? CommandResult.EndangersSpecies
            : GiveFounderOrder(
                new Order(OrderKind.Capture, TargetId: animalId, IsSure: isSure), animal.Position, p => p.DistanceTo(animal.Position) <= 1);
    }

    /// <summary>Em que espécie de criação o bicho se torna: o javali vira porco.</summary>
    private AnimalKind? SpeciesFrom(AnimalKind kind) =>
        Rules.Livestock.ContainsKey(kind) ? kind
        : Rules.Livestock.Where(l => l.Value.Wild == kind).Select(l => (AnimalKind?)l.Key).FirstOrDefault();

    /// <summary>Um cercado pronto com lugar, contando os que já estão sendo levados para ele.</summary>
    private Building? PenWithRoom(AnimalKind species) => _buildings.Find(b =>
        b.IsComplete && b.Kind == Rules.Livestock[species].Pen
        && AnimalsIn(b).Count() + _animals.Count(a => a.Kind == species && a.LeaderId is not null) < Rules.Livestock[species].Capacity);

    /// <summary>Bichos que dá para pegar: os soltos da espécie e, sem ameaçar o mato, os selvagens dela.</summary>
    private IEnumerable<Animal> CandidatesFor(AnimalKind species) => _animals.Where(a =>
        a.PenId is null && a.LeaderId is null && IsRevealed(a.Position) && (a.Kind == species || (a.Kind == Rules.Livestock[species].Wild && IsPlentiful(a.Kind))));

    private void UpdateLivestock()
    {
        if (Time.Minute != 0 || Time.Hour != Rules.NightEndHour)
        {
            return;
        }

        if (!IsLivestockKnown && IsSettlement && Time.Day >= Rules.Livestock[AnimalKind.Hen].StartDay && _scenario is { LooseHens.Count: > 0 } scenario)
        {
            IsLivestockKnown = true;
            foreach (var cell in scenario.LooseHens.Where(c => Pathfinder.IsWalkable(Map, c)))
            {
                AddAnimal(AnimalKind.Hen, cell, -Rules.Livestock[AnimalKind.Hen].GrowDays);
            }

            Report(new GameEvent(EventKind.HensSighted, Time.TotalMinutes, Animal: AnimalKind.Hen));
        }

        foreach (var pen in _buildings.Where(b => b.IsComplete && SpeciesOf(b.Kind) is not null))
        {
            StartDayIn(pen);
        }
    }

    /// <summary>Todo amanhecer: quem foi tratado na véspera bota ovos e cria; quem passa fome acaba fugindo.</summary>
    private void StartDayIn(Building pen)
    {
        var animals = AnimalsIn(pen).ToList();
        if (animals.Count == 0)
        {
            return;
        }

        var kind = animals[0].Kind;
        var rule = Rules.Livestock[kind];
        if (IsLeaking(pen) || Time.Day - pen.TendedDay > rule.HungryDays)
        {
            var runaway = animals[Roll(Time.Day, LivestockRoll + pen.Id, animals.Count)];
            runaway.PenId = null;
            runaway.Home = runaway.Position;
            Report(new GameEvent(
                EventKind.AnimalEscaped, Time.TotalMinutes, Building: pen.Kind, Animal: kind, Amount: IsLeaking(pen) ? 1 : 0));
            return;
        }

        if (pen.TendedDay < Time.Day - 1)
        {
            return;
        }

        var adults = animals.Where(a => !IsYoung(a)).ToList();
        var eggs = adults.Count(a => Roll(Time.Day, LivestockRoll + 100 + a.Id, 100)
            < (Season == Season.Winter ? rule.WinterEggsPercent : rule.EggsPercent) + (Time.Day - pen.CaredDay <= 1 ? Rules.Pastimes.CaredEggsPercent : 0));
        pen.Eggs = Math.Min(pen.Eggs + eggs, Rules.CarryCapacity * 2);
        if (adults.Count >= BreedingPair && animals.Count < rule.Capacity && Season != Season.Winter
            && Roll(Time.Day, LivestockRoll + 50 + pen.Id, 100) < rule.BirthPercent)
        {
            AddAnimal(kind, adults[0].Position, Time.Day).PenId = pen.Id;
            Report(new GameEvent(EventKind.AnimalBorn, Time.TotalMinutes, Building: pen.Kind, Animal: kind));
        }
    }

    /// <summary>O que há para fazer com os bichos agora, do mais urgente ao que pode esperar.</summary>
    private List<Order> LivestockTasks()
    {
        var tasks = new List<Order>();
        var pens = _buildings.Where(b => b.IsComplete && SpeciesOf(b.Kind) is not null).ToList();
        foreach (var pen in pens.Where(p => AnimalsIn(p).Any() && !IsTended(p) && _stock[ResourceKind.Food] >= FeedFor(p)))
        {
            tasks.Add(new Order(OrderKind.Tend, TargetId: pen.Id));
        }

        foreach (var pen in pens)
        {
            var species = SpeciesOf(pen.Kind)!.Value;
            var room = Rules.Livestock[species].Capacity - AnimalsIn(pen).Count();

            // Do mato vem só o casal que começa a criação; os fugidos voltam todos.
            var wanted = CandidatesFor(species)
                .OrderBy(a => a.Kind == species ? 0 : 1)
                .ThenBy(a => a.Position.DistanceTo(pen.Position))
                .ThenBy(a => a.Id)
                .Take(room)
                .Where((a, i) => a.Kind == species || AnimalsIn(pen).Count() + i < BreedingPair);
            tasks.AddRange(wanted.Select(a => new Order(OrderKind.Capture, TargetId: a.Id)));
            tasks.AddRange(_animals.Where(a => a.Kind == species && a.LeaderId is not null)
                .Select(a => new Order(OrderKind.Capture, TargetId: a.Id)));
        }

        tasks.AddRange(pens.Where(CanSlaughter).Select(p => new Order(OrderKind.Slaughter, TargetId: p.Id)));
        return tasks;
    }

    /// <summary>
    /// O grupo abate só o que passa do casal: quando o cercado enche ou, com ele pela metade, quando falta comida ou
    /// pele. O lugar vago deixa nascer outra cria.
    /// </summary>
    private bool CanSlaughter(Building pen)
    {
        var rule = Rules.Livestock[SpeciesOf(pen.Kind)!.Value];
        var isNeeded = _stock[ResourceKind.Food] < TargetOf(Goal.Food) * Rules.Settlement.RefillBelowPercent / 100
            || (rule.Hides > 0 && ProgressOf(Goal.Hides) < TargetOf(Goal.Hides));
        return AnimalsIn(pen).Count(a => !IsYoung(a)) > BreedingPair
            && _stock[ResourceKind.Food] < StorageCapacity
            && AnimalsIn(pen).Count() >= (isNeeded ? (rule.Capacity / 2) + 1 : rule.Capacity);
    }

    /// <summary>A primeira tarefa com os bichos que ninguém mais pegou.</summary>
    private Order? FindLivestockTask(Person person) => LivestockTasks().Find(
        t => !_people.Exists(p => p != person && p.Order is { } o && o.Kind == t.Kind && o.TargetId == t.TargetId));

    private GridPosition? PlaceOf(Order task) => task.Kind == OrderKind.Capture
        ? _animals.Find(a => a.Id == task.TargetId)?.Position
        : _buildings.Find(b => b.Id == task.TargetId) is { } pen ? GateOf(pen) : null;

    private Order? ChooseTending(Person person)
    {
        if (person.Cargo is { } cargo)
        {
            if (_stock[cargo.Resource] < StorageCapacity)
            {
                return new Order(OrderKind.Deposit);
            }

            person.Cargo = null;
        }

        return FindLivestockTask(person);
    }

    private bool Tend(Person person, Order order)
    {
        if (person.Cargo is not null)
        {
            return DeliverBeforeAnimals(person);
        }

        if (_buildings.Find(b => b.Id == order.TargetId) is not { IsComplete: true } pen || IsTended(pen)
            || SpeciesOf(pen.Kind) is not { } kind || _stock[ResourceKind.Food] < FeedFor(pen))
        {
            return false;
        }

        if (WorkAtGate(person, pen, Rules.Livestock[kind].TendMinutes) is { } isWorking)
        {
            return isWorking;
        }

        TakeFromStock(ResourceKind.Food, FeedFor(pen), StockFlow.AnimalFeed);
        pen.TendedDay = Time.Day;
        if (pen.Eggs > 0)
        {
            person.Cargo = new Cargo(ResourceKind.Food, pen.Eggs, Source: FoodSource.Eggs);
            pen.Eggs = 0;
            person.SetOrder(new Order(OrderKind.Deposit));
            return true;
        }

        return false;
    }

    private bool Slaughter(Person person, Order order)
    {
        if (person.Cargo is not null)
        {
            return DeliverBeforeAnimals(person);
        }

        if (_buildings.Find(b => b.Id == order.TargetId) is not { IsComplete: true } pen || !CanSlaughter(pen))
        {
            return false;
        }

        var animal = AnimalsIn(pen).OrderBy(a => a.BornDay).ThenBy(a => a.Id).First();
        var rule = Rules.Livestock[animal.Kind];
        if (WorkAtGate(person, pen, rule.SlaughterMinutes) is { } isWorking)
        {
            return isWorking;
        }

        _animals.Remove(animal);
        person.Cargo = new Cargo(ResourceKind.Food, rule.Meat, rule.Hides, FoodSource.Meat);
        Report(new GameEvent(EventKind.AnimalSlaughtered, Time.TotalMinutes, person.Id, Animal: animal.Kind, Amount: rule.Meat));
        person.SetOrder(new Order(OrderKind.Deposit));
        return true;
    }

    private bool DeliverBeforeAnimals(Person person)
    {
        var delivery = Deposit(person);
        return delivery == Travel.OnTheWay || (delivery == Travel.Arrived && person.Cargo is null);
    }

    /// <summary>Um minuto de trabalho na porteira. Nulo quando o trabalho termina; falso se não há como chegar.</summary>
    private bool? WorkAtGate(Person person, Building pen, int minutes)
    {
        var travel = TravelTo(person, GateOf(pen), 0);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (!TryWork(person, Rules.Husbandry.Effort))
        {
            return true;
        }

        person.GatherProgress += WorkIn(person, SkillKind.Nature, 1);
        if (person.GatherProgress < minutes)
        {
            return true;
        }

        person.GatherProgress = 0;
        return null;
    }

    /// <summary>Cerca o bicho com um punhado de comida, amarra e leva até a porteira.</summary>
    private bool Capture(Person person, Order order)
    {
        if (person.Cargo is not null)
        {
            return DeliverBeforeAnimals(person);
        }

        if (_animals.Find(a => a.Id == order.TargetId) is not { PenId: null } animal || SpeciesFrom(animal.Kind) is not { } species)
        {
            return false;
        }

        var rule = Rules.Livestock[species];
        if (animal.LeaderId is not null)
        {
            var pen = _buildings.Find(b => b.IsComplete && b.Kind == rule.Pen && AnimalsIn(b).Count() < rule.Capacity);
            if (pen is null)
            {
                return false;
            }

            animal.LeaderId = person.Id;
            var way = TravelTo(person, GateOf(pen), 0);
            if (way != Travel.Arrived)
            {
                return way == Travel.OnTheWay;
            }

            // O primeiro bicho começa tratado; os outros seguem o que já foi feito hoje.
            pen.TendedDay = AnimalsIn(pen).Any() ? pen.TendedDay : Time.Day;
            (animal.PenId, animal.LeaderId) = (pen.Id, null);
            (animal.StepTarget, animal.StepElapsed, animal.FleeTarget) = (null, 0, null);
            animal.Position = new GridPosition(pen.Position.X + 1, pen.Position.Y + Rules.Buildings[pen.Kind].Size - 1);
            Report(new GameEvent(EventKind.AnimalPenned, Time.TotalMinutes, person.Id, Building: pen.Kind, Animal: animal.Kind));
            return false;
        }

        if (PenWithRoom(species) is null || (animal.Kind != species && !order.IsSure && !IsPlentiful(animal.Kind)))
        {
            return false;
        }

        var travel = TravelTo(person, animal.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (animal.StepTarget is not null || !TryWork(person, Rules.Husbandry.Effort))
        {
            return true;
        }

        person.GatherProgress += WorkIn(person, SkillKind.Nature, 1);
        if (person.GatherProgress < rule.CaptureMinutes)
        {
            return true;
        }

        person.GatherProgress = 0;
        if (Roll((int)Time.TotalMinutes, LivestockRoll + 200 + animal.Id, 100) >= rule.CapturePercent)
        {
            Escape(animal, person);
            return true;
        }

        animal.Kind = species;
        animal.LeaderId = person.Id;
        return true;
    }

    /// <summary>O bicho amarrado segue quem o leva; se a pessoa larga a corda, ele fica solto ali.</summary>
    private void FollowLeader(Animal animal)
    {
        var leader = _people.Find(p => p.Id == animal.LeaderId);
        if (leader is not { IsAlive: true, Order.Kind: OrderKind.Capture } || leader.Order.TargetId != animal.Id)
        {
            animal.LeaderId = null;
            animal.Home = animal.Position;
            return;
        }

        if (animal.Position.DistanceTo(leader.Position) > 1)
        {
            StepTowards(animal, p => p.DistanceTo(leader.Position) <= 1);
        }
    }

    /// <summary>Um cercado que os lobos alcançam: tem bichos e está fora da luz da fogueira.</summary>
    private Building? ExposedPen(Animal wolf) => _buildings
        .Where(b => b.IsComplete && AnimalsIn(b).Any() && !IsProtected(b.Position))
        .MinBy(b => DistanceTo(b, wolf.Position));

    /// <summary>Se o lugar está na luz da fogueira, onde os lobos não chegam.</summary>
    public bool IsNearFire(GridPosition cell) => cell.DistanceTo(Camp) <= Rules.Wolves.FireRadius;

    private void Raid(Animal wolf, Building pen)
    {
        wolf.IsLeaving = true;
        wolf.IsStalking = false;
        if (!IsLeaking(pen) && Roll((int)Time.TotalMinutes, LivestockRoll + 300 + wolf.Id, 100) < Rules.Husbandry.FenceHoldsPercent)
        {
            return;
        }

        var prey = AnimalsIn(pen).OrderBy(a => IsYoung(a) ? 0 : 1).ThenBy(a => a.Id).First();
        _animals.Remove(prey);
        Report(new GameEvent(EventKind.WolfTookAnimal, Time.TotalMinutes, Building: pen.Kind, Animal: prey.Kind));
    }

    private IEnumerable<Alert> LivestockWarnings() => _buildings
        .Where(b => b.IsComplete && SpeciesOf(b.Kind) is not null && AnimalsIn(b).Any() && !IsTended(b)
            && (Time.Day - b.TendedDay > 1 || Time.Hour >= Rules.FreeTimeHour))
        .Select(b => new Alert(
            AlertKind.AnimalsUntended, Building: b.Kind, Amount: FeedFor(b),
            Cause: _priorities[Goal.Animals] == PriorityLevel.Stopped ? ShortageCause.Stopped
                : _stock[ResourceKind.Food] < FeedFor(b) ? ShortageCause.NoSource
                : WorkersOn(Goal.Animals) > 0 ? ShortageCause.BeingSolved
                : ShortageCause.NoWorkers));
}
