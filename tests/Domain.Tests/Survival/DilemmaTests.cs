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

    /// <summary>Sem a pergunta, uma vila cheia não tinha como poupar depois do primeiro inverno e morria de fome.</summary>
    [Theory]
    [InlineData(10, true)]
    [InlineData(100, false)]
    public void The_food_question_returns_only_in_a_short_winter(int percentOfTarget, bool isAsked)
    {
        var colony = NextWinter(percentOfTarget);
        colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.WinterFood || colony.Time.Hour == 13);
        Assert.Equal(isAsked, colony.PendingDilemma == DilemmaKind.WinterFood);
    }

    [Fact]
    public void The_first_winter_food_question_is_suppressed_when_stock_covers_the_target()
    {
        var colony = AtWinter(food: 1000);
        colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.WinterFood || colony.Time.Hour == 13);
        Assert.Null(colony.PendingDilemma);
    }

    [Fact]
    public void The_food_question_is_asked_once_per_winter()
    {
        var colony = NextWinter(percentOfTarget: 10);
        colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.WinterFood);
        Assert.False(colony.IsRationing);
        Assert.Equal(CommandResult.Ok, colony.Decide(DilemmaChoice.Ration));
        Assert.True(colony.IsRationing);
        while (colony.Season == Season.Winter)
        {
            colony.Tick();
            Assert.NotEqual(DilemmaKind.WinterFood, colony.PendingDilemma);
        }

        Assert.False(colony.IsRationing);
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

    /// <summary>Manhã do segundo inverno, com a escolha do primeiro já feita.</summary>
    private static Colony NextWinter(int percentOfTarget)
    {
        var first = StartWith(DilemmaKind.WinterFood);
        first.Decide(DilemmaChoice.EatWell);
        var saved = first.ToSnapshot();
        var stock = saved.Stock.ToDictionary(s => s.Key, s => s.Value);
        stock[ResourceKind.Food] = (first.WinterFoodTarget * percentOfTarget / 100) + 1;
        return Colony.FromSnapshot(
            first.Rules, first.Map,
            saved with { Minute = saved.Minute + (first.Rules.DaysPerYear * GameTime.MinutesPerDay) - 120, Stock = stock },
            TestGame.Scenario);
    }

    /// <summary>Primeiro inverno, com estoque definido para testar abundância sem abrir o dilema.</summary>
    private static Colony AtWinter(int food)
    {
        var rules = TestGame.Rules with
        {
            Dilemmas = TestGame.Rules.Dilemmas with { CastawaysDay = 99, WinterFoodDay = 10 },
        };
        var fresh = Colony.Start(rules, TestGame.Map, TestGame.Scenario).ToSnapshot();
        return Colony.FromSnapshot(
            rules, TestGame.Map,
            fresh with
            {
                Minute = 9 * GameTime.MinutesPerDay + (9 * 60),
                Stock = new Dictionary<ResourceKind, int>
                {
                    [ResourceKind.Water] = 40,
                    [ResourceKind.Food] = food,
                    [ResourceKind.Wood] = 40,
                },
            },
            TestGame.Scenario);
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
