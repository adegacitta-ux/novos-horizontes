using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A noite mais fria: aperta em todo inverno, com aviso na véspera. Na primeira, a vila conta roupas, lenha e gente
/// fraca, e só escolhe se faltar mesmo alguma coisa.
/// </summary>
public sealed partial class Colony
{
    /// <summary>A noite mais fria do primeiro inverno; nula antes dela e em partidas que já tinham passado dela.</summary>
    public ColdNight? ColdNight { get; private set; }

    /// <summary>Se a vila acabou de contar o que tem e espera quem lidera. Sem resposta até amanhecer, cada um fica com o que tem.</summary>
    public bool IsColdNightDue { get; private set; }

    /// <summary>Se é a noite mais fria do inverno, do anoitecer ao amanhecer.</summary>
    public bool IsColdestNight => IsNight && IsColdNightDay(Time.Hour >= Rules.NightStartHour ? Time.Day : Time.Day - 1);

    /// <summary>A menor temperatura das próximas doze horas, em décimos de °C.</summary>
    public int LowestTemperatureAhead => Enumerable.Range(0, 13).Min(h => TemperatureAt(Time.TotalMinutes + (h * MinutesPerHour)));

    /// <summary>Se a vila pôs lenha a mais, e o fogo está alto até amanhecer.</summary>
    public bool IsFireHigh => ColdNight is { EndedAt: null, Choice: ColdNightChoice.HighFire } && IsFireLit;

    /// <summary>O que dá para fazer agora; vazio quando não falta nada.</summary>
    public IReadOnlyList<ColdNightChoice> ColdNightOptions
    {
        get
        {
            if (!IsColdNightDue || ColdNight is not { } night)
            {
                return [];
            }

            if (night.IsFoodShort && _stock[ResourceKind.Food] > 0 && _people.Count(p => p.IsAlive) > 1)
            {
                return [ColdNightChoice.FeedTheWeak, ColdNightChoice.FeedTheAble, ColdNightChoice.AsWeAre];
            }

            var options = new List<ColdNightChoice>();
            if (CoatReceiver(null) is not null)
            {
                if (CoatGiver is not null)
                {
                    options.Add(ColdNightChoice.GiftedCoat);
                }

                if (OwnsCoat(Founder))
                {
                    options.Add(ColdNightChoice.LeaderCoat);
                }

                if (IsFireLit && _stock[ResourceKind.Wood] >= Rules.ColdNight.HighFireWood)
                {
                    options.Add(ColdNightChoice.HighFire);
                }
            }

            return options.Count == 0 ? [] : [.. options, ColdNightChoice.AsWeAre];
        }
    }

    /// <summary>Quem cederia a roupa: quem costuma ver se os outros estão bem ou, na falta, quem está mais forte.</summary>
    public Person? CoatGiver => _people
        .Where(p => p.IsAlive && !p.IsFounder && OwnsCoat(p))
        .OrderByDescending(p => p.Habit == GestureKind.Tents).ThenByDescending(p => p.Health).ThenBy(p => p.Id)
        .FirstOrDefault();

    /// <summary>Quem mais precisa de roupa, sem contar quem a cederia.</summary>
    public Person? CoatReceiver(Person? giver) => FromFrailest(_people.Where(p => p.IsAlive && p != giver && !HasCoat(p))).FirstOrDefault();

    /// <summary>Responde à noite mais fria. Sem nada a escolher, a resposta é seguir com o que há.</summary>
    public CommandResult FaceColdNight(ColdNightChoice choice)
    {
        if (!IsColdNightDue || ColdNight is not { } night
            || (choice != ColdNightChoice.AsWeAre && !ColdNightOptions.Contains(choice)))
        {
            return CommandResult.InvalidTarget;
        }

        var hadChoice = ColdNightOptions.Count > 0;
        IsColdNightDue = false;
        ColdNight = night with { Choice = hadChoice ? choice : null };
        switch (choice)
        {
            case ColdNightChoice.FeedTheWeak or ColdNightChoice.FeedTheAble:
                FeedHalf(choice);

                // Com a comida na cabeça de quem lidera, quem cuida dos outros não espera alguém pedir a roupa.
                LendCoat(CoatGiver);
                break;
            case ColdNightChoice.GiftedCoat:
                LendCoat(CoatGiver);
                break;
            case ColdNightChoice.LeaderCoat:
                LendCoat(Founder);
                break;
            case ColdNightChoice.HighFire:
                TakeFromStock(ResourceKind.Wood, Rules.ColdNight.HighFireWood, StockFlow.Campfire);
                break;
        }

        return CommandResult.Ok;
    }

    private bool IsColdNightDay(int day) =>
        day >= 1 && SeasonOf(day) == Season.Winter && (day - 1) % Rules.DaysPerSeason == Rules.ColdNight.DayOfWinter - 1;

    private bool OwnsCoat(Person person) => _tools.Exists(t => t.HolderId == person.Id && Rules.Tools[t.Kind].IsClothing);

    /// <summary>Do mais fraco para o mais forte: crianças antes, depois a saúde e o calor que resta.</summary>
    private IOrderedEnumerable<Person> FromFrailest(IEnumerable<Person> people) => people
        .OrderBy(CanWork).ThenBy(p => p.Health).ThenBy(p => p.GetNeed(NeedKind.Shelter).Value).ThenBy(p => p.Id);

    private void UpdateColdNight()
    {
        if (Time is { Minute: 0 } && Time.Hour == Rules.ColdNight.WarningHour && IsColdNightDay(Time.Day + 1))
        {
            Report(new GameEvent(EventKind.ColdNightNear, Time.TotalMinutes));
        }

        if (ColdNight is null && Time is { Minute: 0 } && Time.Hour == Rules.ColdNight.Hour && Time.Day <= Rules.DaysPerYear
            && IsColdNightDay(Time.Day) && Mission is not (MissionStage.Landing or MissionStage.Camping))
        {
            ColdNight = CountBeforeTheCold();
            IsColdNightDue = true;
        }

        if (ColdNight is not { EndedAt: null } night)
        {
            return;
        }

        var living = _people.Where(p => p.IsAlive).ToList();
        ColdNight = night with
        {
            Chilled = WithNew(night.Chilled, NeedKind.Shelter),
            Hungry = WithNew(night.Hungry, NeedKind.Food),
            FireOutAt = night.FireOutAt ?? (IsNight && !IsFireLit ? Time.TotalMinutes : null),
        };
        if (!IsNight)
        {
            IsColdNightDue = false;
            ReturnCoat();
            ColdNight = ColdNight with { EndedAt = Time.TotalMinutes };
            Report(new GameEvent(EventKind.ColdNightOver, Time.TotalMinutes));
        }

        IReadOnlyList<int> WithNew(IReadOnlyList<int> known, NeedKind need)
        {
            var added = living.Where(p => p.GetNeed(need).Value == 0 && !known.Contains(p.Id)).Select(p => p.Id).ToList();
            return added.Count == 0 ? known : [.. known, .. added];
        }
    }

    private ColdNight CountBeforeTheCold()
    {
        var living = _people.Where(p => p.IsAlive).ToList();
        var nightLeft = GameTime.MinutesPerDay - ((Time.Hour - Rules.NightEndHour) * MinutesPerHour);
        var untilMeal = GameTime.MinutesPerDay - ((Time.Hour - Rules.ColdNight.MealHour) * MinutesPerHour);
        var perDay = DailyConsumption(NeedKind.Food) * HungerPercent / 100;
        return new ColdNight(
            Time.TotalMinutes, _stock[ResourceKind.Wood],
            Math.Max(0, (int)Math.Ceiling((double)(nightLeft - FireFuel) / MinutesPerWoodIn(Season))),
            _stock[ResourceKind.Food], (int)Math.Ceiling(perDay * living.Count * untilMeal / GameTime.MinutesPerDay))
        {
            WithoutCoat = [.. living.Where(p => !HasCoat(p)).Select(p => p.Id)],
            Frail = [.. FromFrailest(living.Where(p => p.Health < Rules.ColdNight.FrailBelow || p.GetNeed(NeedKind.Food).Value < Rules.ColdNight.FrailBelow
                || p.GetNeed(NeedKind.Shelter).Value < Rules.ColdNight.FrailBelow)).Select(p => p.Id)],
        };
    }

    private void FeedHalf(ColdNightChoice choice)
    {
        var living = _people.Where(p => p.IsAlive).ToList();
        IEnumerable<Person> order = choice == ColdNightChoice.FeedTheWeak
            ? living.OrderBy(CanWork).ThenBy(p => p.Health + p.GetNeed(NeedKind.Food).Value).ThenBy(p => p.Id)
            : living.OrderByDescending(p => p.Assignment is Assignment.Food or Assignment.Fish or Assignment.Hunt)
                .ThenByDescending(p => p.Energy).ThenBy(p => p.Id);
        ColdNight = ColdNight! with { FedFirst = [.. order.Take((living.Count + 1) / 2).Select(p => p.Id)] };
    }

    /// <summary>Na escolha de quem come primeiro, os outros esperam a refeição do dia seguinte ou a comida voltar.</summary>
    private bool WaitsToEat(Person person) =>
        ColdNight is { FedFirst.Count: > 0 } night && !night.FedFirst.Contains(person.Id)
        && Time.TotalMinutes < night.Minute + GameTime.MinutesPerDay - ((Rules.ColdNight.Hour - Rules.ColdNight.MealHour) * MinutesPerHour)
        && _stock[ResourceKind.Food] < night.FoodNeeded;

    /// <summary>A roupa passa para quem está mais fraco só por esta noite.</summary>
    private void LendCoat(Person? giver)
    {
        if (giver is null || CoatReceiver(giver) is not { } receiver)
        {
            return;
        }

        _tools.First(t => t.HolderId == giver.Id && Rules.Tools[t.Kind].IsClothing).HolderId = receiver.Id;
        ColdNight = ColdNight! with { GiverId = giver.Id, ReceiverId = receiver.Id };
        BringCloser(giver, receiver, Rules.ColdNight.Gratitude);
    }

    /// <summary>Quem recebeu a roupa não esquece: a afinidade dos dois já começa mais perto de uma amizade.</summary>
    private void BringCloser(Person one, Person other, int affinity)
    {
        var index = _bonds.FindIndex(b => b.Has(one.Id) && b.Has(other.Id));
        if (index < 0)
        {
            _bonds.Add(new Bond(one.Id, other.Id, affinity));
        }
        else
        {
            _bonds[index] = _bonds[index] with { Affinity = Math.Min(_bonds[index].Affinity + affinity, GameRules.Full) };
        }
    }

    private void ReturnCoat()
    {
        if (ColdNight is { GiverId: { } giver, ReceiverId: { } receiver } && _people.Exists(p => p.Id == giver && p.IsAlive)
            && !_tools.Exists(t => t.HolderId == giver && Rules.Tools[t.Kind].IsClothing)
            && _tools.Find(t => t.HolderId == receiver && Rules.Tools[t.Kind].IsClothing) is { } coat)
        {
            coat.HolderId = giver;
        }
    }

    /// <summary>Quanto do frio de sempre passa pela barraca nesta noite.</summary>
    private int TentColdPercent => !IsColdestNight ? 100
        : Rules.ColdNight.ColdPercent
            * (IsFireHigh ? Rules.ColdNight.HighFireColdPercent : 100) / 100;
}
