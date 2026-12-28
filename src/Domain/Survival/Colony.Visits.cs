using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Chegadas e partidas. Um barco de passagem traz visitantes, que conhecem o lugar por uns dias e decidem se
/// querem ficar; o jogador dá a palavra final. O mesmo barco leva os moradores que desistiram daqui.
/// </summary>
public sealed partial class Colony
{
    private const int VisitRoll = 5100;
    private const int MinutesPerLook = 90;

    private readonly List<Person> _visitors = [];
    private readonly List<Person> _departed = [];
    private int _nextBoatDay;

    /// <summary>Quem está aqui de passagem ou a caminho do barco. Não trabalha nem conta como morador.</summary>
    public IReadOnlyList<Person> Visitors => _visitors;

    /// <summary>Quem já foi embora; pode voltar em outra visita.</summary>
    public IReadOnlyList<Person> Departed => _departed;

    /// <summary>O barco de passagem, do momento em que é avistado até sumir no mar.</summary>
    public PassingBoat? Boat { get; private set; }

    /// <summary>Se esta é a primeira vez que alguém de fora desembarca aqui.</summary>
    public bool IsFirstVisit => _visitors.Count > 0 && _departed.Count == 0 && _visitors.TrueForAll(v => !v.IsBoarding)
        && !_people.Exists(p => IsFromOutside(p) && _scenario!.Visitors.Any(v => v.Name == p.Name));

    /// <summary>O visitante que espera a resposta do jogador ao pedido para ficar.</summary>
    public Person? Applicant => PendingDilemma == DilemmaKind.NewResident ? _visitors.Find(v => v.IsAskingToStay) : null;

    /// <summary>Onde o barco para e os visitantes dormem.</summary>
    public GridPosition Shore => _scenario?.Arrival.VisitorShore ?? Camp;

    private int LivingCount => _people.Count(p => p.IsAlive);

    /// <summary>Quem come e bebe do estoque: os moradores e os visitantes.</summary>
    private int MouthsToFeed => LivingCount + _visitors.Count;

    private IEnumerable<Person> Everyone => _people.Concat(_visitors).Concat(_departed);

    /// <summary>Qualquer pessoa que já passou por aqui.</summary>
    public Person? FindPerson(int id) => Everyone.FirstOrDefault(p => p.Id == id);

    /// <summary>Apresentação do visitante, escrita no cenário; nula para quem não tem.</summary>
    public string? StoryOf(Person person) => (IsFromOutside(person) ? _scenario : null)?.Visitors.FirstOrDefault(v => v.Name == person.Name)?.Story;

    /// <summary>Se o visitante está recolhido no barco, à noite ou na chuva.</summary>
    public bool IsAboard(Person person) =>
        person is { IsVisitor: true, StepTarget: null } && Boat is { LeftAt: null } && person.Position == Shore
        && (IsNight || IsRaining);

    /// <summary>O que pesa na vontade de ficar, do que mais atrai ao que mais afasta.</summary>
    public IReadOnlyList<VisitFactor> VisitFactorsOf(Person person)
    {
        var rule = Rules.Visits;
        var factors = new List<VisitFactor>();
        var foodDays = TenthsOfDaysLeft(NeedKind.Food);
        AddIf(VisitCause.PlentyOfFood, foodDays >= rule.PlentyOfFoodFrom);
        AddIf(VisitCause.LittleFood, foodDays < rule.LittleFoodBelow);
        var residents = _people.Where(HasMood).ToList();
        if (residents.Count > 0)
        {
            var stress = residents.Average(p => p.Stress);
            AddIf(VisitCause.HappyPeople, stress < rule.HappyBelow);
            AddIf(VisitCause.UnhappyPeople, stress >= Rules.Mood.TenseFrom);
        }

        // Só a melhor e a pior convivência contam, para o resultado caber em uma frase.
        var known = _people.Where(p => p.IsAlive).Select(p => (p.Id, Affinity: BondBetween(person, p)?.Affinity ?? 0)).ToList();
        var best = known.MaxBy(k => k.Affinity);
        var worst = known.MinBy(k => k.Affinity);
        AddIf(VisitCause.GoodCompany, best.Affinity >= rule.NoticesAffinity, best.Id);
        AddIf(VisitCause.BadCompany, worst.Affinity <= -rule.NoticesAffinity, worst.Id);
        AddIf(VisitCause.Circle, LeisureCircle is not null);
        AddIf(VisitCause.Homeless, _people.Exists(p => p.IsAlive && TentOf(p) is not { IsComplete: true }));
        AddIf(VisitCause.RecentDeath, _people.Exists(p => p.DiedAt is { } at && Fading(GameRules.Full, at) > 0));
        AddIf(VisitCause.CastawaysHelped, _decisions.Exists(d => d.Choice is DilemmaChoice.Welcome or DilemmaChoice.GiveFood));
        AddIf(VisitCause.CastawaysRefused, _decisions.Exists(d => d.Choice == DilemmaChoice.Refuse));
        AddIf(VisitCause.Crowded, LivingCount >= Rules.Growth.MaxPeople);
        AddIf(VisitCause.LeanWinter, LivingCount < Rules.Growth.MaxPeople && !HasRoomFor(LivingCount, rule.MaxPeople));
        AddIf(VisitCause.FewPeople, LivingCount <= rule.FewPeopleUpTo);
        var nature = Roll(person.Id, VisitRoll, 3);
        AddIf(VisitCause.WantsRoots, nature == 0);
        AddIf(VisitCause.LikesToTravel, nature == 1);
        return [.. factors.OrderByDescending(f => f.Amount)];

        void AddIf(VisitCause cause, bool isTrue, int? personId = null)
        {
            if (isTrue && rule.Weights[cause] != 0)
            {
                factors.Add(new VisitFactor(cause, rule.Weights[cause], personId));
            }
        }
    }

    /// <summary>Se o visitante, com o que viu até agora, quer morar aqui.</summary>
    public bool WouldStay(Person person) => VisitFactorsOf(person).Sum(f => f.Amount) >= Rules.Visits.StayFrom;

    private void UpdateVisits()
    {
        if (!IsMoodKnown || _scenario is null)
        {
            return;
        }

        UpdateUnhappiness();
        if (Boat is null)
        {
            SightBoat();
        }
        else if (Boat.LeftAt is { } leftAt)
        {
            if (Time.TotalMinutes >= leftAt + Rules.Visits.SailMinutes)
            {
                Boat = null;
            }
        }
        else if (Time.TotalMinutes == Boat.LandsAt)
        {
            Disembark();
        }
        else if (Time.TotalMinutes >= Boat.LandsAt + (Rules.Visits.StayDays * (long)GameTime.MinutesPerDay) && !IsNight)
        {
            EndVisit();
        }

        foreach (var visitor in _visitors.ToList())
        {
            UpdateNeeds(visitor);
            UpdateEnergy(visitor);
            ActAsVisitor(visitor);
        }
    }

    private void SightBoat()
    {
        var landing = Time.TotalMinutes + Rules.Visits.SailMinutes;
        var isTheHour = landing % GameTime.MinutesPerDay == Rules.Visits.ArrivalHour * 60;
        var hasReason = NextGuests().Count > 0 || _people.Exists(p => p.WantsToLeave);

        // No inverno o mar é bravo demais para os barcos.
        if (isTheHour && Time.Day >= Math.Max(_nextBoatDay, Rules.Visits.FirstDay) && Season != Season.Winter && hasReason)
        {
            Boat = new PassingBoat(landing);
            ChooseGreeter(PartyGuests((int)(landing / GameTime.MinutesPerDay) + 1));
            Report(new GameEvent(EventKind.BoatSighted, Time.TotalMinutes));
        }
    }

    /// <summary>
    /// Quem pode vir: primeiro os que nunca vieram, depois os que partiram há mais tempo. Sem nenhum deles, e com lugar
    /// para morar, chega um desconhecido: a ilha não fica sem gente nova nas gerações seguintes.
    /// </summary>
    private List<ScenarioPerson> NextGuests()
    {
        var guests = KnownGuests();
        if (guests.Count == 0 && HasRoomFor(LivingCount, Rules.Visits.MaxPeople) && _scenario!.TravelerNames.Count > 0)
        {
            var id = Everyone.Max(p => p.Id) + 1;
            var age = Rules.Visits.TravelerMinAge
                + Roll(id, VisitRoll + 3, Rules.Visits.TravelerMaxAge - Rules.Visits.TravelerMinAge + 1);
            var none = new Dictionary<SkillKind, int>();
            var isWoman = Roll(id, VisitRoll + 4, 2) == 0;
            guests.Add(new ScenarioPerson(NameFor(id, _scenario.TravelerNames.For(isWoman), "Viajante"), age)
            {
                IsWoman = isWoman,
                Aptitudes = Offspring.AptitudesFor(id, isWoman, none, none),
            });
        }

        return guests;
    }

    private List<ScenarioPerson> KnownGuests() =>
    [
        .. _scenario!.Visitors
            .Select(v => (Guest: v, LastSeen: Everyone.FirstOrDefault(p => p.Name == v.Name && IsFromOutside(p))))
            .Where(v => v.LastSeen is null || (v.LastSeen.DepartedAt is { } at && StageOf(v.LastSeen) != LifeStage.Elder
                && Time.TotalMinutes - at >= Rules.Visits.ReturnDays * (long)GameTime.MinutesPerDay))
            .OrderBy(v => v.LastSeen?.DepartedAt ?? 0)
            .Select(v => v.Guest),
    ];

    /// <summary>A comitiva deste barco, a mesma na escolha de quem recebe e no desembarque.</summary>
    private List<ScenarioPerson> PartyGuests(int landingDay) =>
        NextGuests().Take(1 + Roll(landingDay, VisitRoll + 1, Rules.Visits.MaxParty)).ToList();

    private void Disembark()
    {
        var party = PartyGuests(Time.Day);
        var ids = new List<int>();
        foreach (var guest in party)
        {
            Land(_departed.Find(p => p.Name == guest.Name && IsFromOutside(p)) ?? CreatePerson(guest, Shore));
        }

        if (BringOrphan() is { } orphan)
        {
            Land(orphan);
            Report(new GameEvent(EventKind.OrphanLanded, Time.TotalMinutes, orphan.Id));
        }

        Greeting = ids.Count > 0 && Greeting is { } greeting ? greeting with { ToMeet = ids } : null;
        Report(new GameEvent(
            EventKind.BoatLanded, Time.TotalMinutes, ids.Count > 0 ? ids[0] : null, OtherId: ids.Count > 1 ? ids[1] : null));

        void Land(Person person)
        {
            _departed.Remove(person);
            person.IsVisitor = true;
            person.DepartedAt = null;
            person.Position = Shore;

            // O que a pessoa fazia ao partir, como beber água, ficou para trás.
            (person.Refreshing, person.Gesture, person.IsTakingBreak) = (null, null, false);
            person.Health = person.Energy = GameRules.Full;
            foreach (var need in Enum.GetValues<NeedKind>())
            {
                person.Needs[need] = Need.Satisfied;
            }

            person.SetOrder(new Order(OrderKind.Move, Camp));
            _visitors.Add(person);
            ids.Add(person.Id);
        }
    }

    private Person CreatePerson(ScenarioPerson person, GridPosition position) => new(
        Everyone.Max(p => p.Id) + 1, person.Name, Life.BirthDayFor(person.Age, Time.Day), false, position)
    {
        Aptitudes = person.Aptitudes,
        IsWoman = person.IsWoman,
        Habit = person.Gesture,
    };

    /// <summary>Cada visitante decide na sua vez. Quando ninguém mais espera resposta, o barco se prepara para partir.</summary>
    private void EndVisit()
    {
        if (PendingDilemma is not null)
        {
            return;
        }

        if (_visitors.Find(v => !v.IsBoarding) is { } visitor)
        {
            if (!IsAdult(visitor))
            {
                if (!OfferChild(visitor))
                {
                    Report(new GameEvent(EventKind.OrphanLeft, Time.TotalMinutes, visitor.Id));
                    SendAboard(visitor);
                }
            }
            else if (WouldStay(visitor))
            {
                visitor.IsAskingToStay = true;
                PendingDilemma = DilemmaKind.NewResident;
            }
            else
            {
                Report(new GameEvent(
                    EventKind.VisitorLeft, Time.TotalMinutes, visitor.Id, Visit: VisitFactorsOf(visitor).LastOrDefault(f => f.Amount < 0)?.Cause));
                SendAboard(visitor);
            }

            return;
        }

        var leaving = _people.Where(p => p is { IsAlive: true, WantsToLeave: true }).ToList();
        foreach (var person in leaving)
        {
            // Quem seguiu o par neste mesmo barco já foi.
            if (!_people.Contains(person))
            {
                continue;
            }

            var partner = _people.Find(p => p != person && p.IsAlive && !p.IsFounder && BondBetween(person, p)?.Kind == BondKind.Couple);
            LeaveForGood(person, null);
            if (partner is not null && _people.Contains(partner))
            {
                LeaveForGood(partner, person.Id);
            }

            // Os filhos menores só ficam se alguém da casa ficar.
            foreach (var child in ChildrenOf(person).Where(c => c.IsAlive && _people.Contains(c) && !c.IsFounder && !IsAdult(c)
                && !GuardiansOf(c).Any(p => p.IsAlive && _people.Contains(p))).ToList())
            {
                LeaveForGood(child, person.Id);
            }
        }

        if (_visitors.Count == 0)
        {
            Boat = Boat! with { LeftAt = Time.TotalMinutes };
            _nextBoatDay = Time.Day + Rules.Visits.MinDaysBetween
                + Roll(Time.Day, VisitRoll + 2, Rules.Visits.MaxDaysBetween - Rules.Visits.MinDaysBetween + 1);
        }
    }

    private static void SendAboard(Person person)
    {
        person.IsBoarding = true;
        person.SetOrder(null);
    }

    private void LeaveForGood(Person person, int? followedId)
    {
        Report(new GameEvent(
            EventKind.ResidentLeft, Time.TotalMinutes, person.Id, OtherId: followedId, Mood: MainWorry(person)));
        HandBack(person);
        if (person.Cargo is { } cargo)
        {
            AddToStock(cargo.Resource, cargo.Amount, FlowFor(cargo.Source));
            AddToStock(ResourceKind.Hide, cargo.Hides, StockFlow.Butchered);
        }

        CloseAccount(person);
        person.Cargo = null;
        person.Choice = null;
        person.Assignment = Assignment.None;
        person.IsTakingBreak = person.IsTakingTimeOff = person.WantsToLeave = false;
        person.UnhappyMinutes = 0;
        person.Expecting = null;
        person.IsVisitor = true;
        SendAboard(person);
        _people.Remove(person);
        ForgetPlacesOf(person);
        _visitors.Add(person);
        DressPeople();
    }

    private void AnswerApplicant(Person visitor, bool isAccepted)
    {
        visitor.IsAskingToStay = false;
        if (!isAccepted)
        {
            _turnedAway.Add(Time.TotalMinutes);
            Report(new GameEvent(EventKind.VisitorDeclined, Time.TotalMinutes, visitor.Id));
            SendAboard(visitor);
            return;
        }

        Settle(visitor);
        BringCoins(visitor);
        ClaimEmptyTent(visitor);
        DressPeople();
        Report(new GameEvent(EventKind.VisitorJoined, Time.TotalMinutes, visitor.Id));
    }

    /// <summary>Quem estava de passagem passa a morar aqui.</summary>
    private void Settle(Person visitor)
    {
        visitor.IsVisitor = false;
        visitor.SetOrder(null);
        visitor.Stress = Person.DefaultStress;
        visitor.Leisure = Person.DefaultLeisure;
        _visitors.Remove(visitor);
        _people.Add(visitor);
    }

    /// <summary>Se veio de fora: quem nasceu aqui pode ter o nome de alguém do cenário, mas não a história dele.</summary>
    private static bool IsFromOutside(Person person) => person.ParentIds.Count == 0;

    /// <summary>A barraca de quem morreu ou partiu fica para o próximo que precisar.</summary>
    private bool ClaimEmptyTent(Person person)
    {
        var tent = _buildings.Find(b => b.Kind == BuildingKind.Tent && !_people.Exists(p => p.IsAlive && b.Shelters(p.Id)));
        if (tent is not null)
        {
            (tent.OwnerId, tent.PartnerId) = (person.Id, null);
        }

        return tent is not null;
    }

    /// <summary>
    /// Quem passa muito tempo no limite pensa em ir embora: primeiro avisa, depois espera o próximo barco. Se as
    /// coisas melhorarem antes de ele partir, a pessoa muda de ideia.
    /// </summary>
    private void UpdateUnhappiness()
    {
        var rule = Rules.Visits;
        foreach (var person in _people.Where(p => HasMood(p) && IsAdult(p)))
        {
            // Quem já decidiu não muda de ideia por um alívio passageiro, só quando volta a viver tranquilo.
            var before = person.UnhappyMinutes;
            var change = MoodOf(person) switch
            {
                MoodLevel.Stressed => 1,
                MoodLevel.Tense when person.WantsToLeave => 0,
                _ => -2,
            };
            person.UnhappyMinutes = Math.Clamp(before + change, 0, rule.LeaveAfterMinutes);
            if (before < rule.WarnAfterMinutes && person.UnhappyMinutes == rule.WarnAfterMinutes && !person.WantsToLeave)
            {
                Report(new GameEvent(EventKind.LeavingConsidered, Time.TotalMinutes, person.Id, Mood: MainWorry(person)));
            }
            else if (!person.WantsToLeave && person.UnhappyMinutes == rule.LeaveAfterMinutes)
            {
                person.WantsToLeave = true;
                _nextBoatDay = Math.Min(_nextBoatDay, Time.Day + 1);
                Report(new GameEvent(EventKind.LeavingDecided, Time.TotalMinutes, person.Id, Mood: MainWorry(person)));
            }
            else if (person.WantsToLeave && person.UnhappyMinutes < rule.WarnAfterMinutes)
            {
                person.WantsToLeave = false;
                Report(new GameEvent(EventKind.LeavingGivenUp, Time.TotalMinutes, person.Id));
            }
        }
    }

    private void ActAsVisitor(Person person)
    {
        if (FinishStep(person) is not { } leftover)
        {
            return;
        }

        if (person.Gesture is { } gesture)
        {
            person.Gesture = gesture.MinutesLeft > 1 ? gesture with { MinutesLeft = gesture.MinutesLeft - 1 } : null;
            return;
        }

        if (IsBeingGreeted(person) || IsAwaitingGreeting(person))
        {
            // Espera sem apagar a ordem de subir: concluída a recepção, todos sobem juntos.
            return;
        }

        if (person.IsBoarding || IsNight || IsRaining)
        {
            person.SetOrder(null);
            if (TravelTo(person, Shore, 0) != Travel.OnTheWay && person.IsBoarding)
            {
                person.IsBoarding = false;
                person.DepartedAt = Time.TotalMinutes;
                _visitors.Remove(person);
                _departed.Add(person);
                return;
            }
        }
        else
        {
            if (person.Order is null && (Time.TotalMinutes + (person.Id * 31)) % MinutesPerLook == 0)
            {
                person.SetOrder(ChooseWalk(person));
            }

            if (WantsToSeeBoard(person) is { } board && GoBeside(person, board.Place, () => RecogniseName(person, board.Place)))
            {
                return;
            }

            if (person.Order is { } order && !Execute(person, order))
            {
                person.SetOrder(null);
            }
        }

        KeepPace(person, leftover);
    }

    /// <summary>Visitantes conhecem o lugar: ora sentam na roda, ora olham de perto uma obra ou a água.</summary>
    private Order? ChooseWalk(Person person)
    {
        var sights = _buildings.Where(b => b.Kind != BuildingKind.Benches).Select(b => b.Position)
            .Concat(_nodes.Where(n => n.Kind == NodeKind.FreshWater && IsRevealed(n.Position)).Take(1).Select(n => n.Position)).ToList();
        var roll = Roll((int)(Time.TotalMinutes / MinutesPerLook), VisitRoll + 10 + person.Id, sights.Count * 2);
        if (roll >= sights.Count)
        {
            return ChooseLeisure(person);
        }

        var path = Pathfinder.Find(Map, person.Position, p => p.DistanceTo(sights[roll]) <= 1 && IsFree(p));
        return path is { Count: > 0 } ? new Order(OrderKind.Move, path[^1]) : null;
    }
}
