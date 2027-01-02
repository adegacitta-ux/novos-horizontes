using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Humor e relações. Cada causa tem um peso, e o estresse caminha até a soma delas, para o jogador poder ver de
/// onde ele vem. O humor de quem lidera e o das crianças só aparece: não muda rendimento, folga, confiança nem ordem.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Causa mais leve do que isto não explica sozinha um estresse alto.</summary>
    private const int HeavyCause = 1000;
    private const int AffinityRoll = 2300;
    private const int BondCheckHour = 12;
    private const int MinutesBetweenAffinity = 10;

    private readonly BondBook _bonds = new();

    /// <summary>Se o humor já entrou na partida.</summary>
    public bool IsMoodKnown { get; private set; }

    public IReadOnlyList<Bond> Bonds => _bonds;

    /// <summary>Onde o grupo passa o tempo livre: a roda de conversa ou, antes dela, a fogueira.</summary>
    public GridPosition LeisurePosition => LeisureCircle?.Position ?? Camp;

    private Building? LeisureCircle => _buildings.Find(b => b is { Kind: BuildingKind.Benches, IsComplete: true });

    public MoodLevel MoodOf(Person person) =>
        person.Stress >= Rules.Mood.StressedFrom ? MoodLevel.Stressed
        : person.Stress >= Rules.Mood.TenseFrom ? MoodLevel.Tense
        : person.Stress >= Rules.Mood.CalmFrom ? MoodLevel.Calm
        : MoodLevel.Content;

    /// <summary>Quem tem humor: os moradores, depois que ele entra na partida.</summary>
    public bool HasMood(Person person) => IsMoodKnown && person is { IsAlive: true, IsFounder: false, IsVisitor: false } && CanWork(person);

    /// <summary>
    /// De quem se vê o humor: os moradores, quem lidera e as crianças que já falam. Regra de trabalho, confiança ou
    /// partida usa <see cref="HasMood"/>; o que só se mostra usa esta.
    /// </summary>
    public bool ShowsMood(Person person) => HasMood(person)
        || (IsMoodKnown && person is { IsAlive: true, IsVisitor: false } && (CanWork(person) || AgeOf(person) >= Rules.Mood.ShowsFromAge));

    /// <summary>O que pesa no humor agora, do que mais piora ao que mais alivia.</summary>
    public IReadOnlyList<MoodFactor> MoodFactorsOf(Person person) => MoodFactorsOf(person, HoardingHouse());

    /// <summary>A casa de quem lidera, se ela junta moedas demais; é a mesma resposta para a vila inteira.</summary>
    private House? HoardingHouse() => IsLeaderHoarding ? HouseOf(Founder) : null;

    private IReadOnlyList<MoodFactor> MoodFactorsOf(Person person, House? hoarding)
    {
        var rule = Rules.Mood;
        var factors = new List<MoodFactor>();
        var isChild = !CanWork(person);
        var isDirty = IsVillageDirty;
        var leisureGap = (GameRules.Full / 2) - person.Leisure;
        Add(leisureGap >= 0 ? MoodCause.Overwork : MoodCause.Rested, (int)((long)leisureGap * (leisureGap >= 0
            ? rule.Weights[MoodCause.Overwork] : -rule.Weights[MoodCause.Rested]) / (GameRules.Full / 2)));
        AddIf(MoodCause.Thirst, IsNeedActive(NeedKind.Water) && person.GetNeed(NeedKind.Water).Value < rule.NeedBelow);
        AddIf(MoodCause.Hunger, IsNeedActive(NeedKind.Food) && person.GetNeed(NeedKind.Food).Value < rule.NeedBelow);
        AddIf(MoodCause.Cold, IsNeedActive(NeedKind.Shelter) && person.GetNeed(NeedKind.Shelter).Value < rule.NeedBelow);
        AddIf(MoodCause.Homeless, TentOf(person) is not { IsComplete: true });
        AddIf(MoodCause.Hurt, person.Health < GameRules.Full / 2);
        AddIf(MoodCause.Rationing, IsRationing);
        AddIf(MoodCause.Winter, Season == Season.Winter);
        AddIf(MoodCause.LeakyTent, TentOf(person) is { } tent && IsLeaking(tent));
        AddIf(MoodCause.ColdHearth, IsHomeDark(person));
        AddIf(MoodCause.WornClothes, CoatOf(person) is { } coat && NeedsMending(coat));
        Add(MoodCause.CozyHome, rule.Weights[MoodCause.CozyHome] * (TentOf(person) is { } home ? home.Comfort + (int)home.Stage : 0));
        AddIf(MoodCause.OwnTrade, person.Trade is not null);
        AddIf(MoodCause.GoodMeal, person.MealDay > 0 && Time.Day - person.MealDay <= 1);
        AddIf(MoodCause.LeaderHoards, hoarding is not null && !hoarding.Members.Contains(person));
        AddIf(MoodCause.Unpaid, EmployeeRecordOf(person) is { UnpaidDays: > 0 });
        if (_businesses.FindLast(b => b is { ClosedDay: not null, End: not BusinessEnd.OwnerLeft } && b.OwnerId == person.Id) is { ClosedDay: { } closedDay })
        {
            Add(MoodCause.LostBusiness, Fading(rule.Weights[MoodCause.LostBusiness], DawnOf(closedDay)));
        }

        AddIf(MoodCause.AlwaysBadWork, person.Resents is not null);
        AddIf(MoodCause.DirtyVillage, isDirty);
        AddIf(MoodCause.SafeNight, HasWatchedLately && person.Id != _watcherId);
        AddIf(MoodCause.SameFood, IsVarietyKnown && RecentFoods.Count == 1);
        AddIf(MoodCause.VariedFood, IsVarietyKnown && RecentFoods.Count >= Rules.Upkeep.VariedFrom);
        AddMemory(MoodCause.CastawaysRefused, DilemmaChoice.Refuse);
        AddMemory(MoodCause.CastawaysHelped, DilemmaChoice.Welcome);
        AddMemory(MoodCause.CastawaysHelped, DilemmaChoice.GiveFood);
        AddMemory(MoodCause.AteWell, DilemmaChoice.EatWell);
        AddIf(MoodCause.Pushed, WorkRhythm == DilemmaChoice.PushHarder);
        AddIf(MoodCause.RestKept, WorkRhythm == DilemmaChoice.KeepRest);
        AddIf(MoodCause.ForestLost, ForestPolicy == DilemmaChoice.CutForest);
        if (LastFeast is { } feast)
        {
            Add(MoodCause.Feast, Fading(rule.Weights[MoodCause.Feast], feast.Minute));
        }

        if (person.PunishedAt is { } punishedAt)
        {
            Add(MoodCause.Punished, Fading(rule.Weights[MoodCause.Punished], punishedAt));
        }

        // A última palavra dada é a que pesa, e pesa em dobro para quem fez o pedido.
        if (_promises.FindLast(p => p.State is PromiseState.Kept or PromiseState.Broken) is { } settled)
        {
            var cause = settled.State == PromiseState.Kept ? MoodCause.WordKept : MoodCause.WordBroken;
            Add(cause, Fading(rule.Weights[cause] * (settled.PersonId == person.Id ? 2 : 1), settled.Minute));
        }

        if (person.LeaderView is { Level: not AcceptanceLevel.Accepts } view)
        {
            var cause = view.Level == AcceptanceLevel.Supports ? MoodCause.NewLeaderLiked : MoodCause.NewLeaderDoubted;
            Add(cause, Fading(rule.Weights[cause], DawnOf(_terms[^1].FromDay)));
        }

        var friends = 0;
        foreach (var other in _people.Where(p => p != person))
        {
            var kind = BondBetween(person, other)?.Kind ?? BondKind.None;
            if (other.DiedAt is { } diedAt)
            {
                // Uma vida que chegou ao fim dói menos do que uma morte que podia ser evitada.
                var weight = rule.Weights[MoodCause.Grief] * (kind is BondKind.Friends or BondKind.Couple ? 2 : 1)
                    * (isChild && kind is not (BondKind.Friends or BondKind.Couple) && Lineage.AreKin(person.Id, other.Id) ? 2 : 1)
                    * (other is { DeathCause: null, FatalWork: null } ? Rules.Succession.OldAgeGriefPercent : 100) / 100;
                Add(MoodCause.Grief, Fading(weight, diedAt), other.Id);
            }
            else if (kind != BondKind.None && (kind != BondKind.Friends || ++friends <= rule.FriendsThatCount))
            {
                var cause = kind switch
                {
                    BondKind.Friends => MoodCause.Friend,
                    BondKind.Couple => MoodCause.Partner,
                    _ => MoodCause.Rival,
                };
                Add(cause, rule.Weights[cause], other.Id);
            }
        }

        foreach (var gone in _departed.Where(p => p.DepartedAt is not null))
        {
            if (BondBetween(person, gone)?.Kind is BondKind.Friends or BondKind.Couple)
            {
                Add(MoodCause.Missing, Fading(rule.Weights[MoodCause.Missing], gone.DepartedAt!.Value), gone.Id);
            }
        }

        return [.. factors.OrderByDescending(f => f.Amount)];

        void Add(MoodCause cause, int amount, int? personId = null)
        {
            if (amount != 0 && WeighsOn(person, cause, isChild))
            {
                factors.Add(new MoodFactor(cause, amount, personId));
            }
        }

        void AddIf(MoodCause cause, bool isTrue) => Add(cause, isTrue ? rule.Weights[cause] : 0);

        void AddMemory(MoodCause cause, DilemmaChoice choice)
        {
            if (_decisions.FindLast(d => d.Choice == choice) is { } decision)
            {
                Add(cause, Fading(rule.Weights[cause], decision.Minute));
            }
        }
    }

    /// <summary>Criança não sente o que é de trabalho ou de governo; quem lidera não reclama das próprias ordens.</summary>
    private static bool WeighsOn(Person person, MoodCause cause, bool isChild) => cause switch
    {
        MoodCause.Overwork or MoodCause.Rested or MoodCause.Pushed or MoodCause.RestKept or MoodCause.ForestLost or MoodCause.AlwaysBadWork => !isChild && !person.IsFounder,
        MoodCause.LeaderHoards or MoodCause.Unpaid or MoodCause.LostBusiness or MoodCause.OwnTrade or MoodCause.WordKept or MoodCause.WordBroken
            or MoodCause.CastawaysRefused or MoodCause.CastawaysHelped or MoodCause.NewLeaderLiked or MoodCause.NewLeaderDoubted => !isChild,
        _ => true,
    };

    public Bond? BondBetween(Person one, Person other) => _bonds.Between(one.Id, other.Id);

    /// <summary>As relações de alguém com quem está vivo e aqui, da mais próxima à mais distante.</summary>
    public IReadOnlyList<Bond> BondsOf(Person person) =>
    [
        .. _bonds
            .Where(b => b.Has(person.Id) && b.Kind != BondKind.None && _people.Concat(_visitors).Any(p => p.Id == b.Other(person.Id) && p.IsAlive))
            .OrderByDescending(b => b.Affinity),
    ];

    /// <summary>Uma lembrança perde força dia após dia até sumir.</summary>
    private int Fading(int weight, long since)
    {
        var left = (Rules.Mood.MemoryDays * (long)GameTime.MinutesPerDay) - (Time.TotalMinutes - since);
        return left <= 0 ? 0 : (int)(weight * left / (Rules.Mood.MemoryDays * (long)GameTime.MinutesPerDay));
    }

    private int MoodWorkPercent(Person person) => HasMood(person) ? Rules.Mood.WorkPercent[MoodOf(person)] : 100;

    private void UpdateMood()
    {
        if (!IsMoodKnown && IsSettlement && Time.Day >= Rules.Mood.StartDay && Time.Hour >= Rules.NightEndHour)
        {
            // Entra calado: o que as pessoas sentem aparece nelas, e o primeiro fato de verdade vira aviso.
            IsMoodKnown = true;
        }

        if (!IsNight && Time.TotalMinutes % MinutesBetweenAffinity == 0)
        {
            UpdateAffinity();
        }

        if (Time.Minute == 0)
        {
            UpdateGrievances();
        }

        if (!IsMoodKnown)
        {
            return;
        }

        if (Time.Hour == BondCheckHour && Time.Minute == 0)
        {
            FormBond();
        }

        var hoarding = HoardingHouse();
        foreach (var person in _people.Where(ShowsMood))
        {
            if (HasMood(person))
            {
                UpdateLeisure(person);
            }

            var target = Math.Clamp(Rules.Mood.BaseStress + MoodFactorsOf(person, hoarding).Sum(f => f.Amount), 0, GameRules.Full);
            var change = Rules.Mood.ChangePerMinute;
            person.Stress += Math.Clamp(target - person.Stress, -change, change);
            if (Time.Minute == 0 || person.Feeling is null)
            {
                UpdateFeeling(person);
            }
        }
    }

    private void UpdateLeisure(Person person)
    {
        var change = 0;
        if (person.Order?.Kind == OrderKind.Pastime)
        {
            change = IsUnwinding(person) ? Rules.Pastimes.Leisure : 0;
        }
        else if (IsAtLeisure(person))
        {
            // A fogueira distrai só até certo ponto; a roda de conversa vai além.
            change = LeisureCircle is not null ? Rules.Mood.LeisureByCircle
                : Math.Clamp(Rules.Mood.LeisureByFireUntil - person.Leisure, 0, Rules.Mood.LeisureByFire);
        }
        else if (!IsNight && person.Order is { Kind: not (OrderKind.Move or OrderKind.Rest) })
        {
            change = -Rules.Mood.LeisureLossWorking;
        }

        person.Leisure = Math.Clamp(person.Leisure + change, 0, GameRules.Full);
        if (person.IsTakingTimeOff)
        {
            person.IsTakingTimeOff = IsFeasting || (!IsNight && person.Leisure < (LeisureCircle is null ? Math.Min(Rules.Mood.LeisureByFireUntil, Rules.Mood.TimeOffUntil) : Rules.Mood.TimeOffUntil));
            return;
        }

        // Quem está muito estressado para mais cedo, mesmo quando falta alguma coisa.
        var isStressed = MoodOf(person) == MoodLevel.Stressed;
        if (IsNight || person.Leisure >= (isStressed ? Rules.Mood.StressedTimeOffBelow : Rules.Mood.TimeOffBelow)
            || (!isStressed && Enum.GetValues<Goal>().Any(IsShort)))
        {
            return;
        }

        person.IsTakingTimeOff = true;
        person.Assignment = Assignment.None;
        person.Choice = null;
        if (person.Order is { Kind: not OrderKind.Rest, ForHome: false })
        {
            person.SetOrder(null);
        }

        if (isStressed)
        {
            Report(new GameEvent(EventKind.PersonBrokeDown, Time.TotalMinutes, person.Id));
        }
    }

    /// <summary>Se a pessoa está parada na roda, sem trabalho.</summary>
    public bool IsAtLeisure(Person person) => IsByTheFire(person)
        || ((IsNight ? IsUpLate(person) : IsSettlement || IsEvening) && IsSettledNear(person, LeisurePosition, LeisureRadius)) || IsAtOwnDoor(person);

    /// <summary>Quem fica perto se conhece melhor, e mais depressa no lazer. O gênio dos dois decide para que lado.</summary>
    private void UpdateAffinity()
    {
        var present = _people.Concat(_visitors.Where(v => !IsAboard(v))).ToList();
        for (var i = 0; i < present.Count; i++)
        {
            for (var j = i + 1; j < present.Count; j++)
            {
                var (one, other) = (present[i], present[j]);
                if (!one.IsAlive || !other.IsAlive || one.Position.DistanceTo(other.Position) > Rules.Mood.TogetherWithin)
                {
                    continue;
                }

                var isStrained = (HasMood(one) && MoodOf(one) == MoodLevel.Stressed)
                    || (HasMood(other) && MoodOf(other) == MoodLevel.Stressed);
                var step = IsUnwinding(one) && IsUnwinding(other) ? Rules.Mood.AffinityAtLeisure : Rules.Mood.AffinityNearby;
                var index = _bonds.IndexOf(one.Id, other.Id);
                if (index < 0)
                {
                    _bonds.Add(new Bond(one.Id, other.Id, 0));
                    index = _bonds.Count - 1;
                }

                var bond = _bonds[index];
                var gain = isStrained ? -step : Math.Clamp(Temperament(one, other) - bond.Affinity, -step, step);
                _bonds[index] = bond with { Affinity = Math.Clamp(bond.Affinity + gain, -GameRules.Full, GameRules.Full) };
            }
        }
    }

    /// <summary>Afinidade a que dois gênios chegam com o tempo, sempre igual na mesma partida.</summary>
    private int Temperament(Person one, Person other) => Roll(
        Math.Min(one.Id, other.Id), AffinityRoll + Math.Max(one.Id, other.Id), 100) switch
    {
        var roll when roll < Rules.Mood.ClashPercent => -Rules.Mood.CoupleFrom,
        var roll when roll < 100 - Rules.Mood.GetAlongPercent => Rules.Mood.BondFrom / 2,
        _ => GameRules.Full,
    };

    /// <summary>Uma relação muda por dia, no máximo, para cada novidade poder ser notada.</summary>
    private void FormBond()
    {
        for (var i = 0; i < _bonds.Count; i++)
        {
            var bond = _bonds[i];
            var kind = NextKind(bond);
            if (kind == bond.Kind)
            {
                continue;
            }

            // Quem volta a se falar perdoou: a mágoa sai com a rivalidade.
            _bonds[i] = bond with { Kind = kind, Grievance = kind == BondKind.Rivals ? bond.Grievance : null };
            if (kind != BondKind.None)
            {
                Report(new GameEvent(
                    EventKind.BondFormed, Time.TotalMinutes, bond.FirstId, Bond: kind, OtherId: bond.SecondId, Grievance: _bonds[i].Grievance));
                if (kind == BondKind.Couple)
                {
                    PlanWedding(bond.FirstId, bond.SecondId);
                }
                return;
            }
        }
    }

    private BondKind NextKind(Bond bond)
    {
        if (FindPerson(bond.FirstId) is not { IsAlive: true, DepartedAt: null } one
            || FindPerson(bond.SecondId) is not { IsAlive: true, DepartedAt: null } other)
        {
            return bond.Kind;
        }

        var from = Rules.Mood.BondFrom;
        return bond.Kind switch
        {
            BondKind.None when bond.Affinity >= from => BondKind.Friends,
            // Sem um fato entre os dois, quem não combina só se evita.
            BondKind.None when bond.Affinity <= -from && bond.Grievance is not null => BondKind.Rivals,
            BondKind.Friends when bond.Affinity >= Rules.Mood.CoupleFrom && CanPair(one) && CanPair(other)
                && !IsTooFarInAge(one, other) && !Lineage.AreKin(one.Id, other.Id) => BondKind.Couple,
            BondKind.Friends when bond.Affinity < from / 2 => BondKind.None,
            BondKind.Rivals when bond.Affinity > -from / 2 => BondKind.None,
            _ => bond.Kind,
        };
    }

    /// <summary>Quem lidera só se casa por escolha do jogador.</summary>
    private bool CanPair(Person person) =>
        person is { IsFounder: false, IsVisitor: false } && AgeOf(person) >= Rules.Mood.AdultAge && !IsPaired(person);

    /// <summary>Amigos gostam de trabalhar juntos; rivais se evitam, a não ser quando falta para o dia.</summary>
    private int CompanyPercent(Person person, Goal goal)
    {
        var percent = 100;
        foreach (var other in _people.Where(p => p != person && p.IsAlive && p.Choice?.Goal == goal))
        {
            percent = BondBetween(person, other)?.Kind switch
            {
                BondKind.Friends or BondKind.Couple => percent * Rules.Mood.FriendWorkPercent / 100,
                BondKind.Rivals when !IsShort(goal) => percent * Rules.Mood.RivalWorkPercent / 100,
                _ => percent,
            };
        }

        return percent;
    }

    /// <summary>Se a pessoa está parada, o rival que ocupa um trabalho em que ainda cabia mais alguém.</summary>
    public Person? RivalAvoidedBy(Person person) => !IsSettlement || person.Choice is not null
        ? null
        : _people.Find(p => p != person && p.IsAlive && p.Choice is { } choice
            && BondBetween(person, p)?.Kind == BondKind.Rivals && CompanyPercent(person, choice.Goal) == 0
            && UrgencyOf(choice.Goal, isOnIt: false) > 0
            && !HasEnoughHands(choice.Goal, _people.Count(o => o.IsAlive && o.Choice?.Goal == choice.Goal)));

    /// <summary>Se o que mais pesa em alguém é a perda recente de uma pessoa querida, antes mesmo de o estresse subir.</summary>
    public bool IsMourning(Person person) => ShowsMood(person) && MainWorry(person) == MoodCause.Grief;

    private MoodCause? MainWorry(Person person) =>
        MoodFactorsOf(person).FirstOrDefault(f => f.Amount >= HeavyCause)?.Cause;

    private IEnumerable<Alert> MoodWarnings() => _people
        .Where(p => HasMood(p) && (p.WantsToLeave || MoodOf(p) == MoodLevel.Stressed))
        .Select(p => new Alert(
            p.WantsToLeave ? AlertKind.PersonLeaving
                : p.UnhappyMinutes >= Rules.Visits.WarnAfterMinutes ? AlertKind.PersonMayLeave
                : AlertKind.PersonStressed,
            p.Id, Mood: MainWorry(p)));
}
