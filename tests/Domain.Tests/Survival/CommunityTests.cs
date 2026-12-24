using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Confiança, promessas, festas, dilemas do assentamento e tochas.</summary>
public class CommunityTests
{
    [Fact]
    public void A_kept_promise_raises_trust_most_for_who_asked()
    {
        var colony = WithRequest(PromiseKind.FoodStore, target: 50);
        Assert.Equal(CommandResult.Ok, colony.Decide(DilemmaChoice.MakePromise));
        Assert.NotNull(colony.OpenPromise);
        colony.Tick();

        Assert.Equal(PromiseState.Kept, colony.Promises[^1].State);
        Assert.True(colony.People[1].Trust > colony.People[2].Trust);
        Assert.True(colony.People[2].Trust > 50);
        Assert.Contains(colony.MoodFactorsOf(colony.People[1]), f => f is { Cause: MoodCause.WordKept, Amount: < 0 });
        Assert.Contains(colony.Chronicle, e => e is { Kind: ChronicleKind.PromiseKept, Promise: PromiseKind.FoodStore, PersonId: 2 });
    }

    [Fact]
    public void A_broken_promise_costs_more_than_an_honest_no()
    {
        var honest = WithRequest(PromiseKind.FoodStore, target: 5000);
        honest.Decide(DilemmaChoice.DeclinePromise);
        Assert.Null(honest.OpenPromise);

        var broken = WithRequest(PromiseKind.FoodStore, target: 5000);
        broken.Decide(DilemmaChoice.MakePromise);
        Assert.Contains(broken.GetAlerts(), a => a is { Kind: AlertKind.PromiseOpen, Target: 5000 });
        broken.RunUntil(() => broken.OpenPromise is null, 6 * GameTime.MinutesPerDay);

        Assert.Equal(PromiseState.Broken, broken.Promises.First(p => p.Kind == PromiseKind.FoodStore).State);
        Assert.True(broken.People[1].Trust < honest.People[1].Trust);
        Assert.True(broken.People[1].Trust < broken.People[2].Trust);
    }

    [Fact]
    public void An_open_promise_survives_a_save()
    {
        var colony = WithRequest(PromiseKind.FoodStore, target: 5000);
        var asked = Reload(colony);
        Assert.Equal((DilemmaKind.Request, colony.Request), (asked.PendingDilemma!.Value, asked.Request));
        asked.Decide(DilemmaChoice.MakePromise);
        Assert.Equal(asked.OpenPromise, Reload(asked).OpenPromise);
    }

    [Fact]
    public void Who_does_not_trust_the_founder_ignores_the_priorities()
    {
        Assert.Equal(ChoiceReason.OwnWill, ReasonWith(trust: 10));
        Assert.Equal(ChoiceReason.PlayerPriority, ReasonWith(trust: 50));

        static ChoiceReason ReasonWith(int trust)
        {
            var colony = Start(day: 30, change: s => s with
            {
                Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Stone] = 0, [ResourceKind.Wood] = 90 },
                People = [.. s.People.Select(p => p with { Trust = trust })],
            });
            colony.SetPriority(Goal.Stone, PriorityLevel.High);
            colony.RunUntil(() => colony.People.Any(p => p.Choice?.Goal == Goal.Stone), 600);
            return colony.People.First(p => p.Choice?.Goal == Goal.Stone).Choice!.Reason;
        }
    }

    [Fact]
    public void A_feast_costs_food_gathers_everyone_and_needs_the_circle()
    {
        var colony = Start(day: 30);
        Assert.Equal(CommandResult.NeedsCircle, colony.CanHoldFeast());

        colony = Start(day: 30, change: WithCircle);
        var food = colony.Stock[ResourceKind.Food];
        Assert.Equal(CommandResult.Ok, colony.HoldFeast());
        Assert.Equal(food - colony.FeastCost, colony.Stock[ResourceKind.Food]);
        colony.RunMinutes(90);
        Assert.True(colony.IsFeasting);
        Assert.All(colony.People.Where(colony.HasMood), p => Assert.True(p.IsTakingTimeOff));
        Assert.Equal(CommandResult.EnoughAlready, colony.CanHoldFeast());
        colony.RunMinutes(200);
        Assert.False(colony.IsFeasting);
    }

    [Fact]
    public void A_tense_and_distrustful_person_steals_and_each_answer_has_a_price()
    {
        var punished = WithTheft();
        var thief = punished.Thief!;
        punished.Decide(DilemmaChoice.Punish);
        Assert.Contains(punished.MoodFactorsOf(thief), f => f is { Cause: MoodCause.Punished, Amount: > 0 });
        Assert.Contains(punished.MemoriesOf(thief), m => m is { IsLasting: true, Entry.Kind: ChronicleKind.Theft });

        var forgiven = WithTheft();
        forgiven.Decide(DilemmaChoice.Forgive);
        Assert.True(forgiven.People.First(p => p.Id == thief.Id).Trust > thief.Trust);
        Assert.True(forgiven.AverageTrust < punished.AverageTrust + 10);

        var opened = WithTheft();
        var food = opened.Stock[ResourceKind.Food];
        opened.Decide(DilemmaChoice.OpenStore);
        Assert.Equal(food - opened.SharedFoodCost, opened.Stock[ResourceKind.Food]);
        Assert.Null(opened.Thief);
    }

    [Fact]
    public void Someone_else_speaks_up_the_next_time()
    {
        var colony = Start(day: 40, change: s => s with
        {
            People = [.. s.People.Select(p => p with { Stress = p.Id == 2 ? 4000 : 1000, Trust = 60 })],
            Promises = [new Promise(PromiseKind.FoodStore, 2, 10, 33, PromiseState.Kept, 30L * GameTime.MinutesPerDay)],
        });
        colony.RunUntil(() => colony.Request is not null, 5 * GameTime.MinutesPerDay);
        Assert.NotEqual(2, colony.Request!.PersonId);
    }

    [Fact]
    public void Nobody_steals_in_a_calm_settlement()
    {
        var colony = Start(day: 30, change: s => s with { People = [.. s.People.Select(p => p with { Stress = 1000, Trust = 80 })] });
        colony.RunMinutes(6 * 60);
        Assert.NotEqual(DilemmaKind.Theft, colony.PendingDilemma);
    }

    [Fact]
    public void Sparing_the_forest_slows_the_axe_and_cutting_stops_regrowth()
    {
        var spared = WithForest(DilemmaChoice.SpareForest);
        var cut = WithForest(DilemmaChoice.CutForest);
        Assert.Equal((DilemmaChoice.SpareForest, DilemmaChoice.CutForest), (spared.ForestPolicy!.Value, cut.ForestPolicy!.Value));

        cut.SetPriority(Goal.Wood, PriorityLevel.Stopped);
        spared.SetPriority(Goal.Wood, PriorityLevel.Stopped);
        var before = Wood(cut);
        cut.RunMinutes(2 * GameTime.MinutesPerDay);
        spared.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Equal(before, Wood(cut));
        Assert.True(Wood(spared) > before);

        cut.RunMinutes(5 * GameTime.MinutesPerDay);
        Assert.Null(cut.ForestPolicy);

        static int Wood(Colony colony) => colony.Nodes.Where(n => n.Kind == NodeKind.Tree).Sum(n => n.Amount);
    }

    [Fact]
    public void Autumn_brings_the_choice_between_work_and_rest()
    {
        var colony = Start(day: 31);
        Assert.Equal(Season.Autumn, colony.Season);
        colony.RunUntil(() => colony.PendingDilemma is not null, 600);
        Assert.Equal(DilemmaKind.Rhythm, colony.PendingDilemma);
        colony.Decide(DilemmaChoice.PushHarder);

        Assert.Equal(DilemmaChoice.PushHarder, colony.WorkRhythm);
        Assert.Contains(colony.MoodFactorsOf(colony.People[1]), f => f.Cause == MoodCause.Pushed);
        colony.RunMinutes(4 * GameTime.MinutesPerDay);
        Assert.Null(colony.WorkRhythm);
    }

    [Fact]
    public void Torches_light_up_at_night_and_cost_wood()
    {
        var colony = Start(day: 30, change: s => s with
        {
            Buildings = [.. s.Buildings, new BuildingSnapshot(90, BuildingKind.Torch, new GridPosition(s.Camp.X + 6, s.Camp.Y), 60, true, null)],
        });
        var torch = colony.Buildings.First(b => b.Kind == BuildingKind.Torch);
        Assert.False(colony.IsTorchLit(torch));
        colony.RunUntilTime(30, 23);
        Assert.True(colony.IsTorchLit(torch));
        Assert.Equal(1, colony.LitTorches);
        colony.RunUntilTime(31, 5);
        Assert.True(colony.IsTorchLit(torch));
        colony.RunUntilTime(31, 7);
        Assert.False(colony.IsTorchLit(torch));

        var dark = Start(day: 30, change: s => s with
        {
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Wood] = 0 },
            Buildings = [.. s.Buildings, new BuildingSnapshot(90, BuildingKind.Torch, new GridPosition(s.Camp.X + 6, s.Camp.Y), 60, true, null)],
        });
        foreach (var goal in new[] { Goal.Wood, Goal.Works })
        {
            dark.SetPriority(goal, PriorityLevel.Stopped);
        }

        dark.RunUntil(() => dark.Events.Any(e => e.Kind == EventKind.TorchesOut), GameTime.MinutesPerDay);
        Assert.Equal(0, dark.LitTorches);
    }

    /// <summary>Assentamento bem suprido às 9 h do dia pedido, com o humor e a confiança já em jogo.</summary>
    internal static Colony Start(int day, Func<ColonySnapshot, ColonySnapshot>? change = null)
    {
        var colony = SettlementTests.StartSettlement(SettlementTests.Plenty.ToDictionary(s => s.Key, _ => 100));
        var rules = colony.Rules with { Visits = colony.Rules.Visits with { FirstDay = 999 } };
        var snapshot = colony.ToSnapshot() with
        {
            Minute = ((day - 1L) * GameTime.MinutesPerDay) + (9 * 60),
            IsMoodKnown = true,
            Decisions =
            [
                new Decision(DilemmaKind.WinterFood, DilemmaChoice.EatWell, 10 * GameTime.MinutesPerDay),
                new Decision(DilemmaKind.Castaways, DilemmaChoice.GiveFood, 12 * GameTime.MinutesPerDay),
            ],
        };
        return Colony.FromSnapshot(rules, colony.Map, change?.Invoke(snapshot) ?? snapshot, TestGame.Scenario);
    }

    private static ColonySnapshot WithCircle(ColonySnapshot s) => s with
    {
        Buildings = [.. s.Buildings, new BuildingSnapshot(91, BuildingKind.Benches, new GridPosition(s.Camp.X + 3, s.Camp.Y + 3), 120, true, null)],
    };

    private static Colony WithRequest(PromiseKind kind, int target) => Start(day: 30, change: s => s with
    {
        PendingDilemma = DilemmaKind.Request,
        Promises = [new Promise(kind, 2, target, 33, PromiseState.Asked, s.Minute)],
    });

    private static Colony WithTheft()
    {
        var colony = Start(day: 28, change: s => s with
        {
            People = [.. s.People.Select(p => p with { Stress = p.Id == 3 ? 9000 : 2000, Trust = p.Id == 3 ? 20 : 50 })],
        });
        colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.Theft, 300);
        Assert.Equal(3, colony.Thief!.Id);
        return Reload(colony);
    }

    private static Colony WithForest(DilemmaChoice choice)
    {
        var colony = Start(day: 28, change: s => s with
        {
            Nodes = [.. s.Nodes.Select(n => n.Kind == NodeKind.Tree ? n with { Amount = 2 } : n)],
        });
        colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.Forest, 300);
        Assert.Equal(CommandResult.Ok, colony.Decide(choice));
        return colony;
    }

    private static Colony Reload(Colony colony) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
