using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class DilemmaTests
{
    [Fact]
    public void Castaways_join_hungry_walk_to_camp_and_can_work()
    {
        var colony = StartWith(DilemmaKind.Castaways);
        Assert.Equal(CommandResult.InvalidTarget, colony.Decide(DilemmaChoice.Ration));
        Assert.Equal(CommandResult.Ok, colony.Decide(DilemmaChoice.Welcome));
        Assert.Equal(6, colony.People.Count);
        Assert.Null(colony.PendingDilemma);
        var newcomer = colony.People[^1];
        Assert.True(newcomer.GetNeed(NeedKind.Food).Value < GameRules.Full / 2);
        colony.RunUntil(() => newcomer.Position == colony.Camp);
        Assert.Equal(CommandResult.Ok, colony.Assign(newcomer.Id, Assignment.Water));
        colony.RunUntil(() => newcomer.Cargo is not null);
        colony.RunMinutes(600);
        Assert.Single(colony.Decisions);
        Assert.Equal(6, colony.People.Select(p => p.Id).Distinct().Count());
    }

    [Fact]
    public void Giving_food_costs_stock_and_refusing_costs_nothing()
    {
        var generous = StartWith(DilemmaKind.Castaways, food: 20);
        Assert.Equal(CommandResult.Ok, generous.Decide(DilemmaChoice.GiveFood));
        Assert.Equal(20 - generous.Rules.Dilemmas.FoodGift, generous.Stock[ResourceKind.Food]);
        Assert.Equal(4, generous.People.Count);

        var poor = StartWith(DilemmaKind.Castaways, food: 5);
        Assert.Equal(CommandResult.NotEnoughFood, poor.Decide(DilemmaChoice.GiveFood));
        Assert.Equal(CommandResult.Ok, poor.Decide(DilemmaChoice.Refuse));
        Assert.Equal(5, poor.Stock[ResourceKind.Food]);
    }

    [Fact]
    public void Rationing_saves_food_but_people_rest_badly_until_spring()
    {
        var ration = StartWith(DilemmaKind.WinterFood);
        var feast = StartWith(DilemmaKind.WinterFood);
        ration.Decide(DilemmaChoice.Ration);
        feast.Decide(DilemmaChoice.EatWell);
        Assert.True(ration.IsRationing);
        Assert.False(feast.IsRationing);
        ration.RunMinutes(2 * GameTime.MinutesPerDay);
        feast.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.True(ration.Stock[ResourceKind.Food] > feast.Stock[ResourceKind.Food]);
        ration.RunUntil(() => ration.Season == Season.Spring);
        Assert.False(ration.IsRationing);
    }

    [Fact]
    public void A_pending_dilemma_survives_saving()
    {
        var colony = StartWith(DilemmaKind.Castaways);
        var json = SaveFile.Serialize(colony.ToSnapshot());
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario);
        Assert.Equal(DilemmaKind.Castaways, loaded.PendingDilemma);
        loaded.Decide(DilemmaChoice.Welcome);
        var again = SaveFile.Serialize(loaded.ToSnapshot());
        var reloaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(again), TestGame.Scenario);
        Assert.Equal(6, reloaded.People.Count);
        Assert.Equal(again, SaveFile.Serialize(reloaded.ToSnapshot()));
    }

    /// <summary>Partida parada no momento em que o dilema aparece.</summary>
    private static Colony StartWith(DilemmaKind dilemma, int food = 40)
    {
        var isWinter = dilemma == DilemmaKind.WinterFood;
        var rules = TestGame.Rules with
        {
            Dilemmas = TestGame.Rules.Dilemmas with { CastawaysDay = isWinter ? 99 : 1, WinterFoodDay = isWinter ? 10 : 99 },
        };
        var fresh = Colony.Start(rules, TestGame.Map, TestGame.Scenario).ToSnapshot();
        var colony = Colony.FromSnapshot(
            rules, TestGame.Map,
            fresh with
            {
                Minute = isWinter ? 9 * GameTime.MinutesPerDay + (9 * 60) : fresh.Minute,
                Stock = new Dictionary<ResourceKind, int>
                {
                    [ResourceKind.Water] = 40,
                    [ResourceKind.Food] = food,
                    [ResourceKind.Wood] = 40,
                },
            },
            TestGame.Scenario);
        colony.RunUntil(() => colony.PendingDilemma == dilemma);
        return colony;
    }
}
