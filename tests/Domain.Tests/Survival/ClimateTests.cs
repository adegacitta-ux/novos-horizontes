using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class ClimateTests
{
    private const int HoursPerYear = 12 * 24;

    [Fact]
    public void Temperature_never_jumps_and_nights_are_colder()
    {
        foreach (var seed in Enumerable.Range(1, 6))
        {
            var last = At(seed, 0).Temperature;
            for (var quarter = 1; quarter < HoursPerYear * 4; quarter++)
            {
                var now = At(seed, quarter * 15).Temperature;
                Assert.InRange(now - last, -10, 10);
                last = now;
            }

            foreach (var day in Enumerable.Range(2, 10))
            {
                Assert.True(At(seed, Minute(day, 5)).Temperature < At(seed, Minute(day, 14)).Temperature + 20);
            }
        }

        Assert.True(Average(Season.Summer) > Average(Season.Spring));
        Assert.True(Average(Season.Spring) > Average(Season.Winter));
        Assert.True(Average(Season.Autumn) > Average(Season.Winter));
    }

    [Fact]
    public void Trend_tells_what_the_last_hour_did()
    {
        // Sem chuva e com os dias iguais, só a hora do dia muda a temperatura.
        var calm = TestGame.Rules with { Climate = TestGame.Rules.Climate with { DayVariation = 0, RainCooling = 0 } };
        Assert.Equal(TemperatureTrend.Rising, At(1, Minute(5, 10), calm).TemperatureTrend);
        Assert.Equal(TemperatureTrend.Falling, At(1, Minute(5, 20), calm).TemperatureTrend);
        Assert.Equal(TemperatureTrend.Steady, At(1, Minute(5, 14, 20), calm).TemperatureTrend);
    }

    [Fact]
    public void Snow_falls_only_when_cold_and_gathers_and_melts_little_by_little()
    {
        var (snowyWinters, bareWinters) = (0, 0);
        foreach (var seed in Enumerable.Range(1, 12))
        {
            var (last, most) = (0, 0);
            for (var hour = 0; hour < HoursPerYear; hour++)
            {
                var colony = At(seed, hour * 60);
                if (colony.IsSnowing)
                {
                    Assert.True(colony.IsRaining);
                    Assert.True(colony.Temperature <= TestGame.Rules.Climate.SnowBelow);
                }

                Assert.InRange(colony.SnowCover - last, -300, TestGame.Rules.Climate.SnowPerHour);
                last = colony.SnowCover;
                most = Math.Max(most, last);
                if (colony.Season is Season.Summer || (colony.Season == Season.Autumn && colony.Time.Day == 7))
                {
                    Assert.Equal(0, last);
                }
            }

            _ = most > 0 ? snowyWinters++ : bareWinters++;
        }

        // A neve é dos dias mais frios: vem em muitos invernos, e não em todos.
        Assert.True(snowyWinters >= 6, $"{snowyWinters}");
        Assert.True(bareWinters >= 1, $"{bareWinters}");
    }

    [Fact]
    public void Snow_on_the_ground_is_the_same_after_loading()
    {
        var seed = Enumerable.Range(1, 20).First(s => At(s, Minute(11, 20)).SnowCover > 0);
        var played = At(seed, Minute(9, 0));
        for (var minute = 0; minute < 3 * GameTime.MinutesPerDay; minute++)
        {
            played.Tick();
            if (minute % 97 == 0)
            {
                var loaded = Colony.FromSnapshot(
                    played.Rules, played.Map, SaveFile.Parse(SaveFile.Serialize(played.ToSnapshot())), TestGame.Scenario);
                Assert.Equal((played.Temperature, played.SnowCover, played.IsSnowing), (loaded.Temperature, loaded.SnowCover, loaded.IsSnowing));
            }
        }
    }

    [Fact]
    public void Winter_rain_fills_the_barrels_and_snow_does_not()
    {
        Assert.True(WaterFromTheSky(300) > 0);
        Assert.Equal(0, WaterFromTheSky(-300));

        static int WaterFromTheSky(int winter)
        {
            var rules = TestGame.Rules with
            {
                Rain = TestGame.Rules.Rain with { MinHours = 12, MaxHours = 12 },
                Seasons = TestGame.Rules.Seasons.ToDictionary(s => s.Key, s => s.Value with { RainPercent = 100, Temperature = winter }),
            };
            var colony = At(1, Minute(11, 0), rules, s => s with
            {
                Buildings = [new BuildingSnapshot(90, BuildingKind.Storehouse, new GridPosition(22, 19), 0, true)],
            });
            for (var minute = 0; minute < GameTime.MinutesPerDay; minute++)
            {
                colony.Tick();
            }

            return colony.FlowsOf(ResourceKind.Water, 3).Where(f => f.Flow == StockFlow.Rain).Sum(f => f.Amount);
        }
    }

    private static double Average(Season season) => Enumerable.Range(0, HoursPerYear)
        .Select(h => At(3, h * 60)).Where(c => c.Season == season).Average(c => c.Temperature);

    private static long Minute(int day, int hour, int minute = 0) => ((day - 1L) * GameTime.MinutesPerDay) + (hour * 60) + minute;

    private static Colony At(int seed, long minute, GameRules? rules = null, Func<ColonySnapshot, ColonySnapshot>? change = null)
    {
        var start = _fresh.ToSnapshot() with { Seed = seed, Minute = minute };
        return Colony.FromSnapshot(rules ?? TestGame.Rules, TestGame.Map, change is null ? start : change(start), TestGame.Scenario);
    }

    private static readonly Colony _fresh = TestGame.Start();
}
