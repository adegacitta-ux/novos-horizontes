using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;

namespace NovosHorizontes.Domain.Survival;

public enum TemperatureTrend
{
    Steady,
    Rising,
    Falling,
}

/// <summary>
/// Temperatura e neve no chão. Tudo sai da semente, da estação e da hora, então não ocupa espaço no save, e uma partida
/// antiga aberta no meio do inverno mostra o mesmo que mostraria se nunca tivesse sido fechada.
/// </summary>
public sealed partial class Colony
{
    private const int MinutesPerHour = 60;

    /// <summary>Neve no começo da última hora calculada, só para não refazer a conta do ano a cada minuto.</summary>
    private (long Hour, int Snow) _snowAtHour = (-1, 0);

    /// <summary>Temperatura do ar agora, em décimos de °C.</summary>
    public int Temperature => TemperatureAt(Time.TotalMinutes);

    /// <summary>O que a temperatura fez na última hora.</summary>
    public TemperatureTrend TemperatureTrend
    {
        get
        {
            var change = Temperature - TemperatureAt(Time.TotalMinutes - MinutesPerHour);
            return change >= Rules.Climate.TrendPerHour ? TemperatureTrend.Rising
                : change <= -Rules.Climate.TrendPerHour ? TemperatureTrend.Falling : TemperatureTrend.Steady;
        }
    }

    /// <summary>Neve no chão, de 0 a <see cref="ClimateRule.FullSnow"/>. Junta-se enquanto neva e derrete quando esquenta.</summary>
    public int SnowCover
    {
        get
        {
            var hour = Time.TotalMinutes / MinutesPerHour;
            var before = SnowAtHour(hour);
            return before + ((SnowAfter(hour, before) - before) * Time.Minute / MinutesPerHour);
        }
    }

    private int TemperatureAt(long minute)
    {
        minute = Math.Max(0, minute);
        var rule = Rules.Climate;
        return (int)Math.Round(SeasonTemperature(minute) + (rule.DailySwing * Warmth(minute)) + DayOffset(minute) - ColdSnap(minute)
            - ((double)rule.RainCooling * RecentRain(minute) / rule.RainCoolingMinutes));
    }

    /// <summary>A média da época do ano, que passa de uma estação para a outra sem saltos.</summary>
    private double SeasonTemperature(long minute)
    {
        double length = Rules.DaysPerSeason * GameTime.MinutesPerDay;
        var seasons = Enum.GetValues<Season>().Length;

        // O meio de cada estação tem a temperatura dela.
        var position = (minute / length) - 0.5 + seasons;
        var from = (int)Math.Floor(position);
        var (a, b) = (Rules.Seasons[(Season)(from % seasons)].Temperature, Rules.Seasons[(Season)((from + 1) % seasons)].Temperature);
        return a + ((b - a) * Smooth(position - from));
    }

    /// <summary>De -1, na hora mais fria, a 1, na mais quente.</summary>
    private double Warmth(long minute)
    {
        var (coldest, warmest) = (Rules.Climate.ColdestHour * MinutesPerHour, Rules.Climate.WarmestHour * MinutesPerHour);
        var ofDay = (int)(minute % GameTime.MinutesPerDay);
        if (ofDay >= coldest && ofDay <= warmest)
        {
            return (2 * Smooth((double)(ofDay - coldest) / (warmest - coldest))) - 1;
        }

        var sinceWarmest = ofDay > warmest ? ofDay - warmest : ofDay + GameTime.MinutesPerDay - warmest;
        return 1 - (2 * Smooth((double)sinceWarmest / (GameTime.MinutesPerDay - warmest + coldest)));
    }

    /// <summary>Dias mais quentes ou mais frios do que o esperado, com passagem suave de um para o outro.</summary>
    private double DayOffset(long minute)
    {
        var position = ((double)minute / GameTime.MinutesPerDay) + 0.5;
        var day = (int)position;
        var (a, b) = (OffsetOf(day), OffsetOf(day + 1));
        return a + ((b - a) * Smooth(position - day));

        // A manhã depois da noite mais fria nunca é das quentes.
        int OffsetOf(int number) => IsColdNightDay(number - 1) ? -Rules.Climate.DayVariation : Roll(number, 4, (2 * Rules.Climate.DayVariation) + 1) - Rules.Climate.DayVariation;
    }

    /// <summary>O que a noite mais fria do inverno esfria a mais: cresce desde a tarde e passa na manhã seguinte.</summary>
    private double ColdSnap(long minute)
    {
        const int Reach = 18 * MinutesPerHour;
        var today = new GameTime(minute).Day;
        return Math.Max(Of(today), Of(today - 1));

        double Of(int day)
        {
            var middle = ((long)day * GameTime.MinutesPerDay) + (Rules.Climate.ColdestHour * MinutesPerHour);
            return IsColdNightDay(day) ? Rules.ColdNight.ExtraCold * Smooth(Math.Max(0, 1 - ((double)Math.Abs(minute - middle) / Reach))) : 0;
        }
    }

    /// <summary>Minutos molhados entre os últimos que ainda esfriam o ar.</summary>
    private int RecentRain(long minute)
    {
        var window = Rules.Climate.RainCoolingMinutes;
        long wet = 0;
        for (var day = Math.Max(1, new GameTime(Math.Max(0, minute - window)).Day); day <= new GameTime(minute).Day; day++)
        {
            if (RainOn(day) is { } rain)
            {
                wet += Math.Max(0, Math.Min(minute, rain.End) - Math.Max(minute - window, rain.Start));
            }
        }

        return (int)wet;
    }

    /// <summary>Sempre a partir do começo do outono anterior, quando o chão está limpo: assim a conta não depende de quando a partida foi aberta.</summary>
    private int SnowAtHour(long hour)
    {
        if (_snowAtHour.Hour == hour)
        {
            return _snowAtHour.Snow;
        }

        var hoursPerYear = (long)Rules.DaysPerSeason * Enum.GetValues<Season>().Length * GameTime.MinutesPerDay / MinutesPerHour;
        var autumn = hoursPerYear * (int)Season.Autumn / Enum.GetValues<Season>().Length;
        var origin = hour < autumn ? 0 : hour - ((hour - autumn) % hoursPerYear);
        var (from, snow) = _snowAtHour.Hour >= origin && _snowAtHour.Hour < hour ? _snowAtHour : (origin, 0);
        for (; from < hour; from++)
        {
            snow = SnowAfter(from, snow);
        }

        _snowAtHour = (hour, hour == origin ? 0 : snow);
        return _snowAtHour.Snow;
    }

    /// <summary>A neve uma hora depois.</summary>
    private int SnowAfter(long hour, int snow)
    {
        var rule = Rules.Climate;
        var middle = (hour * MinutesPerHour) + (MinutesPerHour / 2);
        var temperature = TemperatureAt(middle);
        var fallen = temperature <= rule.SnowBelow && IsRainingAt(new GameTime(middle)) ? rule.SnowPerHour : 0;
        var melted = Math.Max(0, temperature - rule.MeltAbove) * rule.MeltPerHourPerDegree / 10;
        return Math.Clamp(snow + fallen - melted, 0, ClimateRule.FullSnow);
    }

    private static double Smooth(double t) => t * t * (3 - (2 * t));
}
