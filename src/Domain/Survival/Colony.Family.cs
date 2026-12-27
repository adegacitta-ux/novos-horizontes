using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Idade, casamento do líder, filhos e morte por velhice.</summary>
public sealed partial class Colony
{
    private const int NameRoll = 7500;
    private const int PlayRoll = 7600;
    private const int PlayReach = 4;
    private const int MinutesPerGame = 120;
    private const int MinutesPerRun = 12;

    private LifeCourse? _life;
    private Offspring? _offspring;
    private Lineage? _lineage;

    private LifeCourse Life => _life ??= new LifeCourse(Rules.Succession, Seed);

    private Offspring Offspring => _offspring ??= new Offspring(Rules.Succession, Seed);

    private Lineage Lineage => _lineage ??= new Lineage(id => FindPerson(id)?.ParentIds ?? []);

    /// <summary>Se casar e ter filhos já faz parte da partida.</summary>
    public bool IsFamilyKnown => IsMoodKnown && Time.TotalMinutes >= DawnOf(Rules.Succession.StartDay);

    public int AgeOf(Person person) => Life.AgeOn(
        person.DiedAt is { } diedAt ? new GameTime(diedAt).Day : Time.Day, person.AgeFromDay);

    public LifeStage StageOf(Person person) => Life.StageOf(AgeOf(person));

    /// <summary>Se a pessoa está nos últimos dias de vida, pela idade.</summary>
    public bool IsFarewell(Person person) => person.IsAlive && Life.IsFarewell(person.Id, person.AgeFromDay, Time.Day);

    /// <summary>Dias até a morte por velhice; só faz sentido mostrar na despedida.</summary>
    public int DaysLeftOf(Person person) => Life.NaturalDeathDay(person.Id, person.AgeFromDay) - Time.Day;

    public IReadOnlyList<Person> ParentsOf(Person person) => [.. person.ParentIds.Select(FindPerson).OfType<Person>()];

    /// <summary>Os filhos, do mais velho ao mais novo, inclusive os que morreram ou partiram.</summary>
    public IReadOnlyList<Person> ChildrenOf(Person person) =>
        [.. Everyone.Where(p => p.ParentIds.Contains(person.Id)).OrderBy(p => p.AgeFromDay).ThenBy(p => p.Id)];

    /// <summary>Se quem lidera pode se casar com a pessoa e, se não, por quê.</summary>
    public CommandResult CanMarry(int personId)
    {
        if (!Founder.IsAlive)
        {
            return CommandResult.GameOver;
        }

        if (!IsFamilyKnown)
        {
            return CommandResult.NotAvailableYet;
        }

        if (_people.Find(p => p.Id == personId) is not { IsAlive: true, IsFounder: false } person)
        {
            return CommandResult.InvalidTarget;
        }

        return Lineage.AreKin(Founder.Id, person.Id) ? CommandResult.SameFamily
            : !IsAdult(person) || !IsAdult(Founder) || IsTooFarInAge(Founder, person) ? CommandResult.AgesDoNotMatch
            : IsPaired(Founder) || IsPaired(person) ? CommandResult.AlreadyPaired
            : BondBetween(Founder, person)?.Kind != BondKind.Friends ? CommandResult.NeedsFriendship
            : CommandResult.Ok;
    }

    public CommandResult Marry(int personId)
    {
        var result = CanMarry(personId);
        if (result == CommandResult.Ok)
        {
            var index = _bonds.FindIndex(b => b.Has(Founder.Id) && b.Has(personId));
            _bonds[index] = _bonds[index] with { Kind = BondKind.Couple };
            Report(new GameEvent(EventKind.BondFormed, Time.TotalMinutes, Founder.Id, Bond: BondKind.Couple, OtherId: personId));
        }

        return result;
    }

    /// <summary>O que impede o casal de ter um filho agora; nulo para quem não tem par.</summary>
    public BirthObstacle? BirthObstacleOf(Person person) =>
        IsFamilyKnown && person.IsAlive && PartnerOf(person) is { IsVisitor: false } partner
            ? Offspring.ObstacleFor(CoupleOf(person, partner), Time.Day)
            : null;

    private long DawnOf(int day) => ((day - 1L) * GameTime.MinutesPerDay) + (Rules.NightEndHour * 60);

    private bool IsAdult(Person person) => AgeOf(person) >= Rules.Succession.AdultFrom;

    /// <summary>Se já tem idade para ajudar.</summary>
    private bool CanWork(Person person) => StageOf(person) != LifeStage.Child;

    /// <summary>Se ainda é de colo: fica em casa o dia todo.</summary>
    public bool IsBaby(Person person) => AgeOf(person) < Rules.Succession.PlaysFrom;

    /// <summary>O dia de uma criança: brincar perto da fogueira ou ficar na roda, e em casa na chuva.</summary>
    private Order? ChoosePlay(Person person)
    {
        if ((IsBaby(person) || IsRaining) && TentOf(person) is { IsComplete: true } home)
        {
            return person.Position == home.Position ? null : new Order(OrderKind.Rest, TargetId: home.Id);
        }

        var turn = (int)((Time.TotalMinutes + (person.Id * 31)) / MinutesPerGame);
        if (Roll(turn, PlayRoll + person.Id, 3) == 0)
        {
            return ChooseLeisure(person);
        }

        // Cada brincadeira tem alguns pontos em volta da fogueira, por onde a criança corre.
        var step = (int)(Time.TotalMinutes / MinutesPerRun);
        var cell = new GridPosition(
            Camp.X + Roll(step, PlayRoll + 100 + person.Id, (2 * PlayReach) + 1) - PlayReach,
            Camp.Y + Roll(step, PlayRoll + 200 + person.Id, (2 * PlayReach) + 1) - PlayReach);
        return cell == person.Position || !IsFree(cell) || Pathfinder.Find(Map, person.Position, p => p == cell) is null
            ? null
            : new Order(OrderKind.Move, cell);
    }

    private bool IsTooFarInAge(Person one, Person other) =>
        Math.Abs(AgeOf(one) - AgeOf(other)) > Rules.Succession.MaxCoupleAgeGap;

    private bool IsPaired(Person person) => _bonds.Exists(b => b.Kind == BondKind.Couple && b.Has(person.Id)
        && _people.Exists(p => p.Id == b.Other(person.Id) && p.IsAlive));

    private CoupleStatus CoupleOf(Person one, Person other)
    {
        var children = Everyone.Where(p => p.ParentIds.Contains(one.Id) && p.ParentIds.Contains(other.Id)).ToList();
        var wedding = _chronicle.FindLast(e => e.Kind == ChronicleKind.Couple && e.Involves(one.Id) && e.Involves(other.Id));

        // A família de quem lidera sempre tem lugar para crescer.
        var limit = Rules.Succession.Births.MaxPeople + (one.IsFounder || other.IsFounder ? Rules.Succession.Births.MaxChildren : 0);
        return new CoupleStatus(
            one.Id, other.Id, AgeOf(one), AgeOf(other), wedding is null ? 0 : new GameTime(wedding.Minute).Day,
            children.Count, children.Count > 0 ? children.Max(c => c.BirthDay) : null,
            HasHome: TentOf(one) is { IsComplete: true } || TentOf(other) is { IsComplete: true },
            HasFood: !IsShort(Goal.Food), HasRoom: LivingCount < limit);
    }

    /// <summary>Uma vez por dia, ao amanhecer: aniversários, nascimentos e despedidas.</summary>
    private void UpdateFamilies()
    {
        if (Time.Minute != 0 || Time.Hour != Rules.NightEndHour)
        {
            return;
        }

        if (Time.TotalMinutes == DawnOf(Rules.Succession.StartDay) && IsMoodKnown)
        {
            Report(new GameEvent(EventKind.FamilyLearned, Time.TotalMinutes));
        }

        foreach (var person in _people.Where(p => p.IsAlive).ToList())
        {
            var daysLeft = DaysLeftOf(person);
            if (daysLeft <= 0)
            {
                Die(person, cause: null);
            }
            else if (daysLeft == Rules.Succession.FarewellDays)
            {
                Report(new GameEvent(EventKind.FarewellNear, Time.TotalMinutes, person.Id, Amount: daysLeft));
            }
            else if (person.ParentIds.Count > 0 && (Time.Day - person.AgeFromDay) % Rules.Succession.DaysPerYearOfLife == 0
                && (AgeOf(person) == Rules.Succession.YouthFrom || AgeOf(person) == Rules.Succession.AdultFrom))
            {
                Report(new GameEvent(EventKind.ChildGrew, Time.TotalMinutes, person.Id, Amount: AgeOf(person)));
            }
        }

        if (!IsFamilyKnown)
        {
            return;
        }

        foreach (var bond in _bonds.Where(b => b.Kind == BondKind.Couple).ToList())
        {
            if (_people.Find(p => p.Id == bond.FirstId) is { IsAlive: true } one
                && _people.Find(p => p.Id == bond.SecondId) is { IsAlive: true } other
                && Offspring.IsBornOn(CoupleOf(one, other), Time.Day))
            {
                GiveBirth(one, other);
            }
        }
    }

    private void GiveBirth(Person one, Person other)
    {
        var id = Everyone.Max(p => p.Id) + 1;
        var home = TentOf(one) is { IsComplete: true } own ? own : TentOf(other)!;
        var child = new Person(id, NameFor(id, _scenario?.ChildNames, "Criança"), Time.Day, false, home.Position)
        {
            Aptitudes = Offspring.AptitudesFor(id, one.Aptitudes, other.Aptitudes),
            ParentIds = [one.Id, other.Id],
        };
        _people.Add(child);
        Report(new GameEvent(EventKind.ChildBorn, Time.TotalMinutes, id, OtherId: one.Id));
    }

    /// <summary>Um nome que ninguém daqui usa; quando todos já passaram por aqui, volta o de quem morreu.</summary>
    private string NameFor(int personId, IReadOnlyList<string>? names, string fallback)
    {
        names ??= [];
        var taken = Everyone.Where(p => p.IsAlive).Select(p => p.Name).ToHashSet();
        var free = names.Where(n => Everyone.All(p => p.Name != n)).ToList();
        free = free.Count > 0 ? free : [.. names.Where(n => !taken.Contains(n))];
        return free.Count > 0 ? free[SeededRoll.Next(Seed, personId, NameRoll, free.Count)] : $"{fallback} {personId}";
    }

    /// <summary>
    /// Os filhos moram com os pais até terem casa própria. Um menor sem pais fica com quem lidera ou na primeira casa
    /// pronta: uma criança nunca fica sem teto enquanto o assentamento tiver um.
    /// </summary>
    private Building? HomeWithOthers(Person person)
    {
        var elders = ParentsOf(person).Where(p => p.IsAlive && _people.Contains(p));
        elders = person.IsFounder || IsAdult(person) ? elders : elders.Append(Founder);
        var home = elders.Select(OwnTentOf).FirstOrDefault(t => t is { IsComplete: true });
        return home is not null || IsAdult(person) ? home
            : _buildings.Find(b => b is { Kind: BuildingKind.Tent, IsComplete: true });
    }

    private Building? OwnTentOf(Person person) =>
        _buildings.Find(b => b.Kind == BuildingKind.Tent && b.Shelters(person.Id));

    /// <param name="cause">A necessidade que faltou; nulo na morte por velhice.</param>
    private void Die(Person person, NeedKind? cause)
    {
        person.DeathCause = cause;
        person.DiedAt = Time.TotalMinutes;
        person.SetOrder(null);
        LeaveEstate(person);
        HandBack(person);
        person.Cargo = null;
        person.StepTarget = null;
        person.IsTakingBreak = person.IsTakingTimeOff = false;
        person.Choice = null;
        person.Assignment = Assignment.None;
        DressPeople();
        Report(new GameEvent(EventKind.PersonDied, Time.TotalMinutes, person.Id, cause));
        ForgetPlacesOf(person);
    }
}
