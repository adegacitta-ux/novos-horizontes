using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

public class WeatherTests
{
    [Fact]
    public void Seasons_follow_the_year_and_are_announced()
    {
        var colony = TestGame.Start();
        Assert.Equal(
            [Season.Spring, Season.Summer, Season.Autumn, Season.Winter, Season.Spring],
            new[] { 1, 4, 9, 12, 13 }.Select(colony.SeasonOf));
        Assert.Equal([1, 1, 2, 2, 3], new[] { 1, 12, 13, 24, 25 }.Select(colony.Rules.YearOf));

        colony.Assign(2, Assignment.Water);
        colony.RunUntilTime(4, 10);
        Assert.Single(colony.Events, e => e is { Kind: EventKind.SeasonStarted, Season: Season.Summer });
    }

    [Fact]
    public void First_rain_comes_on_its_day_and_the_seed_decides_the_others()
    {
        Assert.Equal([TestGame.Rules.Rain.FirstDay], RainyDays(seed: 1, days: 5));
        Assert.Equal(RainyDays(seed: 1, days: 12), RainyDays(seed: 1, days: 12));
        Assert.Contains(Enumerable.Range(2, 5), seed => !RainyDays(seed, 12).SequenceEqual(RainyDays(1, 12)));
    }

    [Fact]
    public void Rain_chills_people_outside_until_they_warm_up_at_home()
    {
        var colony = Settled(TestGame.Rules with
        {
            Rain = TestGame.Rules.Rain with { MinHours = 12, MaxHours = 12 },
        });
        var ana = colony.People[1];
        colony.RunUntil(() => colony.IsRaining, 20_000);
        colony.RunUntil(() => ana.Order?.Kind == OrderKind.Rest);
        Assert.True(ana.GetNeed(NeedKind.Shelter).Value <= TestGame.Rules.Rain.WarmUpBelow);

        colony.RunUntil(() => ana.Order?.Kind != OrderKind.Rest);
        Assert.True(ana.GetNeed(NeedKind.Shelter).Value >= TestGame.Rules.Rain.WarmUntil);
        Assert.True(ana.IsAlive);
    }

    [Fact]
    public void Warehouse_collects_rain_water()
    {
        var colony = Settled(TestGame.Rules);
        foreach (var person in colony.People.Skip(1))
        {
            colony.Assign(person.Id, Assignment.None);
        }

        colony.RunUntil(() => colony.IsRaining, 20_000);
        var before = colony.Stock[ResourceKind.Water];
        colony.RunMinutes(170);
        Assert.True(colony.Stock[ResourceKind.Water] > before);
    }

    [Fact]
    public void Berries_do_not_grow_in_winter()
    {
        var winter = TestGame.Rules with
        {
            Seasons = TestGame.Rules.Seasons.ToDictionary(s => s.Key, _ => TestGame.Rules.Seasons[Season.Winter]),
        };
        Assert.Equal(0, GrowthAfterHarvest(winter));
        Assert.True(GrowthAfterHarvest(TestGame.Rules) > 0);
    }

    [Fact]
    public void Autumn_teaches_to_store_food_for_the_winter()
    {
        // Com um inverno faminto, o estoque de um grupo comum ainda não basta.
        var colony = Settled(TestGame.Rules with
        {
            DaysPerYear = 8,
            CraftingDay = 30,
            Seasons = TestGame.Rules.Seasons.ToDictionary(
                s => s.Key, s => s.Key == Season.Winter ? s.Value with { HungerPercent = 2000 } : s.Value),
        });
        colony.RunUntilTime(5, 10);
        Assert.Equal(Season.Autumn, colony.Season);

        Assert.Equal(ObjectiveKind.StoreFoodForWinter, Guide.Next(colony)?.Kind);
        Assert.Equal(colony.WinterFoodTarget, Guide.Next(colony)!.Target);
    }

    private static int GrowthAfterHarvest(GameRules rules)
    {
        var colony = TestGame.Start(rules);
        var bush = colony.Nodes.First(n => n.Kind == NodeKind.BerryBush);
        colony.GatherWithFounder(bush.Id);
        colony.RunUntil(() => bush.Amount < 5);
        colony.MoveFounder(colony.Camp);
        var left = bush.Amount;
        colony.RunMinutes(GameTime.MinutesPerDay);
        return bush.Amount - left;
    }

    [Theory]
    [InlineData(1, 9, Season.Spring)]
    [InlineData(4, 12, Season.Summer)]
    [InlineData(5, 1, Season.Summer)]
    [InlineData(7, 3, Season.Autumn)]
    [InlineData(10, 6, Season.Winter)]
    [InlineData(12, 8, Season.Winter)]
    [InlineData(13, 9, Season.Spring)]
    public void Each_day_is_a_month_and_the_year_starts_in_september(int day, int month, Season season)
    {
        Assert.Equal(month, TestGame.Rules.MonthOf(day));
        Assert.Equal(season, TestGame.Rules.SeasonOf(day));
    }

    [Fact]
    public void A_longer_year_keeps_the_same_months_in_each_season()
    {
        var rules = TestGame.Rules with { DaysPerYear = 36 };
        Assert.Equal([9, 9, 9, 10], Enumerable.Range(1, 4).Select(rules.MonthOf));
        Assert.All(Enumerable.Range(1, 72), day => Assert.Equal(rules.SeasonOf(day), (Season)((rules.MonthOf(day) + 3) % 12 / 3)));
    }

    [Fact]
    public void Rain_fruit_and_fish_change_little_by_little_through_the_year()
    {
        var rules = TestGame.Rules;
        List<int> Of(Func<SeasonRule, int> valueOf) => [.. Enumerable.Range(1, 24).Select(day => rules.GradualPercent(day, valueOf))];

        var (rain, fruit, fish) = (Of(s => s.RainPercent), Of(s => s.BerryGrowthPercent), Of(s => s.FishGrowthPercent));
        // O meio de cada estação tem o valor dela.
        Assert.Equal([45, 25, 60, 75], new[] { 2, 5, 8, 11 }.Select(day => rain[day - 1]));
        Assert.Equal([100, 100, 40, 0], new[] { 2, 5, 8, 11 }.Select(day => fruit[day - 1]));
        Assert.Equal([100, 100, 80, 35], new[] { 2, 5, 8, 11 }.Select(day => fish[day - 1]));
        // Os dias antes da chegada não deixaram inverno: o começo do jogo fica como era.
        Assert.Equal(100, fruit[0]);
        Assert.Equal(100, fish[0]);
        // Uma volta de estação divide a mudança entre três dias, sem pulo no ano novo.
        Assert.All(rain.Zip(rain.Skip(1)), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, 20));
        Assert.All(fruit.Zip(fruit.Skip(1)), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, 50));
        Assert.Equal(rain[13..], rain[1..11].Concat(rain[13..][10..]));
    }

    private static List<int> RainyDays(int seed, int days)
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, seed);
        colony.Assign(2, Assignment.Water);
        var rainy = new List<int>();
        while (colony.Time.Day <= days && !colony.IsOver)
        {
            colony.Tick();
            if (colony.IsRaining && !rainy.Contains(colony.Time.Day))
            {
                rainy.Add(colony.Time.Day);
            }

            if (colony.Time is { Day: 1, Hour: 12, Minute: 0 })
            {
                colony.Assign(3, Assignment.Food);
            }

            colony.Place(BuildingKind.Tent, new(18, 21));
        }

        return rainy;
    }

    /// <summary>Grupo abastecido, com armazém e barracas, no dia 4.</summary>
    private static Colony Settled(GameRules rules)
    {
        var colony = TestGame.Start(rules);
        colony.Assign(2, Assignment.Water);
        while (colony.Time.Day < 4 || colony.Time.Hour < 22)
        {
            colony.Tick();
            if (colony.Time is { Day: 1, Hour: 12, Minute: 0 })
            {
                colony.Assign(3, Assignment.Food);
            }
            else if (colony.Time is { Day: 2, Hour: 6, Minute: 0 })
            {
                colony.Assign(4, Assignment.Wood);
            }

            if (colony.Place(BuildingKind.Tent, new(18, 21)) == CommandResult.Ok
                || colony.Place(BuildingKind.Storehouse, new(20, 18)) == CommandResult.Ok)
            {
                colony.UseBuildingWithFounder(colony.Buildings[^1].Id);
            }
        }

        Assert.All(colony.People, p => Assert.True(colony.TentOf(p) is { IsComplete: true }, p.Name));
        return colony;
    }
}
