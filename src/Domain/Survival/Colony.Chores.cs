using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O serviço ruim. A vila suja o chão todo dia, a pedra pesa e os bichos pedem alguém acordado à noite. Quem faz isso muito mais
/// do que os outros se queixa; quem lidera escolhe se a vila deixa assim, faz rodízio ou recompensa.
/// </summary>
public sealed partial class Colony
{
    private const int LitterRoll = 12700;

    /// <summary>A que distância do fogo a sujeira ainda é de todos.</summary>
    private const int LitterReach = 3;

    /// <summary>Horas entre uma leva de sujeira e outra, de dia.</summary>
    private const int LitterHours = 4;

    private readonly List<Litter> _litter = [];
    private int? _choresDay;
    private int _choreNewsDay;
    private int? _choreNewsId;

    /// <summary>O dia em que começou a última noite de vigia, e quem vigiou.</summary>
    private int _watchDay;
    private int? _watcherId;

    /// <summary>Se os lobos já foram espantados na noite de agora.</summary>
    private int _shoutDay;

    /// <summary>Se o serviço ruim já pesa em quem o faz.</summary>
    public bool AreChoresKnown => _choresDay is not null;

    public ChoreShare ChoreShare { get; private set; }

    /// <summary>Se a vila deixa alguém de vigia à noite.</summary>
    public bool KeepsWatch { get; private set; } = true;

    public IReadOnlyList<Litter> Litter => _litter;

    /// <summary>Se há sujeira bastante para incomodar todo mundo.</summary>
    public bool IsVillageDirty => AreChoresKnown && _litter.Count * 10 >= LivingCount * Rules.Chores.DirtyPerTen;

    /// <summary>Quem está de vigia agora; nulo de dia, sem fogo ou se a vila dispensou o vigia.</summary>
    public Person? Watcher => IsNight && _watchDay == LastNight && KeepsWatch && IsFireLit
        && _people.Find(p => p.Id == _watcherId && p.IsAlive) is { } person && !ShouldStayHome(person) ? person : null;

    public CommandResult ShareChores(ChoreShare share) => ChangeChores(() => ChoreShare = share);

    public CommandResult KeepWatch(bool keeps) => ChangeChores(() => KeepsWatch = keeps);

    /// <summary>Quantos minutos de serviço ruim ainda pesam na pessoa.</summary>
    public int ChoreMinutesOf(Person person) => person.Chores.Values.Sum();

    /// <summary>O serviço ruim que mais pesa na pessoa; nulo para quem não fez nenhum.</summary>
    public ChoreKind? WorstChoreOf(Person person) => person.Chores.Count == 0 ? null : person.Chores.MaxBy(c => c.Value).Key;

    /// <summary>Se a pessoa dorme de dia porque passou a noite de vigia.</summary>
    public bool IsSleepingAfterWatch(Person person) => person.Id == _watcherId && !IsNight && Time.Day == _watchDay + 1 && Time.Hour < Rules.Chores.SleepUntilHour;

    /// <summary>Se houve vigia na noite de agora ou na que passou.</summary>
    private bool HasWatchedLately => _watcherId is not null && _watchDay == LastNight;

    private CommandResult ChangeChores(Action change)
    {
        if (IsOver)
        {
            return CommandResult.GameOver;
        }

        if (!AreChoresKnown)
        {
            return CommandResult.NotAvailableYet;
        }

        change();
        return CommandResult.Ok;
    }

    private void UpdateChores()
    {
        if (Time.Minute != 0)
        {
            return;
        }

        if (_choresDay is null)
        {
            if (!IsRiskKnown || Time.Day < Rules.Chores.StartDay || Time.Hour != Rules.NightEndHour || LivingCount < Rules.Chores.MinPeople)
            {
                return;
            }

            _choresDay = Time.Day;
            Report(new GameEvent(EventKind.ChoresLearned, Time.TotalMinutes));
        }

        if (Time.Hour == Rules.NightEndHour)
        {
            RewardChores();
            ReviewChores();
        }
        else if (Time.Hour == Rules.NightStartHour)
        {
            ChooseWatcher();
        }

        if (!IsNight && (Time.Hour - Rules.NightEndHour) % LitterHours == 0)
        {
            DropLitter((Time.Hour - Rules.NightEndHour) / LitterHours);
        }
    }

    /// <summary>A sujeira do dia aparece aos poucos, onde há gente: em volta do fogo e na frente das casas.</summary>
    /// <param name="part">Qual das partes do dia começa agora, a partir de zero.</param>
    private void DropLitter(int part)
    {
        // O que ficou debaixo de uma obra nova sai com ela.
        _litter.RemoveAll(l => BuildingAt(l.Cell) is not null);
        var places = Map.Positions().Where(c => c.DistanceTo(Camp) <= LitterReach)
            .Concat(_buildings.Where(IsLivedIn).SelectMany(b => Before(b.Position)))
            .Distinct()
            .Where(c => !IsBehindWalls(c) && Pathfinder.IsWalkable(Map, c) && c != Camp && BuildingAt(c) is null && NodeAt(c) is null && !_litter.Exists(l => l.Cell == c))
            .ToList();
        var parts = (Rules.NightStartHour - Rules.NightEndHour + LitterHours - 1) / LitterHours;
        var today = (LivingCount + Rules.Chores.PeoplePerLitter - 1) / Rules.Chores.PeoplePerLitter;
        var count = Math.Min((today * (part + 1) / parts) - (today * part / parts), LivingCount - _litter.Count);
        for (var i = 0; count > 0 && places.Count > 0; i++)
        {
            var index = Roll(Time.Day, LitterRoll + (part * 100) + i, places.Count);
            if (Pathfinder.Find(Map, Camp, c => c == places[index]) is not null)
            {
                _litter.Add(new Litter(places[index]));
                count--;
            }

            places.RemoveAt(index);
        }
    }

    /// <summary>Se o lugar é um vão atrás de alguma construção, onde ninguém veria a sujeira.</summary>
    private bool IsBehindWalls(GridPosition cell)
    {
        for (var i = 1; i < 9; i++)
        {
            if (BuildingAt(new GridPosition(cell.X + (i % 3), cell.Y + (i / 3))) is not null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>O chão da frente, para o lado das portas.</summary>
    private static GridPosition[] Before(GridPosition cell) => [new(cell.X + 1, cell.Y), new(cell.X, cell.Y + 1), new(cell.X + 1, cell.Y + 1)];

    /// <summary>Os que podem dividir o serviço ruim: adultos com saúde, menos quem lidera.</summary>
    private bool SharesChores(Person person) => person is { IsAlive: true, IsFounder: false, IsVisitor: false, Wound: null }
        && Life.StageOf(AgeOf(person)) == LifeStage.Adult && !IsNearBirth(person);

    /// <summary>No rodízio, se a pessoa já fez a parte dela e é a vez de outra.</summary>
    private bool HasDoneTurn(Person person, Goal goal) => AreChoresKnown && ChoreShare == ChoreShare.Turns && ChoreOf(person, goal) is not null
        && _priorities[goal] != PriorityLevel.High
        && (!SharesChores(person) || ChoreMinutesOf(person) - LeastChores() >= Rules.Chores.TurnMinutes);

    private int LeastChores() => _people.Where(SharesChores).Select(ChoreMinutesOf).DefaultIfEmpty(0).Min();

    /// <summary>O serviço ruim que há nesta meta para a pessoa. Quem vive da pedra tem nela um ofício, e não um castigo.</summary>
    private static ChoreKind? ChoreOf(Person person, Goal goal) => goal switch
    {
        Goal.Cleaning => ChoreKind.Cleaning,
        Goal.Stone when person.Trade?.Goal != Goal.Stone => ChoreKind.Stone,
        _ => null,
    };

    /// <summary>Um minuto de serviço, se for do que ninguém gosta.</summary>
    private void CountChore(Person person)
    {
        if (!AreChoresKnown || person.IsFounder)
        {
            return;
        }

        var chore = person.Order?.Kind == OrderKind.Clean ? ChoreKind.Cleaning : CraftNowOf(person) is { } goal ? ChoreOf(person, goal) : null;
        if (chore is { } kind)
        {
            AddChore(person, kind, 1);
        }
    }

    private static void AddChore(Person person, ChoreKind kind, int minutes)
    {
        person.Chores[kind] = person.Chores.GetValueOrDefault(kind) + minutes;
        person.ChoresToday += minutes;
    }

    /// <summary>A porção a mais sai só quando a comida do dia seguinte está garantida.</summary>
    private void RewardChores()
    {
        if (ChoreShare != ChoreShare.Reward)
        {
            return;
        }

        foreach (var person in _people.Where(p => p.IsAlive && p.ChoresToday >= Rules.Chores.RewardFrom && EveningShortage != Goal.Food && _stock[ResourceKind.Food] >= Rules.Chores.RewardFood))
        {
            TakeFromStock(ResourceKind.Food, Rules.Chores.RewardFood, StockFlow.Consumed);
            var food = person.GetNeed(NeedKind.Food);
            person.Needs[NeedKind.Food] = new Need(Math.Min(GameRules.Full, food.Value + (Rules.Needs[NeedKind.Food].RestoredPerUnit * Rules.Chores.RewardFood)), 0);
            person.RewardedDay = Time.Day;
        }
    }

    /// <summary>De manhã, cada um compara o que fez com o que os outros fizeram.</summary>
    private void ReviewChores()
    {
        var sharers = _people.Where(SharesChores).ToList();
        var total = sharers.Sum(ChoreMinutesOf);
        foreach (var person in _people)
        {
            var mine = ChoreMinutesOf(person);
            var others = sharers.Count(p => p != person);
            var isTooMuch = person.IsAlive && HasMood(person) && others > 0 && mine >= Rules.Chores.ResentFrom
                && (long)mine * 100 * others >= (long)Rules.Chores.ResentPercent * (total - (sharers.Contains(person) ? mine : 0));
            var isRewarded = ChoreShare == ChoreShare.Reward && person.RewardedDay == Time.Day;
            person.Resents = isTooMuch && !isRewarded ? person.Resents ?? WorstChoreOf(person) : null;
        }

        // Quem mais fez fala por todos. A mesma pessoa só volta ao histórico muito depois; a ficha e o painel mostram a queixa o tempo todo.
        if (_people.Where(p => p.Resents is not null).MaxBy(ChoreMinutesOf) is { } loudest && Time.Day - _choreNewsDay >= (loudest.Id == _choreNewsId ? Rules.Chores.DaysBeforeRepeat : Rules.Chores.DaysBetweenNews))
        {
            (_choreNewsDay, _choreNewsId) = (Time.Day, loudest.Id);
            Report(new GameEvent(EventKind.ChoreComplaint, Time.TotalMinutes, loudest.Id, Chore: loudest.Resents, Amount: _people.Count(p => p.Resents is not null)));
        }

        foreach (var person in _people)
        {
            person.ChoresToday = 0;
            foreach (var kind in person.Chores.Keys.ToList())
            {
                person.Chores[kind] = person.Chores[kind] * Rules.Chores.KeptPercent / 100;
                if (person.Chores[kind] == 0)
                {
                    person.Chores.Remove(kind);
                }
            }
        }
    }

    /// <summary>Um adulto com casa e com fôlego. No rodízio, quem menos fez; nos outros casos, quem mais aguenta, que acaba sendo sempre o mesmo.</summary>
    private void ChooseWatcher()
    {
        if (!KeepsWatch || !AreWolvesKnown || !IsFireLit)
        {
            return;
        }

        var able = _people.Where(p => SharesChores(p) && TentOf(p) is { IsComplete: true } && !ShouldStayHome(p) && p.Health >= Rules.Risk.UnwellBelow);
        var chosen = ChoreShare == ChoreShare.Turns
            ? able.OrderBy(ChoreMinutesOf).ThenBy(p => p.Id).FirstOrDefault()
            : able.OrderByDescending(p => SkillPercent(p, SkillKind.Strength)).ThenBy(p => p.Id).FirstOrDefault();
        if (chosen is not null)
        {
            (_watcherId, _watchDay) = (chosen.Id, Time.Day);
            AddChore(chosen, ChoreKind.Watch, Rules.Chores.WatchMinutes);
        }
    }

    /// <summary>O lugar do vigia, junto do fogo; nulo para quem já está nele.</summary>
    private Order? ChooseWatchPlace(Person person) => person.Position.DistanceTo(Camp) <= 1 ? null : new Order(OrderKind.Move, FiresideFor(person));

    /// <summary>O grito do vigia manda embora o lobo que chegou perto dos bichos.</summary>
    private bool IsScaredByWatch(Animal wolf, Building pen)
    {
        if (Watcher is not { } watcher || watcher.Position.DistanceTo(Camp) > 1 || DistanceTo(pen, wolf.Position) > 2 || DistanceTo(pen, Camp) > Rules.Chores.WatchReach)
        {
            return false;
        }

        wolf.IsLeaving = true;
        wolf.IsStalking = false;
        if (_shoutDay != LastNight)
        {
            _shoutDay = LastNight;
            Report(new GameEvent(EventKind.WatchDroveWolves, Time.TotalMinutes, watcher.Id, Building: pen.Kind));
        }

        return true;
    }

    /// <summary>O monte mais perto de que ninguém cuida.</summary>
    private Litter? LitterFor(Person person) => Nearest(
        person, _litter.Where(l => !_people.Exists(p => p != person && p.IsAlive && p.Order is { Kind: OrderKind.Clean } order && order.Cell == l.Cell)), l => l.Cell);

    private Order? ChooseCleaning(Person person)
    {
        if (person.Cargo is { } cargo)
        {
            if (_stock[cargo.Resource] < StorageCapacity)
            {
                return new Order(OrderKind.Deposit);
            }

            person.Cargo = null;
        }

        return LitterFor(person) is { } litter ? new Order(OrderKind.Clean, litter.Cell) : null;
    }

    private bool Clean(Person person, Order order)
    {
        var index = _litter.FindIndex(l => l.Cell == order.Cell);
        if (index < 0)
        {
            return false;
        }

        var travel = TravelTo(person, _litter[index].Cell, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (!TryWork(person, Rules.Chores.CleaningEffort))
        {
            return true;
        }

        var litter = _litter[index] with { Work = _litter[index].Work + WorkIn(person, SkillKind.Strength, 1) };
        if (litter.Work < Rules.Chores.LitterMinutes)
        {
            _litter[index] = litter;
            return true;
        }

        _litter.RemoveAt(index);
        return false;
    }

    private IEnumerable<Alert> ChoreWarnings()
    {
        if (IsVillageDirty)
        {
            yield return new Alert(AlertKind.VillageDirty, Amount: _litter.Count, Cause: _priorities[Goal.Cleaning] == PriorityLevel.Stopped ? ShortageCause.Stopped
                : WorkersOn(Goal.Cleaning) > 0 ? ShortageCause.BeingSolved : ShortageCause.NoWorkers);
        }
    }
}
