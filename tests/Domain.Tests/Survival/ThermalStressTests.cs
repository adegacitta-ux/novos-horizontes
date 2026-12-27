using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Testes direcionais para ligar a sensação térmica à temperatura já simulada.</summary>
public class ThermalStressTests
{
    [Fact]
    public void A_colder_air_temperature_increases_cold_pressure_under_the_same_winter_conditions()
    {
        var cold = AtWinterNight(-100);
        var mild = AtWinterNight(100);

        cold.RunMinutes(60);
        mild.RunMinutes(60);

        Assert.True(
            mild.Founder.GetNeed(NeedKind.Shelter).Value > cold.Founder.GetNeed(NeedKind.Shelter).Value,
            $"A temperatura amena ({mild.Temperature / 10.0:F1} °C) deveria preservar mais calor que a fria ({cold.Temperature / 10.0:F1} °C).");
    }

    private static Colony AtWinterNight(int winterTemperature)
    {
        var rules = TestGame.Rules with
        {
            Seasons = TestGame.Rules.Seasons.ToDictionary(
                pair => pair.Key,
                pair => pair.Key == Season.Winter
                    ? pair.Value with { Temperature = winterTemperature }
                    : pair.Value),
        };
        var snapshot = TestGame.Start(rules).ToSnapshot() with
        {
            Seed = 17,
            Minute = (10L * GameTime.MinutesPerDay) + (2 * 60),
        };
        return Colony.FromSnapshot(rules, TestGame.Map, snapshot, TestGame.Scenario);
    }
}
