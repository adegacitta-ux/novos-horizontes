using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Bichos da ilha e a caça. Eles se reproduzem, mas podem acabar.</summary>
public sealed partial class Colony
{
    private const int FleeStepMinutes = 1;

    /// <summary>Primeira finalidade dos sorteios de animais em <see cref="Roll"/>; cada animal soma o seu número.</summary>
    private const int AnimalRoll = 1000;

    /// <summary>Um casal: com esta quantidade ou menos, a espécie está ameaçada e os caçadores a poupam.</summary>
    private const int BreedingPair = 2;

    /// <summary>Desta distância em diante, quem caça anda abaixado.</summary>
    private const int StalkDistance = 5;

    /// <summary>Parte da espera junto da presa depois da qual vem o golpe.</summary>
    private const int StrikeFromPercent = 72;

    private readonly List<Animal> _animals = [];
    private readonly List<Carcass> _carcasses = [];
    private int _nextAnimalId = 1;

    public IReadOnlyList<Animal> Animals => _animals;

    /// <summary>Bichos abatidos, à espera de quem separe a carne e a pele.</summary>
    public IReadOnlyList<Carcass> Carcasses => _carcasses;

    /// <summary>Se o grupo já sabe caçar e costurar peles.</summary>
    public bool IsHuntingKnown => Time.TotalMinutes >= HuntingStartMinute;

    private long HuntingStartMinute => ((Rules.HuntingDay - 1L) * GameTime.MinutesPerDay) + (Rules.NightEndHour * 60);

    public int CountOf(AnimalKind kind) => _animals.Count(a => a.Kind == kind);

    /// <summary>Um bicho solto; os do cercado fazem parte dele.</summary>
    public Animal? AnimalAt(GridPosition cell) => _animals.Find(
        a => a.PenId is null && (a.Position == cell || a.StepTarget == cell));

    /// <summary>Quantos ainda vivem soltos na ilha.</summary>
    public int WildCountOf(AnimalKind kind) => _animals.Count(a => a.Kind == kind && a.PenId is null);

    /// <summary>Se um morador caçaria esta espécie: há ferramenta para ela, e ela não está ameaçada.</summary>
    public bool IsPlentiful(AnimalKind kind) => CountOf(kind) > BreedingPair;

    /// <summary>Manda o fundador caçar. Com a espécie ameaçada, só vai se o jogador confirmar.</summary>
    public CommandResult HuntWithFounder(int animalId, bool isSure = false)
    {
        if (_carcasses.Find(c => c.Id == animalId) is { } carcass)
        {
            return GiveFounderOrder(
                new Order(OrderKind.Hunt, TargetId: animalId), carcass.Position, p => p.DistanceTo(carcass.Position) <= 1);
        }

        if (_animals.Find(a => a.Id == animalId) is not { } animal || Rules.Animals[animal.Kind].CatchMinutes == 0)
        {
            return CommandResult.InvalidTarget;
        }

        if (!IsHuntingKnown)
        {
            return CommandResult.NotAvailableYet;
        }

        return FreeWeapon(Founder, animal.Kind) is null
            ? CommandResult.NeedsWeapon
            : !isSure && !IsPlentiful(animal.Kind) ? CommandResult.EndangersSpecies
            : GiveFounderOrder(
                new Order(OrderKind.Hunt, TargetId: animalId, IsSure: isSure), animal.Position,
                p => p.DistanceTo(animal.Position) <= 1);
    }

    private void AddAnimals(Scenario scenario)
    {
        foreach (var animal in scenario.Animals)
        {
            if (!Pathfinder.IsWalkable(Map, animal.Position))
            {
                throw new FormatException($"Animal fora da terra firme em {animal.Position}.");
            }

            AddAnimal(animal.Kind, animal.Position);
        }
    }

    private Animal AddAnimal(AnimalKind kind, GridPosition home, int bornDay = 0)
    {
        var animal = new Animal(_nextAnimalId++, kind, home, home) { BornDay = bornDay };
        _animals.Add(animal);
        return animal;
    }

    private void UpdateAnimals()
    {
        if (Time.TotalMinutes == HuntingStartMinute)
        {
            Report(new GameEvent(EventKind.HuntingLearned, Time.TotalMinutes));
        }

        if (Time.Hour == Rules.NightEndHour && Time.Minute == 0)
        {
            // O que ficou no mato de um dia para o outro se perde.
            _carcasses.RemoveAll(c => c.FellOn < Time.Day - 1);
            Breed();
        }

        foreach (var animal in _animals.Where(a => a.Kind != AnimalKind.Wolf))
        {
            Roam(animal);
        }

        UpdateNight();
    }

    /// <summary>Todo amanhecer, fora do inverno, cada espécie com um casal pode ter um filhote.</summary>
    private void Breed()
    {
        foreach (var (kind, rule) in Rules.Animals.Where(a => a.Value.Capacity > 0))
        {
            var count = CountOf(kind);
            var room = _scenario?.AnimalRoom.GetValueOrDefault(kind) ?? 0;
            if (Season != Season.Winter && count >= BreedingPair && count < Math.Max(room, rule.Capacity)
                && Roll(Time.Day, AnimalRoll - 1 - (int)kind, 100) < rule.BirthPercent)
            {
                // Em uma ilha maior, o filhote nasce junto de qualquer um deles, e não sempre no mesmo canto.
                var parents = _animals.Where(a => a.Kind == kind && a.PenId is null).ToList();
                AddAnimal(kind, room == 0 || parents.Count == 0 ? _animals.First(a => a.Kind == kind).Home : parents[Roll(Time.Day, AnimalRoll - 10 - (int)kind, parents.Count)].Home);
            }
        }
    }

    private void Roam(Animal animal)
    {
        var rule = Rules.Animals[animal.Kind];
        if (!FinishStep(animal, animal.FleeTarget is null ? rule.StepMinutes : FleeStepMinutes)
            || IsCornered(animal))
        {
            return;
        }

        if (animal.LeaderId is not null)
        {
            FollowLeader(animal);
            return;
        }

        if (animal.FleeTarget is { } refuge)
        {
            if (!StepTowards(animal, p => p == refuge))
            {
                animal.FleeTarget = null;
            }

            return;
        }

        // Passeia de vez em quando, sem se afastar de casa.
        var minute = (int)Time.TotalMinutes;
        if (Roll(minute, AnimalRoll + animal.Id, 100) >= rule.WanderPercent)
        {
            return;
        }

        var way = Roll(minute, AnimalRoll + animal.Id + 500, 9);
        var next = new GridPosition(animal.Position.X + (way % 3) - 1, animal.Position.Y + (way / 3) - 1);
        if (animal.PenId is { } penId)
        {
            if (!IsNight && next != animal.Position && BuildingAt(next)?.Id == penId)
            {
                animal.StepTarget = next;
            }

            return;
        }

        if (next != animal.Position && next.DistanceTo(animal.Home) <= rule.Range && !IsAmongPeople(animal, next)
            && Pathfinder.CanStep(Map, animal.Position, next) && BuildingAt(next) is null)
        {
            animal.StepTarget = next;
        }
    }

    /// <summary>Bicho solto não passeia pela roda da fogueira nem por cima de alguém; quem já está lá pode sair.</summary>
    private bool IsAmongPeople(Animal animal, GridPosition next) =>
        next.DistanceTo(Camp) <= Math.Min(1, animal.Position.DistanceTo(Camp))
        || _people.Exists(p => p.IsAlive && p.Position == next);

    /// <summary>Se um caçador já chegou até o animal.</summary>
    private bool IsCornered(Animal animal) => animal is { FleeTarget: null, LeaderId: null } && _people.Exists(
        p => p.Order is { Kind: OrderKind.Hunt or OrderKind.Capture } order && order.TargetId == animal.Id
            && p.StepTarget is null && !p.IsTakingBreak && p.Position.DistanceTo(animal.Position) <= 1);

    /// <summary>Continua o passo em andamento. Verdadeiro quando o animal está parado em uma célula.</summary>
    private static bool FinishStep(Animal animal, int minutes)
    {
        if (animal.StepTarget is not { } target)
        {
            return true;
        }

        if (++animal.StepElapsed < minutes)
        {
            return false;
        }

        animal.Position = target;
        animal.StepTarget = null;
        animal.StepElapsed = 0;
        return true;
    }

    /// <summary>Dá um passo pelo caminho mais curto. Falso se já chegou ou se não há caminho.</summary>
    private bool StepTowards(Animal animal, Func<GridPosition, bool> isGoal)
    {
        if (Pathfinder.Find(Map, animal.Position, isGoal) is not { Count: > 0 } path)
        {
            return false;
        }

        animal.StepTarget = path[0];
        return true;
    }

    private Tool? FreeWeapon(Person person, AnimalKind prey) => _tools.Find(
        t => (t.HolderId is null || t.HolderId == person.Id) && Rules.Tools[t.Kind].Prey.Contains(prey));

    /// <summary>Peles que ainda faltam para todos terem roupa quente.</summary>
    private int MissingHides => Math.Max(
        0, (_people.Count(p => p.IsAlive && !HasCoat(p)) * Rules.Tools[ToolKind.Coat].HideCost) - _stock[ResourceKind.Hide]);

    private Order? ChooseHunting(Person person)
    {
        DropCargoWithoutRoom(person, ResourceKind.Food);
        if (person.Cargo is not null)
        {
            return new Order(OrderKind.Deposit);
        }

        if (CarcassFor(person) is { } left)
        {
            return new Order(OrderKind.Hunt, TargetId: left.Id);
        }

        if (ShouldReadTracks(person) is { } reading)
        {
            return reading;
        }

        // Com a despensa cheia, só vale caçar se ainda faltar pele.
        if (_stock[ResourceKind.Food] >= StorageCapacity && MissingHides == 0)
        {
            return null;
        }

        return FindPrey(person) is { } prey ? new Order(OrderKind.Hunt, TargetId: prey.Id) : ChooseScouting(person, Assignment.Hunt);
    }

    /// <summary>O animal mais perto que a pessoa pode caçar e que ninguém mais está caçando.</summary>
    private Animal? FindPrey(Person person) => _animals
        .Where(a => IsRevealed(a.Position) && IsPlentiful(a.Kind) && FreeWeapon(person, a.Kind) is not null
                && !_people.Exists(p => p != person && p.Order is { Kind: OrderKind.Hunt } o && o.TargetId == a.Id))
        .OrderBy(a => a.Position.DistanceTo(person.Position))
        .ThenBy(a => a.Id)
        .FirstOrDefault();

    private bool Hunt(Person person, Order order)
    {
        if (person.Cargo is not null)
        {
            DropCargoWithoutRoom(person, ResourceKind.Food);
            return Deposit(person) == Travel.OnTheWay;
        }

        if (_carcasses.Find(c => c.Id == order.TargetId) is { } carcass)
        {
            return Dress(person, carcass);
        }

        // Outro caçador pode ter pegado um antes; só o jogador escolhe caçar o último casal, e depois de confirmar.
        if (_animals.Find(a => a.Id == order.TargetId) is not { } animal
            || (!order.IsSure && !IsPlentiful(animal.Kind)))
        {
            return false;
        }

        if (FetchTool(person, t => t.Prey.Contains(animal.Kind)) is { } isFetching)
        {
            return isFetching;
        }

        var travel = TravelTo(person, animal.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (animal.StepTarget is not null)
        {
            return true;
        }

        var rule = Rules.Animals[animal.Kind];
        if (HeldTool(person, t => t.Prey.Contains(animal.Kind)) is not { } weapon)
        {
            return false;
        }

        if (!TryWork(person, rule.Effort * Rules.Tools[weapon.Kind].EffortPercent / 100))
        {
            return true;
        }

        person.GatherProgress += WorkIn(person, SkillKind.Nature, 1);
        if (person.GatherProgress < rule.CatchMinutes - rule.DressMinutes)
        {
            return true;
        }

        // Errar custa o mesmo tempo que aproveitar o bicho: quem erra retoma o fôlego antes do golpe seguinte.
        person.GatherProgress = -rule.DressMinutes;
        var isCaught = Roll((int)Time.TotalMinutes, AnimalRoll + animal.Id, 100)
            < rule.CatchPercent * Rules.Tools[weapon.Kind].Power;
        Wear(weapon, person);
        if (!isCaught)
        {
            Escape(animal, person);
            return true;
        }

        person.GatherProgress = 0;
        _animals.Remove(animal);
        _carcasses.Add(new Carcass(animal.Id, animal.Kind, animal.Position, Time.Day));
        if (CountOf(animal.Kind) < BreedingPair)
        {
            Report(new GameEvent(EventKind.SpeciesDoomed, Time.TotalMinutes, Animal: animal.Kind));
        }
        else if (CountOf(animal.Kind) == BreedingPair
            && !_events.Exists(e => e.Kind == EventKind.SpeciesScarce && e.Animal == animal.Kind))
        {
            Report(new GameEvent(EventKind.SpeciesScarce, Time.TotalMinutes, Animal: animal.Kind));
        }

        return true;
    }

    /// <summary>Com o bicho no chão, separa a carne e tira a pele. O tempo já fazia parte da caça.</summary>
    private bool Dress(Person person, Carcass carcass)
    {
        var travel = TravelTo(person, carcass.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        var rule = Rules.Animals[carcass.Kind];
        if (!TryWork(person, rule.Effort))
        {
            return true;
        }

        person.GatherProgress = Math.Max(0, person.GatherProgress) + WorkIn(person, SkillKind.Nature, 1);
        if (person.GatherProgress < rule.DressMinutes)
        {
            return true;
        }

        person.GatherProgress = 0;
        _carcasses.Remove(carcass);
        person.Cargo = new Cargo(ResourceKind.Food, rule.Meat, rule.Hides, FoodSource.Meat);
        Report(new GameEvent(EventKind.AnimalCaught, Time.TotalMinutes, person.Id, Animal: carcass.Kind));
        return true;
    }

    /// <summary>Um bicho já abatido que ninguém está aproveitando.</summary>
    private Carcass? CarcassFor(Person person) => _carcasses
        .Where(c => !_people.Exists(p => p != person && p.Order is { Kind: OrderKind.Hunt } o && o.TargetId == c.Id))
        .MinBy(c => (c.Position.DistanceTo(person.Position), c.Id));

    /// <summary>Em que passo da caça a pessoa está; nulo se não caça ou se já traz a carne.</summary>
    public HuntStage? HuntStageOf(Person person)
    {
        if (person is not { Cargo: null, IsTakingBreak: false, Order: { Kind: OrderKind.Hunt } order } || ToolBeingFetchedBy(person) is not null)
        {
            return null;
        }

        if (_carcasses.Find(c => c.Id == order.TargetId) is { } carcass)
        {
            return person.StepTarget is null && person.Position.DistanceTo(carcass.Position) <= 1 ? HuntStage.Dressing : HuntStage.Searching;
        }

        // Quem mirava um bicho que outra pessoa acaba de pegar vivo não tem mais o que caçar.
        if (_animals.Find(a => a.Id == order.TargetId) is not { } prey || Rules.Animals[prey.Kind].CatchMinutes == 0)
        {
            return null;
        }

        if (person.GatherProgress < 0)
        {
            return HuntStage.Missed;
        }

        var distance = person.Position.DistanceTo(prey.Position);
        if (person.StepTarget is not null || distance > 1)
        {
            return prey.FleeTarget is null && distance <= StalkDistance ? HuntStage.Stalking : HuntStage.Searching;
        }

        var rule = Rules.Animals[prey.Kind];
        return person.GatherProgress >= (rule.CatchMinutes - rule.DressMinutes) * StrikeFromPercent / 100 ? HuntStage.Striking : HuntStage.Aiming;
    }

    /// <summary>De 0 a 100, quanto do passo atual da caça já passou: a espera, o golpe ou o trabalho com a faca.</summary>
    public int HuntPercentOf(Person person)
    {
        if (HuntStageOf(person) is not { } stage || person.Order?.TargetId is not { } id)
        {
            return 0;
        }

        if (stage == HuntStage.Dressing)
        {
            return person.GatherProgress * 100 / Rules.Animals[_carcasses.First(c => c.Id == id).Kind].DressMinutes;
        }

        if (stage is not (HuntStage.Aiming or HuntStage.Striking))
        {
            return 0;
        }

        var rule = Rules.Animals[_animals.First(a => a.Id == id).Kind];
        var total = rule.CatchMinutes - rule.DressMinutes;
        var from = total * StrikeFromPercent / 100;
        return stage == HuntStage.Aiming ? person.GatherProgress * 100 / Math.Max(1, from) : (person.GatherProgress - from) * 100 / (total - from);
    }

    /// <summary>De cada cem golpes com esta arma, quantos acertam.</summary>
    public int CatchPercentOf(AnimalKind prey, ToolKind weapon) => Math.Min(100, Rules.Animals[prey].CatchPercent * Rules.Tools[weapon].Power);

    /// <summary>O animal corre para longe; um bicho bravo ainda machuca o caçador.</summary>
    private void Escape(Animal animal, Person hunter)
    {
        var rule = Rules.Animals[animal.Kind];
        animal.FleeTarget = Map.Positions()
            .Where(p => p.DistanceTo(animal.Home) <= rule.Range && Pathfinder.IsWalkable(Map, p) && BuildingAt(p) is null)
            .OrderByDescending(p => p.DistanceTo(hunter.Position))
            .First();
        if (rule.Bite > 0)
        {
            Hurt(hunter, rule.Bite);
            Report(new GameEvent(EventKind.HunterHurt, Time.TotalMinutes, hunter.Id, Animal: animal.Kind));

            // Uma investida que fere encerra a caçada: a pessoa recua e não repete o golpe
            // enquanto o animal ainda está fugindo. Uma nova tentativa exige nova decisão.
            hunter.SetOrder(null);
            hunter.IsTakingBreak = false;
        }
    }

    /// <summary>Um ferimento nunca mata sozinho, mas deixa a pessoa por um fio.</summary>
    private static void Hurt(Person person, int damage) =>
        person.Health = Math.Max(Math.Min(person.Health, GameRules.Full / 10), person.Health - damage);

    /// <summary>As crianças vão enroladas nas mantas dos pais e não precisam de roupa de pele.</summary>
    public bool HasCoat(Person person) => !CanWork(person) || _tools.Exists(t => t.HolderId == person.Id && Rules.Tools[t.Kind].IsClothing);

    /// <summary>Cada roupa pronta vai para quem está com mais frio e continua com a pessoa. A de quem morreu passa adiante.</summary>
    private void DressPeople()
    {
        foreach (var coat in _tools.Where(t => Rules.Tools[t.Kind].IsClothing
            && !_people.Exists(p => p.IsAlive && p.Id == t.HolderId)))
        {
            coat.HolderId = _people
                .Where(p => p.IsAlive && !HasCoat(p))
                .MinBy(p => p.GetNeed(NeedKind.Shelter).Value)?.Id;
        }
    }
}
