using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Telhados que se gastam e comida que enjoa.</summary>
public class UpkeepTests
{
    [Fact]
    public void Buildings_wear_out_only_after_the_settlement_is_going()
    {
        var early = Start();
        early.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.All(early.Buildings, b => Assert.Equal(100, b.Condition));

        var later = Start(upkeep: r => r with { StartDay = 1 });
        later.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.All(later.Buildings, b => Assert.InRange(b.Condition, 1, 99));
    }

    [Fact]
    public void Someone_repairs_a_worn_roof_and_spends_wood()
    {
        var colony = Start(s => s with { Buildings = [.. s.Buildings.Select(b => b with { Condition = 40 })] });
        colony.RunUntil(() => colony.Buildings.All(b => b.Condition == 100), 3 * GameTime.MinutesPerDay);
    }

    [Fact]
    public void Without_repairs_the_leak_is_announced_and_explains_the_bad_mood()
    {
        var colony = Start(
            s => s with { Buildings = [.. s.Buildings.Select(b => b with { Condition = 27 })] }, r => r with { StartDay = 1 });
        colony.SetPriority(Goal.Works, PriorityLevel.Stopped);
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.BuildingWorn), 2 * GameTime.MinutesPerDay);

        Assert.Contains(colony.GetAlerts(), a => a is
        {
            Kind: AlertKind.BuildingsWorn, Building: BuildingKind.Tent, Cause: ShortageCause.Stopped,
        });
        var wet = colony.People.First(p => colony.IsLeaking(colony.TentOf(p)!));
        Assert.Contains(colony.MoodFactorsOf(wet), f => f is { Cause: MoodCause.LeakyTent, Amount: > 0 });
    }

    [Fact]
    public void Eating_the_same_thing_tires_and_variety_cheers_up()
    {
        Assert.Contains(CausesWith([FoodSource.Fruit]), c => c == MoodCause.SameFood);
        var varied = CausesWith([FoodSource.Fruit, FoodSource.Fish, FoodSource.Eggs]);
        Assert.Contains(MoodCause.VariedFood, varied);
        Assert.DoesNotContain(MoodCause.SameFood, varied);

        static IReadOnlyList<MoodCause> CausesWith(FoodSource[] foods)
        {
            var colony = Start(
                s => s with { IsMoodKnown = true, FoodDays = foods.ToDictionary(f => f, _ => 2) }, r => r with { VarietyDay = 1 });
            return [.. colony.MoodFactorsOf(colony.People[1]).Select(f => f.Cause)];
        }
    }

    private static Colony Start(Func<ColonySnapshot, ColonySnapshot>? change = null, Func<UpkeepRule, UpkeepRule>? upkeep = null)
    {
        var colony = SettlementTests.StartSettlement(SettlementTests.Plenty.ToDictionary(s => s.Key, _ => 100));
        var rules = colony.Rules with
        {
            Upkeep = upkeep?.Invoke(colony.Rules.Upkeep) ?? colony.Rules.Upkeep,
            Mood = colony.Rules.Mood with { StartDay = 1 },
        };
        return Colony.FromSnapshot(rules, colony.Map, change?.Invoke(colony.ToSnapshot()) ?? colony.ToSnapshot(), TestGame.Scenario);
    }
}
