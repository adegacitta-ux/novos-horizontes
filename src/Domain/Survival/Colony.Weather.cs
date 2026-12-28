using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Estações e chuva. O tempo de cada dia sai da semente da partida, então não ocupa espaço no save.</summary>
public sealed partial class Colony
{
    private const int SeasonNoticeHour = 9;

    /// <summary>Define os dias de chuva; vai para o save.</summary>
    public int Seed { get; }

    public Season Season => SeasonOf(Time.Day);

    public bool IsRaining => IsRainingAt(Time);

    /// <summary>Com frio bastante, a chuva cai como neve.</summary>
    public bool IsSnowing => IsSnowingAt(Time);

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

    /// <summary>Lenha para a fogueira e o fogo das casas em todas as noites do inverno.</summary>
    public int WinterWoodTarget => Math.Min((FirewoodPerNightIn(Season.Winter) + HearthWoodIn(Season.Winter)) * Rules.DaysPerSeason, StorageCapacity);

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

    public Season SeasonOf(int day) => Rules.SeasonOf(day);

    private bool IsRainingAt(GameTime time)
    {
        return RainOn(time.Day) is { } rain && time.TotalMinutes >= rain.Start && time.TotalMinutes < rain.End;
    }

    private bool IsSnowingAt(GameTime time) =>
        IsRainingAt(time) && TemperatureAt(time.TotalMinutes) <= Rules.Climate.SnowBelow;

    /// <summary>Em que minutos chove em um dia; nulo se não chove.</summary>
    private (long Start, long End)? RainOn(int day)
    {
        var rule = Rules.Rain;
        if (day < rule.FirstDay)
        {
            return null;
        }

        // A primeira chuva é certa, para o jogador conhecê-la cedo; as outras dependem da estação.
        if (day > rule.FirstDay && Roll(day, 1, 100) >= Rules.Seasons[SeasonOf(day)].RainPercent)
        {
            return null;
        }

        var hours = rule.MinHours + Roll(day, 2, rule.MaxHours - rule.MinHours + 1);
        var start = Rules.NightEndHour + 2 + Roll(day, 3, 24 - Rules.NightEndHour - 2 - hours + 1);
        var midnight = (day - 1L) * GameTime.MinutesPerDay;
        return (midnight + (start * MinutesPerHour), midnight + ((start + hours) * MinutesPerHour));
    }

    /// <summary>Sorteio estável de 0 a <paramref name="count"/> - 1 para um dia e uma finalidade.</summary>
    private int Roll(int day, int purpose, int count) => SeededRoll.Next(Seed, day, purpose, count);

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

        var before = new GameTime(Time.TotalMinutes - 1);
        if (IsSnowing && !IsSnowingAt(before))
        {
            Report(new GameEvent(EventKind.SnowStarted, Time.TotalMinutes, Season: Season));
        }
        else if (!IsRainingAt(before))
        {
            Report(new GameEvent(EventKind.RainStarted, Time.TotalMinutes, Season: Season));
        }

        // As calhas do armazém enchem os barris.
        if (!IsSnowing && StoragePosition != Camp && Time.TotalMinutes % Rules.Rain.MinutesPerWaterUnit == 0)
        {
            AddToStock(ResourceKind.Water, 1, StockFlow.Rain);
        }
    }

    /// <summary>
    /// Ajuste conservador da pressão de frio: cada grau abaixo/acima de 0 °C altera a contribuição em 1%.
    /// A parcela de resfriamento do ar causada pela chuva é retirada aqui porque a chuva já tem penalidade própria.
    /// </summary>
    private int TemperatureColdPercent
    {
        get
        {
            var climate = Rules.Climate;
            var rainCooling = (int)Math.Round((double)climate.RainCooling * RecentRain(Time.TotalMinutes) / climate.RainCoolingMinutes);
            var airTemperatureWithoutRainCooling = Temperature + rainCooling;
            // 0 °C é a referência térmica neutra; usar a média sazonal aqui cancelaria justamente
            // a diferença entre invernos mais frios e mais amenos.
            return Math.Max(0, 100 - (airTemperatureWithoutRainCooling / 10));
        }
    }

    private int WarmthChange(Person person)
    {
        var rule = Rules.Needs[NeedKind.Shelter];
        var temperaturePercent = TemperatureColdPercent;
        if (IsSheltered(person))
        {
            // Em casa sem fogo, a roupa ajuda, mas já não basta.
            var isDark = IsHomeDark(person);
            var drain = !IsNight || (HasCoat(person) && !isDark) ? 0
                : isDark ? SeasonRule.TentColdPerMinute * (HasCoat(person) ? Rules.CoatColdPercent : 100) / 100
                : IsFireLit || HaveHearthsStarted ? SeasonRule.TentColdWithFirePerMinute
                : SeasonRule.TentColdPerMinute;
            var protectedDrain = drain * temperaturePercent * TentColdPercent
                * Rules.Homes.ColdPercent[TentOf(person)?.Stage ?? HomeStage.Tent] / 1_000_000;
            return drain > 0 ? -Math.Max(1, protectedDrain) : Rules.Rain.WarmUpPerMinute;
        }

        var loss = (IsNight ? rule.LossPerMinute * SeasonRule.ColdPercent / 100 : 0)
            + (IsRaining ? Rules.Rain.ColdPerMinute * SeasonRule.ColdPercent / 100 : 0);
        loss = loss * temperaturePercent / 100;
        loss = HasCoat(person) ? loss * Rules.CoatColdPercent / 100 : loss;
        return loss > 0 ? -loss : rule.RecoveryPerMinute;
    }

    /// <summary>Se a pessoa está com frio e tem onde se aquecer.</summary>
    private bool ShouldWarmUp(Person person) =>
        IsNeedActive(NeedKind.Shelter)
        && person.GetNeed(NeedKind.Shelter).Value < Rules.Rain.WarmUpBelow
        && TentOf(person) is { IsComplete: true };
}