using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using static NovosHorizontes.Domain.Tests.Survival.VillageTests;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O que a vila grande gasta a mais: fogo em cada casa, roupa que puí, conserto conforme a moradia e praga.</summary>
public class ConsumptionTests
{
    private const int Many = 17;
    private const int Few = 16;
    private const int Spring = 25;
    private const int Autumn = 31;
    private const int Winter = 34;

    private static readonly ConsumptionRule Rule = TestGame.Rules.Consumption;

    [Fact]
    public void Nothing_changes_while_everyone_fits_around_one_fire()
    {
        var colony = Village(Few);
        colony.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.False(colony.AreHearthsKnown);
        Assert.Equal(0, colony.HearthWoodPerNight);
        Assert.Equal(colony.FirewoodPerNight, colony.WoodForTonight);
        Assert.DoesNotContain(colony.FlowsOf(ResourceKind.Wood, 10), f => f.Flow == StockFlow.Hearths);
    }

    [Fact]
    public void A_village_past_the_circle_is_told_days_before_the_homes_burn_wood()
    {
        var colony = Village(Many, Autumn);
        colony.RunUntilTime(Autumn + 1, 7);
        var told = Assert.Single(colony.Events, e => e.Kind == EventKind.HearthsLearned);
        Assert.Equal(colony.HearthsFromDay, told.Amount);
        Assert.Equal(colony.Time.Day + Rule.Hearths.WarnDays, told.Amount);
        Assert.Equal(colony.FirewoodPerNight, colony.WoodForTonight);
        Assert.True(colony.HearthWoodPerNight > 0, "A meta de madeira já conta com o fogo que vem.");

        colony = Reload(colony);
        colony.RunUntilTime(told.Amount, 19);
        Assert.DoesNotContain(colony.FlowsOf(ResourceKind.Wood, 10), f => f.Flow == StockFlow.Hearths);
        Assert.Equal(colony.FirewoodPerNight + colony.HearthWoodPerNight, colony.WoodForTonight);
        var expected = colony.HearthWoodPerNight;
        colony.RunMinutes(61);
        Assert.Equal(expected, colony.FlowsOf(ResourceKind.Wood, 1).Single(f => f.Flow == StockFlow.Hearths).Amount);
        Assert.DoesNotContain(colony.People, colony.IsHomeDark);
    }

    [Fact]
    public void Without_wood_the_weakest_get_fire_first_and_the_others_sleep_badly()
    {
        var colony = WithHearths(Winter, s => s with
        {
            People = [.. s.People.Select((p, i) => i == s.People.Count - 1 ? p with { Health = 3000 } : p)],
            Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Stopped),
        });
        var home = colony.TentOf(colony.People[^1])!;
        colony = With(colony, s => s with { Stock = Wood(s, colony.FirewoodPerNight + colony.HearthWoodFor(home, Season.Winter)) });

        // De dia, o aviso diz quantas casas ficam sem.
        colony.RunMinutes(60);
        var homes = colony.Buildings.Count(b => b.Kind == BuildingKind.Tent);
        var alert = Assert.Single(colony.GetAlerts(), a => a.Kind == AlertKind.NotEnoughHearthWood);
        Assert.Equal((homes - 1, colony.WoodForTonight), (alert.Amount, alert.Target));

        colony.RunUntilTime(colony.Time.Day, 23);
        Assert.False(colony.IsHomeDark(colony.People[^1]));
        Assert.True(colony.IsFireLit, "As casas não tomam a lenha da fogueira.");
        var dark = colony.People.Where(colony.IsHomeDark).ToList();
        Assert.Equal(homes - 1, dark.Count);
        Assert.Equal(homes - 1, Assert.Single(colony.Events, e => e.Kind == EventKind.HearthsOut).Amount);

        colony = Reload(colony);
        colony.RunUntilTime(colony.Time.Day + 1, 5);
        var cold = colony.People.Single(p => p.Id == dark[^1].Id);
        Assert.True(colony.IsHomeDark(cold));
        var lit = colony.People[^1];
        Assert.True(cold.GetNeed(NeedKind.Shelter).Value < lit.GetNeed(NeedKind.Shelter).Value);
        colony.RunUntilTime(colony.Time.Day, 9);
        Assert.Contains(colony.MoodFactorsOf(colony.People.First(p => !p.IsFounder && colony.IsHomeDark(p))), f => f is { Cause: MoodCause.ColdHearth, Amount: > 0 });
        Assert.All(colony.People, p => Assert.True(p.IsAlive, "Uma noite sem fogo não mata."));
    }

    [Fact]
    public void Wood_that_arrives_during_the_night_lights_the_dark_homes()
    {
        var colony = WithHearths(Spring, s => s with
        {
            Stock = Wood(s, 0),
            Priorities = new Dictionary<Goal, PriorityLevel>(s.Priorities) { [Goal.Wood] = PriorityLevel.Stopped },
        });
        colony.RunUntilTime(colony.Time.Day, 21);
        Assert.Contains(colony.People, colony.IsHomeDark);
        colony = With(colony, s => s with { Stock = Wood(s, 100) });
        colony.RunMinutes(61);
        Assert.DoesNotContain(colony.People, colony.IsHomeDark);
    }

    [Fact]
    public void A_better_home_burns_less_and_costs_more_to_mend()
    {
        var stages = new[] { HomeStage.Tent, HomeStage.Cabin, HomeStage.House };
        var colony = Village(Many, change: s => s with
        {
            Buildings = [.. s.Buildings.Select(b => b.Kind == BuildingKind.Tent && b.Id is >= 200 and < 203 ? b with { Stage = stages[b.Id - 200], Condition = 40 } : b)],
        });
        var homes = Enumerable.Range(200, 3).Select(id => colony.Buildings.Single(b => b.Id == id)).ToList();
        var wood = homes.Select(b => colony.HearthWoodFor(b, Season.Winter)).ToList();
        Assert.True(wood[0] > wood[1] && wood[1] > wood[2]);
        Assert.Equal(0, colony.HearthWoodFor(homes[0], Season.Summer));

        Assert.True(colony.RepairOf(homes[2]).Minutes > colony.RepairOf(homes[1]).Minutes && colony.RepairOf(homes[1]).Minutes > colony.RepairOf(homes[0]).Minutes);
        Assert.Equal((colony.Rules.Upkeep.WoodCost, 0), (colony.RepairOf(homes[0]).WoodCost, colony.RepairOf(homes[0]).StoneCost));
        Assert.True(colony.RepairOf(homes[2]).StoneCost > 0);
        colony.RunUntil(() => colony.Buildings.Single(b => b.Id == 202).Condition == 100, 2 * GameTime.MinutesPerDay);
        Assert.Contains(colony.FlowsOf(ResourceKind.Stone, 3), f => f.Flow == StockFlow.Repairs);
    }

    [Fact]
    public void Clothes_start_to_wear_after_the_hearths_and_are_mended_with_hide()
    {
        var colony = WithHearths(Spring, WithCoats);
        Assert.False(colony.AreClothesWearing);
        colony.RunUntilTime(Spring + Rule.Clothes.DaysAfterHearths, 7);
        Assert.True(colony.AreClothesWearing);
        Assert.Single(colony.Events, e => e.Kind == EventKind.ClothesLearned);

        // Ninguém é pego de surpresa: no dia do aviso, nenhuma pede remendo ainda.
        var coats = colony.Tools.Where(t => t.Kind == ToolKind.Coat).ToList();
        Assert.Equal(Many, coats.Count);
        Assert.All(coats, t => Assert.False(colony.NeedsMending(t)));
        Assert.True(coats.Select(t => t.UsesLeft).Distinct().Count() > 5, "Cada roupa tem a sua idade.");

        var owner = coats[3].HolderId;
        colony = With(colony, s => s with
        {
            Tools = [.. s.Tools!.Select(t => t.Id == coats[3].Id ? t with { UsesLeft = 60 } : t)],
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Hide] = 1 },
        });
        var person = colony.People.Single(p => p.Id == owner);
        Assert.Contains(colony.MoodFactorsOf(person), f => f.Cause == MoodCause.WornClothes);
        Assert.Equal(1, Assert.Single(colony.GetAlerts(), a => a.Kind == AlertKind.ClothesWorn).Amount);
        colony.RunUntil(() => !colony.NeedsMending(colony.Tools.Single(t => t.Id == coats[3].Id)), 2 * GameTime.MinutesPerDay);
        Assert.Equal(owner, colony.Tools.Single(t => t.Id == coats[3].Id).HolderId);
        Assert.Contains(colony.FlowsOf(ResourceKind.Hide, 3), f => f.Flow == StockFlow.Tools);
    }

    [Fact]
    public void A_coat_nobody_mends_is_lost_one_day()
    {
        var colony = WithHearths(Spring, s => WithCoats(s) with
        {
            ClothesDay = Spring,
            Priorities = new Dictionary<Goal, PriorityLevel>(s.Priorities) { [Goal.Works] = PriorityLevel.Stopped },
        });
        var id = colony.CoatOf(colony.People[4])!.Id;
        colony = With(colony, s => s with { Tools = [.. s.Tools!.Select(t => t.Id == id ? t with { UsesLeft = 3 } : t)] });
        Assert.Equal(ShortageCause.Stopped, Assert.Single(colony.GetAlerts(), a => a.Kind == AlertKind.ClothesWorn).Cause);
        colony.RunUntil(() => colony.Tools.All(t => t.Id != id), 6 * GameTime.MinutesPerDay);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.ToolBroke, Tool: ToolKind.Coat });
        Assert.False(colony.HasCoat(colony.People[4]));
    }

    [Theory]
    [InlineData(PriorityLevel.Normal)]
    [InlineData(PriorityLevel.Stopped)]
    public void The_pest_warns_before_it_hurts_and_only_spreads_if_nobody_picks_it(PriorityLevel priority)
    {
        var colony = Infested(priority);
        var found = Assert.Single(colony.Events, e => e.Kind == EventKind.PestFound);
        var field = colony.Buildings.Single(b => b.Id == found.BuildingId);
        Assert.DoesNotContain(field.Crop!.Notes, n => n.Cause == CropCause.Pest);
        Assert.Equal(FarmTask.Pick, colony.FarmTaskOf(field));
        Assert.Contains(colony.GetAlerts(), a => a is { Kind: AlertKind.FieldWaiting, Farm: FarmTask.Pick });

        colony = Reload(colony);
        colony.RunUntilTime(colony.Time.Day + 3, 7);
        var sick = colony.Buildings.Count(b => b.Crop?.Pest > 0 || b.Crop?.Notes.Any(n => n.Cause == CropCause.Pest) == true);
        var lost = -colony.Buildings.Where(b => b.Crop is not null).SelectMany(b => b.Crop!.Notes).Where(n => n.Cause == CropCause.Pest).Sum(n => n.Change);
        if (priority == PriorityLevel.Normal)
        {
            Assert.Equal(1, sick);
            Assert.InRange(lost, 0, 5);
        }
        else
        {
            Assert.True(sick > 1, "Largada, ela passa para o canteiro do lado.");
            Assert.True(lost > 20, $"Perdeu só {lost}.");
        }
    }

    [Fact]
    public void The_pest_never_comes_to_a_small_village()
    {
        var colony = Village(Few, change: s => WithFields(s, 5, CropStage.Growing), rules: AlwaysPest);
        colony.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.All(colony.Buildings.Where(b => b.Crop is not null), b => Assert.Equal(0, b.Crop!.Pest));
    }

    private static Colony Infested(PriorityLevel priority)
    {
        var colony = Village(Many, change: s => WithFields(s, 6, CropStage.Growing) with
        {
            HearthsDay = 1,
            Priorities = new Dictionary<Goal, PriorityLevel>(s.Priorities) { [Goal.Fields] = priority },
        }, rules: AlwaysPest);
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.PestFound), 2 * GameTime.MinutesPerDay);
        return colony;
    }

    private static GameRules AlwaysPest(GameRules rules) =>
        rules with { Consumption = rules.Consumption with { Pest = rules.Consumption.Pest with { StartPercent = 100 } } };

    /// <summary>A vila grande que já conhece o fogo em cada casa, no dia em que ele começa a gastar.</summary>
    private static Colony WithHearths(int day, Func<ColonySnapshot, ColonySnapshot>? change = null) =>
        Village(Many, day, s => (change?.Invoke(s) ?? s) with { HearthsDay = day - Rule.Hearths.WarnDays });

    private static ColonySnapshot WithCoats(ColonySnapshot s) => s with
    {
        Tools = [.. s.Tools!.Where(t => t.Kind != ToolKind.Coat), .. s.People.Select((p, i) => new ToolSnapshot(900 + i, ToolKind.Coat, 1, p.Id))],
        Buildings = [.. s.Buildings, new BuildingSnapshot(291, BuildingKind.Workbench, new(s.Camp.X + 2, s.Camp.Y + 3), 999, true)],
        NextToolId = 990,
    };

    private static Dictionary<ResourceKind, int> Wood(ColonySnapshot s, int amount) => new(s.Stock) { [ResourceKind.Wood] = amount };

    private static Colony With(Colony colony, Func<ColonySnapshot, ColonySnapshot> change) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, change(colony.ToSnapshot()), TestGame.Scenario);
}
