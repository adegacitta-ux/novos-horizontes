using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>A história do assentamento, o que cada um lembra dela, quem o jogador acompanha e as metas longas.</summary>
public sealed partial class Colony
{
    private readonly List<ChronicleEntry> _chronicle = [];
    private readonly HashSet<int> _followed = [];

    /// <summary>Todos os fatos marcantes, do mais antigo ao mais novo. Nunca é cortada.</summary>
    public IReadOnlyList<ChronicleEntry> Chronicle => _chronicle;

    /// <summary>Pessoas que o jogador escolheu acompanhar.</summary>
    public IReadOnlyCollection<int> Followed => _followed;

    public bool IsFollowed(Person person) => _followed.Contains(person.Id);

    /// <summary>Passa a acompanhar a pessoa ou deixa de acompanhar.</summary>
    public CommandResult ToggleFollow(int personId)
    {
        if (FindPerson(personId) is null)
        {
            return CommandResult.InvalidTarget;
        }

        if (!_followed.Remove(personId))
        {
            _followed.Add(personId);
        }

        return CommandResult.Ok;
    }

    /// <summary>O par de alguém, se os dois estão vivos e aqui.</summary>
    public Person? PartnerOf(Person person)
    {
        Bond? closest = null;
        foreach (var bond in _bonds.Couples)
        {
            if (bond.Has(person.Id) && (closest is null || bond.Affinity > closest.Affinity) && IsAliveHere(bond.Other(person.Id)))
            {
                closest = bond;
            }
        }

        return closest is null ? null : FindPerson(closest.Other(person.Id));

        bool IsAliveHere(int id) => _people.Exists(p => p.Id == id && p.IsAlive) || _visitors.Exists(p => p.Id == id && p.IsAlive);
    }

    /// <summary>Os fatos da crônica em que a pessoa aparece.</summary>
    public IEnumerable<ChronicleEntry> StoryFactsOf(Person person) => _chronicle.Where(e => e.Involves(person.Id));

    public bool HasReached(MilestoneKind milestone) => _chronicle.Exists(e => e.Milestone == milestone);

    /// <summary>Se todas as metas longas foram alcançadas.</summary>
    public bool IsRooted => Enum.GetValues<MilestoneKind>().All(HasReached);

    /// <summary>
    /// O que a pessoa guarda, do mais forte ao mais fraco. O marcante nunca some; o resto perde força com os dias. Só
    /// conta o que ela viveu: ninguém lembra do que aconteceu antes de chegar.
    /// </summary>
    public IReadOnlyList<Memory> MemoriesOf(Person person)
    {
        var rule = Rules.Memory;
        var isOriginal = _scenario is null || person.Id <= _scenario.People.Count;
        var since = _chronicle.FindLast(e => e.Kind is ChronicleKind.Joined or ChronicleKind.Adopted && e.PersonId == person.Id)?.Minute
            ?? (isOriginal ? 0 : person.ParentIds.Count > 0 ? DawnOf(person.BirthDay) : long.MaxValue);
        return
        [
            .. _chronicle.Where(e => e.Minute >= since || e.Involves(person.Id)).Select(Remember).Where(m => m.Weight > 0)
                .OrderByDescending(m => m.Weight).ThenByDescending(m => m.Entry.Id).Take(rule.Capacity),
        ];

        Memory Remember(ChronicleEntry entry)
        {
            var weight = WeightFor(person, entry);
            var isLasting = weight >= rule.LastingFrom;
            var days = (int)((Time.TotalMinutes - entry.Minute) / GameTime.MinutesPerDay);
            return new Memory(entry, isLasting ? weight : weight - (days * rule.FadePerDay), isLasting);
        }
    }

    /// <summary>De 0 a 100, quanto o fato pesa para esta pessoa.</summary>
    private int WeightFor(Person person, ChronicleEntry entry)
    {
        var isMine = entry.Involves(person.Id);
        return entry.Kind switch
        {
            ChronicleKind.Died or ChronicleKind.Left when entry.PersonId is { } id && FindPerson(id) is { } lost =>
                BondBetween(person, lost)?.Kind switch
                {
                    BondKind.Couple => 100,
                    BondKind.Friends => 75,
                    _ => entry.Kind == ChronicleKind.Died ? 45 : 20,
                },
            ChronicleKind.Couple => isMine ? 95 : 0,
            ChronicleKind.Wedding => isMine ? 96 : 30,
            ChronicleKind.Adopted => isMine || (entry.PersonId is { } adopted && FindPerson(adopted)?.AdopterIds.Contains(person.Id) == true) ? 95 : 15,
            ChronicleKind.Born => entry.PersonId is { } child && FindPerson(child)?.ParentIds.Contains(person.Id) == true ? 95 : isMine ? 0 : 15,
            ChronicleKind.LeaderChanged => isMine ? 90 : 55,
            ChronicleKind.HeirNamed => isMine ? 85 : 25,
            ChronicleKind.Joined => isMine ? 80 : 0,
            ChronicleKind.TradeMastered => isMine ? 78 : 0,
            ChronicleKind.TradeStarted or ChronicleKind.TradeLearned => isMine ? 74 : 0,
            ChronicleKind.BusinessOpened => isMine ? 82 : 25,
            ChronicleKind.BusinessInherited or ChronicleKind.BusinessClosed => isMine ? 80 : 20,
            ChronicleKind.FirstSale => isMine ? 70 : 20,
            ChronicleKind.BankOpened => isMine ? 82 : 25,
            ChronicleKind.BankInherited or ChronicleKind.BankClosed => isMine ? 80 : 30,
            ChronicleKind.LoanLost => isMine ? 78 : 20,
            ChronicleKind.Theft => isMine ? 85 : 35,
            ChronicleKind.PromiseBroken => isMine ? 80 : 45,
            ChronicleKind.PromiseKept => isMine ? 72 : 35,
            ChronicleKind.PromiseRefused => isMine ? 40 : 0,
            ChronicleKind.Friends or ChronicleKind.Rivals => isMine ? 50 : 0,
            ChronicleKind.PlaceKnown => isMine ? 76 : 0,
            ChronicleKind.ChildShownPlace => isMine ? 73 : 0,
            ChronicleKind.WorkerHurt => isMine ? 80 : 25,
            ChronicleKind.StreetNamed => 42,
            ChronicleKind.PlaceForgotten => isMine ? 70 : 40,
            ChronicleKind.WishGranted => isMine ? 82 : 20,
            ChronicleKind.StoryTold => isMine ? 60 : 30,
            ChronicleKind.FirstHarvest => isMine ? 74 : 40,
            ChronicleKind.FirstSowing => isMine ? 60 : 0,
            ChronicleKind.CropLost => 30,
            ChronicleKind.Arrival => 75,
            ChronicleKind.Choice => 45,
            ChronicleKind.Feast => 40,
            ChronicleKind.SettlementFounded or ChronicleKind.WinterEndured => 35,
            _ => 0,
        };
    }

    /// <summary>Escolhe, dos acontecimentos, os que merecem ficar para sempre.</summary>
    private void Remember(GameEvent happened)
    {
        ChronicleKind? kind = happened.Kind switch
        {
            EventKind.PersonDied => ChronicleKind.Died,
            EventKind.SettlementFounded => ChronicleKind.SettlementFounded,
            EventKind.VisitorJoined => ChronicleKind.Joined,
            EventKind.ResidentLeft => ChronicleKind.Left,
            EventKind.BondFormed => happened.Bond switch
            {
                BondKind.Couple => ChronicleKind.Couple,
                BondKind.Friends => ChronicleKind.Friends,
                _ => ChronicleKind.Rivals,
            },
            EventKind.BuildingCompleted when happened.Building != BuildingKind.Tent
                && !_chronicle.Exists(e => e.Kind == ChronicleKind.FirstBuilding && e.Building == happened.Building) => ChronicleKind.FirstBuilding,
            EventKind.HomeRaised when happened.OtherId is not null || !_chronicle.Exists(e => e.Kind == ChronicleKind.HomeRaised && e.Stage == happened.Stage) => ChronicleKind.HomeRaised,
            EventKind.HomeShared => ChronicleKind.HomeShared,
            EventKind.StoryTold => ChronicleKind.StoryTold,
            EventKind.WishGranted => ChronicleKind.WishGranted,
            EventKind.DecisionMade => ChronicleKind.Choice,
            EventKind.SeasonStarted when happened.Season == Season.Spring && Time.Day > Rules.DaysPerSeason => ChronicleKind.WinterEndured,
            EventKind.AnimalPenned when !_chronicle.Exists(e => e.Animal == happened.Animal) => ChronicleKind.FirstTamed,
            EventKind.FoodStolen => ChronicleKind.Theft,
            EventKind.FeastHeld => ChronicleKind.Feast,
            EventKind.PromiseMade => ChronicleKind.PromiseMade,
            EventKind.PromiseKept => ChronicleKind.PromiseKept,
            EventKind.PromiseBroken => ChronicleKind.PromiseBroken,
            EventKind.PromiseRefused => ChronicleKind.PromiseRefused,
            EventKind.MilestoneReached => ChronicleKind.Milestone,
            EventKind.ChildBorn => ChronicleKind.Born,
            EventKind.ChildAdopted => ChronicleKind.Adopted,
            EventKind.WeddingHeld => ChronicleKind.Wedding,
            EventKind.ChildShownPlace => ChronicleKind.ChildShownPlace,
            EventKind.StreetNamed => ChronicleKind.StreetNamed,
            EventKind.HeirNamed => ChronicleKind.HeirNamed,
            EventKind.LeaderChanged => ChronicleKind.LeaderChanged,
            EventKind.FirstSale => ChronicleKind.FirstSale,
            EventKind.BusinessOpened => ChronicleKind.BusinessOpened,
            EventKind.BusinessInherited => ChronicleKind.BusinessInherited,
            EventKind.BusinessClosed => ChronicleKind.BusinessClosed,
            EventKind.BankOpened => ChronicleKind.BankOpened,
            EventKind.LoanLost => ChronicleKind.LoanLost,
            EventKind.BankInherited => ChronicleKind.BankInherited,
            EventKind.BankClosed => ChronicleKind.BankClosed,
            EventKind.PlaceLearned when happened.Amount > 0 => ChronicleKind.PlaceKnown,
            EventKind.PlaceForgotten => ChronicleKind.PlaceForgotten,
            EventKind.FieldSown when !_chronicle.Exists(e => e.Kind == ChronicleKind.FirstSowing) => ChronicleKind.FirstSowing,
            EventKind.HarvestDone when !_chronicle.Exists(e => e.Kind == ChronicleKind.FirstHarvest) => ChronicleKind.FirstHarvest,
            EventKind.CropLost => ChronicleKind.CropLost,
            EventKind.WorkerHurt when happened.Amount > 0 => ChronicleKind.WorkerHurt,
            EventKind.TradeStarted => ChronicleKind.TradeStarted,
            EventKind.TradeLearned => ChronicleKind.TradeLearned,
            EventKind.TradeImproved when happened.Amount == (int)TradeLevel.Master => ChronicleKind.TradeMastered,
            _ => null,
        };
        if (kind is { } fact)
        {
            Write(fact, happened.Minute, happened);
        }
    }

    private void Write(ChronicleKind kind, long minute, GameEvent? source = null) => _chronicle.Add(new ChronicleEntry(
        _chronicle.Count + 1, kind, minute, source?.PersonId, source?.OtherId,
        source?.Place ?? (source?.PersonId is { } id ? FindPerson(id)?.Position : Camp),
        source?.Building, source?.Animal, source?.Need, source?.Choice, source?.Promise, source?.Milestone, source?.Succession, source?.Goal, source?.BusinessId, source?.Stage, source?.BuildingId, source?.Grievance));

    private void UpdateMilestones()
    {
        if (!IsMoodKnown || Time.Minute != 0)
        {
            return;
        }

        foreach (var milestone in Enum.GetValues<MilestoneKind>().Where(m => !HasReached(m) && IsReached(m)))
        {
            Report(new GameEvent(EventKind.MilestoneReached, Time.TotalMinutes, Milestone: milestone));
            return;
        }
    }

    private bool IsReached(MilestoneKind milestone) => milestone switch
    {
        MilestoneKind.FirstWinter => Time.Day > Rules.DaysPerYear,
        MilestoneKind.FirstCouple => _bonds.Exists(b => b.Kind == BondKind.Couple),
        MilestoneKind.Herds => Rules.Livestock.Keys.All(k => _animals.Count(a => a.Kind == k && a.PenId is not null) >= BreedingPair),
        MilestoneKind.SafeNights => LitTorches >= Rules.Torches.SafeFrom,
        MilestoneKind.WordKept => _chronicle.Count(e => e.Kind == ChronicleKind.PromiseKept) >= 2,
        MilestoneKind.Trusted => IsTrustKnown && AverageTrust >= Rules.Trust.TrustsFrom,
        MilestoneKind.FullHouse => LivingCount >= Rules.Visits.MaxPeople,
        _ => false,
    };

    /// <summary>
    /// Saves anteriores à crônica recontam só o que ficou registrado: mortes, partidas, escolhas e o histórico recente.
    /// </summary>
    private void RebuildChronicle()
    {
        Write(ChronicleKind.Arrival, 0);
        foreach (var happened in _events.Where(e => e.Kind is not (EventKind.PersonDied or EventKind.ResidentLeft or EventKind.DecisionMade)))
        {
            Remember(happened);
        }

        foreach (var dead in _people.Where(p => p.DiedAt is not null))
        {
            Remember(new GameEvent(EventKind.PersonDied, dead.DiedAt!.Value, dead.Id, dead.DeathCause, Goal: dead.FatalWork));
        }

        foreach (var gone in _departed.Where(p => p.DepartedAt is not null && _bonds.Exists(b => b.Has(p.Id) && b.Kind != BondKind.None)))
        {
            Remember(new GameEvent(EventKind.ResidentLeft, gone.DepartedAt!.Value, gone.Id));
        }

        foreach (var decision in _decisions)
        {
            Remember(new GameEvent(EventKind.DecisionMade, decision.Minute, Choice: decision.Choice));
            if (decision.Choice == DilemmaChoice.Welcome && _scenario is not null)
            {
                foreach (var name in _scenario.Castaways.Select(c => c.Name))
                {
                    if (_people.Concat(_departed).FirstOrDefault(p => p.Name == name) is { } castaway)
                    {
                        Remember(new GameEvent(EventKind.VisitorJoined, decision.Minute, castaway.Id));
                    }
                }
            }
        }

        var inOrder = _chronicle.OrderBy(e => e.Minute).Select((e, i) => e with { Id = i + 1 }).ToList();
        _chronicle.Clear();
        _chronicle.AddRange(inOrder);
    }
}
