using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Promessas do fundador e a confiança de cada morador nele. Um pedido por vez, sempre sobre algo que falta de verdade.
/// </summary>
public sealed partial class Colony
{
    private readonly List<Promise> _promises = [];

    public IReadOnlyList<Promise> Promises => _promises;

    /// <summary>Se a confiança já entrou na partida.</summary>
    public bool IsTrustKnown => IsMoodKnown
        && Time.TotalMinutes >= ((Rules.Trust.StartDay - 1L) * GameTime.MinutesPerDay) + (Rules.NightEndHour * 60);

    /// <summary>O pedido que espera resposta.</summary>
    public Promise? Request => _promises.LastOrDefault() is { State: PromiseState.Asked } asked ? asked : null;

    /// <summary>A promessa que o fundador ainda deve cumprir.</summary>
    public Promise? OpenPromise => _promises.LastOrDefault() is { State: PromiseState.Open } open ? open : null;

    public int AverageTrust => _people.Where(HasMood).Select(p => p.Trust).DefaultIfEmpty(Person.DefaultTrust).Sum() / Math.Max(1, _people.Count(HasMood));

    public bool Distrusts(Person person) => IsTrustKnown && HasMood(person) && person.Trust <= Rules.Trust.DistrustsBelow;

    public bool Trusts(Person person) => IsTrustKnown && HasMood(person) && person.Trust >= Rules.Trust.TrustsFrom;

    /// <summary>Quanto falta e quanto há do que foi prometido.</summary>
    public int ProgressOf(Promise promise) => promise.Kind switch
    {
        PromiseKind.FoodStore => _stock[ResourceKind.Food],
        PromiseKind.Repairs => promise.Target - Math.Min(promise.Target, _buildings.Count(NeedsRepair)),
        PromiseKind.Coats => _people.Count(p => p.IsAlive && HasCoat(p)),
        PromiseKind.Circle => LeisureCircle is null ? 0 : 1,
        PromiseKind.Torches => ExposedPens == 0 ? 1 : 0,
        _ => _chronicle.Exists(e => e.Kind == ChronicleKind.Feast && e.Minute >= promise.Minute) ? 1 : 0,
    };

    /// <summary>Cercados com bichos fora de qualquer luz.</summary>
    public int ExposedPens => _buildings.Count(b => b.IsComplete && AnimalsIn(b).Any() && !IsLitAtNight(b.Position));

    public int FeastCost => Rules.Trust.FeastFoodPerPerson * LivingCount;

    public CommandResult CanHoldFeast() =>
        IsOver ? CommandResult.GameOver
        : !IsTrustKnown ? CommandResult.NotAvailableYet
        : LeisureCircle is null ? CommandResult.NeedsCircle
        : IsNight ? CommandResult.TooLate
        : Time.Day < NextFeastDay ? CommandResult.EnoughAlready
        : _stock[ResourceKind.Food] < FeastCost ? CommandResult.NotEnoughFood
        : CommandResult.Ok;

    private ChronicleEntry? LastFeast => _chronicle.FindLast(e => e.Kind == ChronicleKind.Feast);

    private int NextFeastDay => LastFeast is { } last ? new GameTime(last.Minute).Day + Rules.Trust.DaysBetweenFeasts : 0;

    /// <summary>Se o grupo está na festa agora.</summary>
    public bool IsFeasting => !IsNight && LastFeast is { } last && Time.TotalMinutes - last.Minute < Rules.Trust.FeastMinutes;

    /// <summary>Uma tarde de folga para todos, com mesa farta na roda.</summary>
    public CommandResult HoldFeast()
    {
        var result = CanHoldFeast();
        if (result != CommandResult.Ok)
        {
            return result;
        }

        TakeFromStock(ResourceKind.Food, FeastCost, StockFlow.Feast);
        foreach (var person in _people.Where(HasMood))
        {
            person.Leisure = Math.Min(GameRules.Full, person.Leisure + Rules.Trust.FeastLeisure);
            person.IsTakingTimeOff = true;
            (person.Assignment, person.Choice) = (Assignment.None, null);
            if (person.Order is { Kind: not OrderKind.Rest, ForHome: false })
            {
                person.SetOrder(null);
            }
        }

        Report(new GameEvent(EventKind.FeastHeld, Time.TotalMinutes, Amount: FeastCost));
        return result;
    }

    private void UpdatePromises()
    {
        if (!IsTrustKnown)
        {
            return;
        }

        if (Time.Day == Rules.Trust.StartDay && Time.Hour == Rules.NightEndHour && Time.Minute == 0)
        {
            Report(new GameEvent(EventKind.TrustLearned, Time.TotalMinutes));
        }

        if (Time.Hour == Rules.NightEndHour && Time.Minute == 0)
        {
            // Quem vive bem confia um pouco mais a cada dia; quem vive no limite, um pouco menos.
            foreach (var person in _people.Where(HasMood))
            {
                ChangeTrust(person, Rules.Trust.DailyChange[MoodOf(person)]);
            }
        }

        if (OpenPromise is { } promise)
        {
            if (ProgressOf(promise) >= promise.Target)
            {
                Settle(promise, PromiseState.Kept);
            }
            else if (Time.Day > promise.LastDay)
            {
                Settle(promise, PromiseState.Broken);
            }
        }
    }

    private void Settle(Promise promise, PromiseState state)
    {
        _promises[^1] = promise with { State = state, Minute = Time.TotalMinutes };
        var rule = Rules.Trust;
        var (all, asker, kind) = state switch
        {
            PromiseState.Kept => (rule.KeptForAll, rule.KeptForAsker, EventKind.PromiseKept),
            PromiseState.Broken => (rule.BrokenForAll, rule.BrokenForAsker, EventKind.PromiseBroken),
            PromiseState.Refused => (0, rule.RefusedForAsker, EventKind.PromiseRefused),
            _ => (0, 0, EventKind.PromiseMade),
        };
        foreach (var person in _people.Where(HasMood))
        {
            ChangeTrust(person, person.Id == promise.PersonId ? asker : all);
        }

        Report(new GameEvent(kind, Time.TotalMinutes, promise.PersonId, Amount: promise.LastDay, Promise: promise.Kind));
    }

    private static void ChangeTrust(Person person, int amount) => person.Trust = Math.Clamp(person.Trust + amount, 0, 100);

    private void ChangeTrustOfAll(int amount)
    {
        foreach (var person in _people.Where(HasMood))
        {
            ChangeTrust(person, amount);
        }
    }

    /// <summary>Quem pediu menos vezes fala primeiro; entre esses, quem está mais tenso.</summary>
    private Person? NextAsker() => _people
        .Where(p => HasMood(p) && !p.WantsToLeave)
        .OrderBy(p => _promises.Count(r => r.PersonId == p.Id))
        .ThenByDescending(p => p.Stress)
        .ThenBy(p => p.Id)
        .FirstOrDefault();

    /// <summary>Alguém pede algo que falta de verdade. Sem falta nenhuma, ninguém pede nada.</summary>
    private bool AskForPromise()
    {
        var rule = Rules.Trust;
        if (OpenPromise is not null || (_promises.Count > 0 && Time.Day - new GameTime(_promises[^1].Minute).Day < rule.DaysBetweenRequests)
            || NextRequest() is not { } request
            || NextAsker() is not { } asker)
        {
            return false;
        }

        _promises.Add(new Promise(
            request.Kind, asker.Id, request.Target, Time.Day + request.Days, PromiseState.Asked, Time.TotalMinutes));
        PendingDilemma = DilemmaKind.Request;
        return true;
    }

    private (PromiseKind Kind, int Target, int Days)? NextRequest()
    {
        var days = Rules.Trust.DaysToKeep;
        var daysToWinter = DaysUntil(Season.Winter);
        var food = Math.Min(StorageCapacity, MouthsToFeed * Rules.Settlement.ReservePerPerson[ResourceKind.Food] * Rules.Trust.FoodPercent / 100);
        var candidates = new List<(PromiseKind Kind, int Target, int Days)>();
        if (daysToWinter is > 1 and <= 5 && _people.Exists(p => p.IsAlive && !HasCoat(p)))
        {
            candidates.Add((PromiseKind.Coats, LivingCount, daysToWinter));
        }

        if (_buildings.Count(NeedsRepair) is >= 3 and var worn)
        {
            candidates.Add((PromiseKind.Repairs, worn, days));
        }

        if (ExposedPens > 0)
        {
            candidates.Add((PromiseKind.Torches, 1, days));
        }

        if (LeisureCircle is null)
        {
            candidates.Add((PromiseKind.Circle, 1, days));
        }

        if (Season != Season.Winter && _stock[ResourceKind.Food] < food * 3 / 4)
        {
            candidates.Add((PromiseKind.FoodStore, food, days));
        }

        if (LeisureCircle is not null && Season != Season.Winter && NextFeastDay < Time.Day + days)
        {
            candidates.Add((PromiseKind.Feast, 1, days));
        }

        var last = _promises.LastOrDefault()?.Kind;
        var fresh = candidates.Where(c => c.Kind != last).ToList();
        return fresh.Count > 0 ? fresh[0] : null;
    }

    private int DaysUntil(Season season)
    {
        for (var days = 0; days <= Rules.DaysPerYear; days++)
        {
            if (SeasonOf(Time.Day + days) == season)
            {
                return days;
            }
        }

        return int.MaxValue;
    }

    private IEnumerable<Alert> PromiseReminders() => OpenPromise is { } open
        ? [new Alert(AlertKind.PromiseOpen, open.PersonId, Amount: ProgressOf(open), Target: open.Target, Promise: open.Kind, LastDay: open.LastDay)]
        : [];
}
