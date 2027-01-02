using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O assentamento: depois do primeiro inverno, o jogador define prioridades e cada morador escolhe o próprio
/// trabalho pela falta no estoque, pela aptidão, por quem já está nele e pela distância.
/// </summary>
public sealed partial class Colony
{
    private const int IdleDecisionMinutes = 10;

    /// <summary>Até onde vai a roda de quem está de folga.</summary>
    private const int LeisureRadius = 4;

    /// <summary>A partir desta porcentagem, a pessoa é considerada talentosa.</summary>
    private const int TalentPercent = 115;

    /// <summary>Lugares em volta da fogueira, em relação a ela.</summary>
    private static readonly GridPosition[] Seats =
        [new(2, 0), new(0, 2), new(-2, 0), new(1, -2), new(2, 2), new(-1, 2), new(-2, -1), new(1, 1)];

    /// <summary>Lugares nos bancos da roda de conversa, colados à mesa.</summary>
    private static readonly GridPosition[] BenchSeats =
        [new(0, -1), new(1, 0), new(0, 1), new(-1, 0), new(1, -1), new(1, 1), new(-1, 1), new(-1, -1)];

    private readonly Dictionary<Goal, PriorityLevel> _priorities =
        Enum.GetValues<Goal>().ToDictionary(goal => goal, _ => PriorityLevel.Normal);

    /// <summary>Se o acampamento já virou assentamento e os moradores escolhem o próprio trabalho.</summary>
    public bool IsSettlement { get; private set; }

    public IReadOnlyDictionary<Goal, PriorityLevel> Priorities => _priorities;

    public CommandResult SetPriority(Goal goal, PriorityLevel level)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (!IsSettlement)
        {
            return CommandResult.NotAvailableYet;
        }

        _priorities[goal] = level;
        return CommandResult.Ok;
    }

    /// <summary>Quanto o grupo já tem para a meta.</summary>
    public int ProgressOf(Goal goal) => goal switch
    {
        Goal.Works or Goal.Animals or Goal.Fields or Goal.Cleaning => 0,
        _ => _stock[ResourceOf(goal)],
    };

    /// <summary>Quanto o grupo quer ter: cresce com a população, com a estação, com a prioridade e com a obra planejada.</summary>
    public int TargetOf(Goal goal) => TargetOf(goal, _priorities[goal]);

    private int TargetOf(Goal goal, PriorityLevel level)
    {
        if (goal is Goal.Works or Goal.Animals or Goal.Fields or Goal.Cleaning)
        {
            return 0;
        }

        if (goal == Goal.Hides)
        {
            var missing = _people.Count(p => p.IsAlive && !HasCoat(p)) - _craftJobs.Count(j => j.Kind == ToolKind.Coat);
            return (Math.Max(0, missing) * Rules.Tools[ToolKind.Coat].HideCost) + (WornCoats.Count() * Rules.Consumption.Clothes.MendHides);
        }

        var reserve = Rules.Settlement.ReservePerPerson[ResourceOf(goal)]
            * (goal is Goal.Water or Goal.Food ? MouthsToFeed : LivingCount)
            + (goal == Goal.Wood ? HearthWoodPerNight : 0);
        var target = (goal, Season) switch
        {
            (Goal.Food, Season.Autumn) => Math.Max(reserve, WinterFoodTarget),
            (Goal.Wood, Season.Autumn) => reserve + WinterWoodTarget,
            (Goal.Stone, _) when TrailToPave() is not null => reserve + Rules.Pastimes.PaveStoneReserve,
            (Goal.Wood, Season.Winter) => Math.Max(reserve, WinterWoodTarget),
            _ => reserve,
        };
        return Math.Min((target * Rules.Settlement.TargetPercent[level] / 100) + ReservedOf(ResourceOf(goal)), StorageCapacity);
    }

    /// <summary>Se o estoque está perto da meta e não há obra parada.</summary>
    public bool IsMet(Goal goal) => UrgencyOf(goal, isOnIt: false) == 0 && _priorities[goal] != PriorityLevel.Stopped;

    public int WorkersOn(Goal goal) => _people.Count(p => p.IsAlive && p.Choice?.Goal == goal);

    /// <summary>Rendimento da pessoa: 100 é o comum. Soma o que ela já trouxe e o que aprendeu trabalhando.</summary>
    public int SkillPercent(Person person, SkillKind skill) =>
        100 + person.Aptitudes.GetValueOrDefault(skill)
        + Math.Min(
            Rules.Settlement.MaxPracticePercent,
            person.Practice.GetValueOrDefault(skill) / Rules.Settlement.PracticeMinutesPerPercent);

    /// <summary>A maior aptidão, se for um talento.</summary>
    public SkillKind? TalentOf(Person person)
    {
        var best = Enum.GetValues<SkillKind>().MaxBy(s => SkillPercent(person, s));
        return SkillPercent(person, best) >= TalentPercent ? best : null;
    }

    /// <summary>Para quantos décimos de dia o estoque basta.</summary>
    private int TenthsOfDaysLeft(NeedKind need) => (int)(10 * _stock[ResourceFor(need)]
        / (DailyConsumption(need) * SeasonHunger(need) * Math.Max(1, MouthsToFeed)));

    private double SeasonHunger(NeedKind need) => need == NeedKind.Food ? HungerPercent / 100.0 : 1;

    private static ResourceKind ResourceOf(Goal goal) => goal switch
    {
        Goal.Water => ResourceKind.Water,
        Goal.Food => ResourceKind.Food,
        Goal.Wood => ResourceKind.Wood,
        Goal.Stone => ResourceKind.Stone,
        Goal.Hides => ResourceKind.Hide,
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal, "Meta sem recurso."),
    };

    private static SkillKind SkillOf(NodeKind node) =>
        node is NodeKind.BerryBush or NodeKind.FishSpot ? SkillKind.Nature : SkillKind.Strength;

    private static SkillKind SkillOf(Assignment assignment) => assignment switch
    {
        Assignment.Food or Assignment.Fish or Assignment.Hunt or Assignment.Tend or Assignment.Farm => SkillKind.Nature,
        Assignment.Build => SkillKind.Handcraft,
        _ => SkillKind.Strength,
    };

    private void UpdateSettlement()
    {
        if (!IsSettlement && Time.Day >= Rules.Settlement.StartDay && Time.Hour >= Rules.NightEndHour)
        {
            IsSettlement = true;
            foreach (var person in _people)
            {
                person.Assignment = Assignment.None;
            }

            Report(new GameEvent(EventKind.SettlementFounded, Time.TotalMinutes));
        }

        if (IsSettlement && Time.Minute == 0 && !IsNight && _priorities[Goal.Works] != PriorityLevel.Stopped)
        {
            QueueReplacements();
        }
    }

    /// <summary>Costura as roupas que faltam e refaz a última ferramenta de um tipo antes de ela quebrar, se não dá para consertá-la.</summary>
    private void QueueReplacements()
    {
        var kinds = _tools
            .GroupBy(t => t.Kind)
            .Where(g => !Rules.Tools[g.Key].IsClothing && g.All(IsWorn) && !_craftJobs.Exists(j => j.Kind == g.Key)
                && !(HasWorkbench && g.Any(t => CanPayMending(t) == CommandResult.Ok)))
            .Select(g => g.Key)
            .Append(ToolKind.Coat)
            .ToList();
        foreach (var kind in kinds.Where(k => CanCraft(k) == CommandResult.Ok))
        {
            StartCraft(kind);
        }

        if (_craftJobs.Count == 0 && ToolInDemand() is { } wanted)
        {
            StartCraft(wanted);
        }
    }

    private bool IsWorn(Tool tool) => tool.UsesLeft * 100 < Rules.Tools[tool.Kind].Uses * WornPercent;

    /// <summary>Trabalho feito em um minuto. A fração acumula no relógio, para a média ficar exata.</summary>
    private int WorkIn(Person person, SkillKind skill, int power, NodeKind? source = null)
    {
        person.Practice[skill] = person.Practice.GetValueOrDefault(skill) + 1;
        CountChore(person);
        FaceDanger(person);
        var spirit = IsWishGranted(person) ? Rules.FirstWeek.GrantedWorkPercent : 100;
        if (!IsSettlement)
        {
            return Whole((long)power * spirit);
        }

        return Whole((long)power * spirit / 100 * SkillPercent(person, skill) * MoodWorkPercent(person) / 100
            * PracticeTrade(person) / 100 * PolicyPercent(source) / 100 * (Trusts(person) ? Rules.Trust.TrustedWorkPercent : 100) / 100
            * Life.WorkPercentOf(AgeOf(person)) / 100 * (IsNearBirth(person) ? Rules.Succession.Births.LightWorkPercent : 100) / 100
            * WorkDisposition(person) / 100 * WoundWorkPercent(person) / 100 * LearnByWork(person) / 100);

        int Whole(long percent) => (int)((Time.TotalMinutes * percent / 100) - ((Time.TotalMinutes - 1) * percent / 100));
    }

    /// <summary>Reavalia o trabalho a cada hora, em minutos diferentes por pessoa, ou quando ela fica sem nada.</summary>
    private void ReconsiderWork(Person person)
    {
        if (!IsSettlement || person.IsFounder || !CanWork(person) || IsNight || IsGathering || person.IsTakingTimeOff
            || person.Order is { Kind: OrderKind.Rest or OrderKind.Hunt or OrderKind.Tend or OrderKind.Capture or OrderKind.Slaughter or OrderKind.Farm or OrderKind.Track } or { ForHome: true })
        {
            return;
        }

        var interval = person.Choice is null || person.Order is null ? IdleDecisionMinutes : Rules.Settlement.DecisionMinutes;

        // A caminho de um passatempo, a pessoa pensa de novo a cada passo: no meio dele não há decisão.
        var isOnTheWay = person.Order is { Kind: OrderKind.Pastime } && person.GatherProgress == 0;
        if (!isOnTheWay && (Time.TotalMinutes + (person.Id * 7)) % interval != 0)
        {
            return;
        }

        var (choice, assignment) = ChooseWork(person);
        person.Choice = choice;
        if (assignment != person.Assignment)
        {
            person.Assignment = assignment;
            person.SetOrder(null);
        }
    }

    private (WorkChoice? Choice, Assignment Assignment) ChooseWork(Person person)
    {
        // Quem não tem barraca cuida dela primeiro.
        if (TentOf(person) is not { IsComplete: true })
        {
            return (null, Assignment.None);
        }

        // Quem acordou mal larga o serviço mais cedo, se nada falta para a noite.
        if (HasStoppedEarly(person))
        {
            return (null, Assignment.None);
        }

        // O emprego tem a sua parte do dia, enquanto não falta nada a ninguém.
        if ((person.Order ?? PlanJob(person)) is { BusinessId: not null })
        {
            return (null, Assignment.None);
        }

        return BestWork(person) is var (goal, work)
            ? (new WorkChoice(goal, ReasonFor(person, goal), SkillPercent(person, SkillOf(work)) >= TalentPercent), work)
            : (null, Assignment.None);
    }

    /// <summary>A meta em que a pessoa é mais útil agora e o jeito de atender a ela; nulo se nada falta ou se já há gente bastante.</summary>
    private (Goal Goal, Assignment Work)? BestWork(Person person)
    {
        Goal? chosen = null;
        var work = Assignment.None;
        var best = 0L;
        foreach (var goal in Enum.GetValues<Goal>())
        {
            var isOwnTrade = person.Trade?.Goal == goal;
            var urgency = UrgencyOf(goal, isOwnTrade || person.Choice?.Goal == goal);
            if (urgency == 0 || AvoidsDanger(person, goal) || HasDoneTurn(person, goal) || BestWay(person, goal) is not { } way)
            {
                continue;
            }

            // Quem vive disso não perde o lugar para quem só está ajudando.
            var others = isOwnTrade ? _people.Count(p => p != person && p.IsAlive && p.Choice?.Goal == goal && p.Trade?.Goal == goal) : OthersOn(person, goal);
            if (HasEnoughHands(goal, others))
            {
                continue;
            }

            // Quem não sabe prefere ir aonde há quem ensine, e quem ensina não conta como gente demais no serviço.
            var isApprentice = CanApprentice(person, goal);

            // Quem já está no trabalho tende a continuar nele, para não ficar indo e voltando.
            var score = (long)urgency * Rules.Settlement.Weights[goal] * Rules.Settlement.PriorityPercent[Distrusts(person) ? PriorityLevel.Normal : _priorities[goal]]
                * SkillPercent(person, SkillOf(way.Assignment)) * (person.Choice?.Goal == goal ? 130 : 100)
                / 100 * TradePercent(person, goal) / 100 * CraftPercent(person, goal) / 100 * (isApprentice ? Rules.Learning.ApprenticePercent : 100) / 100 * CompanyPercent(person, goal)
                / ((isApprentice ? Math.Max(1, others) : 1 + others) * (40 + way.Distance));
            if (score > best)
            {
                (chosen, work, best) = (goal, way.Assignment, score);
            }
        }

        return chosen is { } result ? (result, work) : null;
    }

    /// <summary>Se os que já estão na meta a completam em poucas viagens. Quando falta para o dia, todos ajudam.</summary>
    private bool HasEnoughHands(Goal goal, int workers) =>
        goal == Goal.Animals ? workers >= LivestockTasks().Count
        : goal == Goal.Fields ? workers >= FieldRoom
        : goal == Goal.Cleaning ? workers * Rules.Chores.LittersPerWorker >= _litter.Count
        : goal != Goal.Works ? !IsShort(goal) && workers * Rules.CarryCapacity * Rules.Settlement.TripsPerWorker >= TargetOf(goal) - ProgressOf(goal)
        : _craftJobs.Count == 0 && _buildings.TrueForAll(b => !b.IsUnderWork) && workers >= _buildings.Count(NeedsRepair) + (HasWorkbench ? _tools.Count(t => IsAtHand(t) && NeedsMending(t)) : 0);

    /// <summary>No tempo livre, a pessoa guarda o que carrega e senta no seu lugar na roda.</summary>
    private Order? ChooseLeisure(Person person)
    {
        if (person.Cargo is { } cargo && _stock[cargo.Resource] < StorageCapacity)
        {
            return new Order(OrderKind.Deposit);
        }

        if (IsAtOwnDoor(person))
        {
            return null;
        }

        // Com os bancos cheios, os outros ficam de pé em volta.
        var closest = LeisureCircle is null ? Seats : BenchSeats;
        for (var i = 0; i < closest.Length + Seats.Length; i++)
        {
            var offset = i < closest.Length ? closest[(person.Id + i) % closest.Length] : Seats[(person.Id + i) % Seats.Length];
            var seat = new GridPosition(LeisurePosition.X + offset.X, LeisurePosition.Y + offset.Y);
            if (seat == person.Position && (closest != BenchSeats || i >= closest.Length || IsBenchSeat(seat)))
            {
                return null;
            }

            if (IsSeatable(seat) && (closest != BenchSeats || i >= closest.Length || IsBenchSeat(seat)) && !IsTakenByOthers(person, seat)
                && CanReach(person, seat))
            {
                return new Order(OrderKind.Move, seat);
            }
        }

        if (DoorstepFor(person) is { } doorstep)
        {
            return new Order(OrderKind.Move, doorstep);
        }

        // Com a roda cheia ou apertada entre construções, fica por perto em qualquer chão livre.
        if (person.Position.DistanceTo(LeisurePosition) <= LeisureRadius)
        {
            return null;
        }

        var width = (2 * LeisureRadius) + 1;
        return Enumerable.Range(0, width * width)
            .Select(i => new GridPosition(LeisurePosition.X + (i % width) - LeisureRadius, LeisurePosition.Y + (i / width) - LeisureRadius))
            .Where(IsOpenGround)
            .OrderBy(c => c.DistanceTo(LeisurePosition)).ThenBy(c => c.DistanceTo(person.Position))
            .Cast<GridPosition?>()
            .FirstOrDefault(c => CanReach(person, c!.Value)) is { } spot ? new Order(OrderKind.Move, spot) : null;
    }

    /// <summary>Cercados e obras podem fechar um lugar; sem isto, a pessoa insistiria nele parada.</summary>
    private bool CanReach(Person person, GridPosition cell) =>
        Pathfinder.Find(Map, person.Position, p => p == cell, IsTrail, IsAvoided) is not null;

    /// <summary>De 0, nada a fazer, a 100, estoque vazio; passa disso quando falta para o dia.</summary>
    private int UrgencyOf(Goal goal, bool isOnIt) => UrgencyOf(goal, isOnIt, _priorities[goal]);

    private int UrgencyOf(Goal goal, bool isOnIt, PriorityLevel level)
    {
        if (level == PriorityLevel.Stopped)
        {
            return 0;
        }

        if (goal == Goal.Works)
        {
            return _craftJobs.Count > 0 || _buildings.Exists(b => b.IsUnderWork) ? 100
                : HasWorkbench && _tools.Exists(t => IsAtHand(t) && NeedsMending(t) && CanPayMending(t) == CommandResult.Ok) ? 60
                : _buildings.Exists(b => IsLeaking(b) && CanPayRepair(b)) ? 90 : _buildings.Exists(b => NeedsRepair(b) && CanPayRepair(b)) ? 50 : 0;
        }

        if (goal == Goal.Animals)
        {
            // O trato é todo dia e vem antes de pegar ou abater.
            var tasks = IsLivestockKnown ? LivestockTasks() : [];
            return tasks.Exists(t => t.Kind == OrderKind.Tend) ? 100 : tasks.Count > 0 ? 50 : 0;
        }

        if (goal == Goal.Fields)
        {
            // Cada trabalho da lavoura tem a sua estação e não espera.
            return FieldRoom > 0 ? 100 : 0;
        }

        if (goal == Goal.Cleaning)
        {
            return _litter.Count == 0 ? 0 : IsVillageDirty ? 100 : 50;
        }

        // Só vale começar quando falta uma parte razoável; quem já começou vai até completar. No outono, com as
        // peles e com o que se guarda para uma obra, qualquer falta conta.
        var (stock, target) = (ProgressOf(goal), TargetOf(goal, level));
        var startsBelow = isOnIt || goal == Goal.Hides || Season == Season.Autumn || ReservedOf(ResourceOf(goal)) > 0 ? target : target * Rules.Settlement.RefillBelowPercent / 100;
        return stock >= startsBelow ? 0 : (100 * (target - stock) / target) + (IsShort(goal) ? 150 : 0);
    }

    private bool IsShort(Goal goal) => goal switch
    {
        Goal.Water => TenthsOfDaysLeft(NeedKind.Water) < 10,
        Goal.Food => TenthsOfDaysLeft(NeedKind.Food) < 10,
        Goal.Wood => AreWolvesKnown && _stock[ResourceKind.Wood] < WoodForTonight,
        _ => false,
    };

    private ChoiceReason ReasonFor(Person person, Goal goal) =>
        IsShort(goal) ? ChoiceReason.Shortage
        : person.Trade?.Goal == goal ? ChoiceReason.OwnTrade
        : Distrusts(person) && _priorities.Values.Any(p => p is PriorityLevel.High or PriorityLevel.Low) ? ChoiceReason.OwnWill
        : _priorities[goal] == PriorityLevel.High ? ChoiceReason.PlayerPriority
        : goal == Goal.Works ? ChoiceReason.WorkToFinish
        : goal == Goal.Animals ? ChoiceReason.AnimalsWaiting
        : goal == Goal.Fields ? ChoiceReason.FieldWaiting
        : goal == Goal.Cleaning ? ChoiceReason.LitterWaiting
        : Season == Season.Autumn && goal is Goal.Food or Goal.Wood or Goal.Hides ? ChoiceReason.Winter
        : ChoiceReason.BelowTarget;

    /// <summary>O jeito mais rápido de a pessoa atender à meta: colher, pescar ou caçar, por exemplo.</summary>
    private (Assignment Assignment, int Distance)? BestWay(Person person, Goal goal)
    {
        (Assignment Assignment, int Distance)? best = null;
        var fastest = double.MaxValue;
        foreach (var assignment in WaysTo(goal).Where(a => IsAvailable(a) && !IsSparedFrom(person, a)))
        {
            var way = assignment switch
            {
                Assignment.Build => (0, 0d),
                Assignment.Hunt => HuntingCost(person, goal),
                Assignment.Tend => FindLivestockTask(person) is { } task && PlaceOf(task) is { } place ? (place.DistanceTo(person.Position), 0d) : null,
                Assignment.Farm => FieldFor(person) is { } field ? (field.Position.DistanceTo(person.Position), 0d) : null,
                Assignment.Clean => LitterFor(person) is { } litter ? (litter.Cell.DistanceTo(person.Position), 0d) : null,
                Assignment.Food => GatheringCost(person, NodeKind.BerryBush),
                Assignment.Fish => GatheringCost(person, NodeKind.FishSpot),
                Assignment.Wood => GatheringCost(person, NodeKind.Tree),
                Assignment.Stone => GatheringCost(person, NodeKind.Boulder),
                _ => GatheringCost(person, NodeKind.FreshWater),
            };
            if (way is not { } found)
            {
                continue;
            }

            // Trocar de fonte só vale a pena por uma boa diferença.
            var minutes = assignment == person.Assignment ? found.Item2 * 0.75 : found.Item2;
            if (minutes < fastest)
            {
                (best, fastest) = ((assignment, found.Item1), minutes);
            }
        }

        return best;
    }

    private static Assignment[] WaysTo(Goal goal) => goal switch
    {
        Goal.Water => [Assignment.Water],
        Goal.Food => [Assignment.Food, Assignment.Fish, Assignment.Hunt],
        Goal.Wood => [Assignment.Wood],
        Goal.Stone => [Assignment.Stone],
        Goal.Hides => [Assignment.Hunt],
        Goal.Animals => [Assignment.Tend],
        Goal.Fields => [Assignment.Farm],
        Goal.Cleaning => [Assignment.Clean],
        _ => [Assignment.Build],
    };

    /// <summary>Quanto se supõe andar até achar uma fonte que ninguém viu.</summary>
    private const int UnseenDistance = 20;

    /// <summary>Distância total, em células, e minutos por unidade, com a ferramenta que está livre.</summary>
    private (int Distance, double Minutes)? GatheringCost(Person person, NodeKind kind)
    {
        var rule = Rules.Nodes[kind];
        var power = _tools
            .Where(t => (t.HolderId is null || t.HolderId == person.Id) && Rules.Tools[t.Kind].Node == kind)
            .Select(t => Rules.Tools[t.Kind].Power)
            .DefaultIfEmpty(rule.RequiresTool ? 0 : 1)
            .Max();
        var sources = _nodes.Where(n => n.Kind == kind && WouldGather(n) && HasRoomFor(person, n));
        if (power > 0 && CanScout(person, SearchFor(kind)))
        {
            return (UnseenDistance, UnseenDistance * 2 * Rules.MinutesPerStraightStep);
        }

        return power == 0 || sources.MinBy(n => MinutesAt(person, n, power)) is not { } best ? null
            : (WalkTo(person, best), MinutesAt(person, best, power));
    }

    private (int Distance, double Minutes)? HuntingCost(Person person, Goal goal)
    {
        if (FindPrey(person) is not { } animal)
        {
            return CanScout(person, Assignment.Hunt) && _animals.Exists(a => FreeWeapon(person, a.Kind) is not null)
                ? (UnseenDistance, UnseenDistance * 2 * Rules.MinutesPerStraightStep) : null;
        }

        var rule = Rules.Animals[animal.Kind];
        var power = Rules.Tools[FreeWeapon(person, animal.Kind)!.Kind].Power;
        var distance = animal.Position.DistanceTo(person.Position) + animal.Position.DistanceTo(StorageNear(animal.Position));
        var minutes = (rule.CatchMinutes * 100.0 / (rule.CatchPercent * power)) + (distance * Rules.MinutesPerStraightStep);
        return (distance, minutes / Math.Max(1, goal == Goal.Hides ? rule.Hides : rule.Meat));
    }

    /// <summary>Avisa antes de a água ou a comida acabarem, com a causa que o jogador pode resolver.</summary>
    private IEnumerable<Alert> ShortageWarnings()
    {
        foreach (var (need, goal) in new[] { (NeedKind.Water, Goal.Water), (NeedKind.Food, Goal.Food) })
        {
            var left = TenthsOfDaysLeft(need);
            if (_stock[ResourceFor(need)] == 0 || left >= Rules.Settlement.WarnBelowTenthsOfDay)
            {
                continue;
            }

            var cause = _priorities[goal] == PriorityLevel.Stopped ? ShortageCause.Stopped
                : WorkersOn(goal) > 0 ? ShortageCause.BeingSolved
                : !_people.Exists(p => p.IsAlive && !p.IsFounder && CanWork(p) && BestWay(p, goal) is not null) ? ShortageCause.NoSource
                : ShortageCause.NoWorkers;
            yield return new Alert(AlertKind.RunningOut, Need: need, Resource: ResourceFor(need), Amount: left, Cause: cause);
        }
    }
}
