using NovosHorizontes.Domain.Rules;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Estações e chuva. O tempo de cada dia sai da semente da partida, então não ocupa espaço no save.</summary>
public sealed partial class Colony
{
    private const int SeasonNoticeHour = 9;

    /// <summary>Define os dias de chuva; vai para o save.</summary>
    public int Seed { get; }

    public Season Season => SeasonOf(Time.Day);

    public bool IsRaining => IsRainingAt(Time);

    /// <summary>No inverno, a chuva cai como neve.</summary>
    public bool IsSnowing => IsRaining && Season == Season.Winter;

    private SeasonRule SeasonRule => Rules.Seasons[Season];

    /// <summary>Comida para o grupo atravessar o inverno sem colher.</summary>
    public int WinterFoodTarget
    {
        get
        {
            var perPerson = DailyConsumption(NeedKind.Food) * Rules.Seasons[Season.Winter].HungerPercent / 100;
            var units = (int)Math.Ceiling(perPerson * _people.Count(p => p.IsAlive) * Rules.DaysPerSeason);
            return Math.Min(units, StorageCapacity);
        }
    }

    /// <summary>Lenha para manter a fogueira acesa em todas as noites do inverno.</summary>
    public int WinterWoodTarget => Math.Min(FirewoodPerNightIn(Season.Winter) * Rules.DaysPerSeason, StorageCapacity);

    /// <summary>O que ainda falta para o inverno, com o que já há e o quanto é preciso.</summary>
    private IEnumerable<Alert> WinterPreparations()
    {
        var living = _people.Where(p => p.IsAlive).ToList();
        foreach (var (resource, ready, target) in new[]
        {
            (ResourceKind.Food, _stock[ResourceKind.Food], WinterFoodTarget),
            (ResourceKind.Wood, _stock[ResourceKind.Wood], WinterWoodTarget),
            (ResourceKind.Hide, living.Count(HasCoat), living.Count),
        })
        {
            if (ready < target)
            {
                yield return new Alert(AlertKind.NotReadyForWinter, Resource: resource, Amount: ready, Target: target);
            }
        }
    }

    public Season SeasonOf(int day) => (Season)((day - 1) / Rules.DaysPerSeason % Enum.GetValues<Season>().Length);

    private bool IsRainingAt(GameTime time)
    {
        var rule = Rules.Rain;
        if (time.Day < rule.FirstDay)
        {
            return false;
        }

        // A primeira chuva é certa, para o jogador conhecê-la cedo; as outras dependem da estação.
        if (time.Day > rule.FirstDay && Roll(time.Day, 1, 100) >= Rules.Seasons[SeasonOf(time.Day)].RainPercent)
        {
            return false;
        }

        var hours = rule.MinHours + Roll(time.Day, 2, rule.MaxHours - rule.MinHours + 1);
        var start = Rules.NightEndHour + 2 + Roll(time.Day, 3, 24 - Rules.NightEndHour - 2 - hours + 1);
        return time.Hour >= start && time.Hour < start + hours;
    }

    /// <summary>Sorteio estável de 0 a <paramref name="count"/> - 1 para um dia e uma finalidade.</summary>
    private int Roll(int day, int purpose, int count)
    {
        var hash = unchecked((uint)((Seed * 486187739) ^ (day * 73856093) ^ (purpose * 19349663)));
        hash = unchecked((hash ^ (hash >> 15)) * 2246822519u);
        hash = unchecked((hash ^ (hash >> 13)) * 3266489917u);
        return (int)((hash ^ (hash >> 16)) % (uint)count);
    }

    private void UpdateWeather()
    {
        if (Time is { Minute: 0, Hour: SeasonNoticeHour } && Time.Day > 1 && Season != SeasonOf(Time.Day - 1))
        {
            Report(new GameEvent(EventKind.SeasonStarted, Time.TotalMinutes, Season: Season));
        }

        if (Time is { Minute: 0, Hour: SeasonNoticeHour } && Season == Season.Autumn && SeasonOf(Time.Day + 1) == Season.Winter)
        {
            Report(new GameEvent(EventKind.WinterNear, Time.TotalMinutes));
        }

        if (!IsRaining)
        {
            return;
        }

        if (!IsRainingAt(new GameTime(Time.TotalMinutes - 1)))
        {
            Report(new GameEvent(EventKind.RainStarted, Time.TotalMinutes, Season: Season));
        }

        // As calhas do armazém enchem os barris.
        if (!IsSnowing && StoragePosition != Camp && Time.TotalMinutes % Rules.Rain.MinutesPerWaterUnit == 0)
        {
            AddToStock(ResourceKind.Water, 1);
        }
    }

    /// <summary>Mudança por minuto no calor de uma pessoa.</summary>
    private int WarmthChange(Person person)
    {
        var rule = Rules.Needs[NeedKind.Shelter];
        if (IsSheltered(person))
        {
            var drain = !IsNight || HasCoat(person) ? 0
                : IsFireLit ? SeasonRule.TentColdWithFirePerMinute
                : SeasonRule.TentColdPerMinute;
            return drain > 0 ? -drain : Rules.Rain.WarmUpPerMinute;
        }

        var loss = (IsNight ? rule.LossPerMinute * SeasonRule.ColdPercent / 100 : 0)
            + (IsRaining ? Rules.Rain.ColdPerMinute * SeasonRule.ColdPercent / 100 : 0);
        loss = HasCoat(person) ? loss * Rules.CoatColdPercent / 100 : loss;
        return loss > 0 ? -loss : rule.RecoveryPerMinute;
    }

    /// <summary>Se a pessoa está com frio e tem onde se aquecer.</summary>
    private bool ShouldWarmUp(Person person) =>
        IsNeedActive(NeedKind.Shelter)
        && person.GetNeed(NeedKind.Shelter).Value < Rules.Rain.WarmUpBelow
        && TentOf(person) is { IsComplete: true };
}
