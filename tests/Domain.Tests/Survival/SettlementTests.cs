using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class SettlementTests
{
    [Fact]
    public void Residents_choose_their_own_work_only_after_the_camp_becomes_a_settlement()
    {
        var colony = TestGame.Start();
        colony.Assign(2, Assignment.Water);
        Assert.Equal(CommandResult.NotAvailableYet, colony.SetPriority(Goal.Food, PriorityLevel.High));

        colony = StartSettlement(stock: []);

        Assert.Contains(colony.Events, e => e.Kind == EventKind.SettlementFounded);
        Assert.Equal(CommandResult.ChoosesAlone, colony.Assign(2, Assignment.Water));
        Assert.Equal(CommandResult.Ok, colony.SetPriority(Goal.Food, PriorityLevel.High));
    }

    [Fact]
    public void A_save_from_before_the_settlement_becomes_one_when_loaded_late()
    {
        var colony = StartSettlement([]);
        var old = colony.ToSnapshot() with
        {
            IsSettlement = false,
            People = [.. colony.ToSnapshot().People.Select(p => p with { Aptitudes = null, Choice = null })],
        };
        var loaded = Colony.FromSnapshot(colony.Rules, TestGame.Map, old, TestGame.Scenario);
        loaded.Tick();

        Assert.True(loaded.IsSettlement);
        Assert.Equal(TestGame.Scenario.People[1].Aptitudes, loaded.People[1].Aptitudes);
    }

    [Fact]
    public void Most_people_go_to_what_is_running_out_and_say_why()
    {
        var colony = StartSettlement(new() { [ResourceKind.Water] = 2, [ResourceKind.Food] = 30, [ResourceKind.Wood] = 24, [ResourceKind.Stone] = 8 });
        colony.RunMinutes(60);

        var choice = colony.People.First(p => p.Choice?.Goal == Goal.Water).Choice!;
        Assert.Equal(ChoiceReason.Shortage, choice.Reason);
        Assert.True(colony.WorkersOn(Goal.Water) > colony.WorkersOn(Goal.Food));
    }

    [Fact]
    public void Each_one_takes_the_work_that_suits_them()
    {
        var colony = StartSettlement(new() { [ResourceKind.Water] = 40, [ResourceKind.Food] = 15, [ResourceKind.Stone] = 8 });
        colony.RunMinutes(60);

        var ana = colony.People.First(p => p.Name == "Ana");
        var bento = colony.People.First(p => p.Name == "Bento");
        Assert.Equal((SkillKind.Nature, Goal.Food), (colony.TalentOf(ana), ana.Choice!.Goal));
        Assert.Equal((SkillKind.Strength, Goal.Wood), (colony.TalentOf(bento), bento.Choice!.Goal));
        Assert.True(bento.Choice.IsTalented);
    }

    [Fact]
    public void The_player_steers_the_group_with_priorities()
    {
        var colony = StartSettlement(new() { [ResourceKind.Water] = 40, [ResourceKind.Food] = 25, [ResourceKind.Stone] = 8 });
        var (food, wood) = (colony.TargetOf(Goal.Food), colony.TargetOf(Goal.Wood));
        colony.SetPriority(Goal.Wood, PriorityLevel.High);
        colony.SetPriority(Goal.Food, PriorityLevel.Stopped);
        Assert.True(colony.TargetOf(Goal.Wood) > wood && food > 0 && colony.TargetOf(Goal.Food) == 0);

        colony.RunMinutes(120);
        Assert.Equal(0, colony.WorkersOn(Goal.Food));
        Assert.Contains(colony.People, p => p.Choice is { Goal: Goal.Wood, Reason: ChoiceReason.PlayerPriority });
    }

    [Fact]
    public void Stock_targets_follow_the_population()
    {
        var colony = StartSettlement([]);
        var snapshot = colony.ToSnapshot();
        var fewer = Colony.FromSnapshot(colony.Rules, TestGame.Map, snapshot with { People = [.. snapshot.People.Take(2)] });

        Assert.Equal(colony.TargetOf(Goal.Water), 2 * fewer.TargetOf(Goal.Water));
    }

    [Fact]
    public void With_the_targets_met_people_gather_around_the_fire()
    {
        var colony = StartSettlement(Plenty);
        colony.RunMinutes(120);

        var residents = colony.People.Where(p => !p.IsFounder).ToList();
        Assert.All(residents, p => Assert.Null(p.Choice));
        Assert.All(residents, p => Assert.InRange(p.Position.DistanceTo(colony.Camp), 1, 2));
        Assert.Equal(residents.Count, residents.Select(p => p.Position).Distinct().Count());
    }

    [Fact]
    public void The_group_does_not_chase_the_same_few_berries()
    {
        // Falta pouca comida, e cada arbusto tem uma fruta só.
        var colony = StartSettlement(new() { [ResourceKind.Water] = 40, [ResourceKind.Food] = 34, [ResourceKind.Wood] = 24, [ResourceKind.Stone] = 8 });
        var snapshot = colony.ToSnapshot();
        colony = Colony.FromSnapshot(colony.Rules, TestGame.Map, snapshot with
        {
            Nodes = [.. snapshot.Nodes.Select(n => n.Kind == NodeKind.BerryBush ? n with { Amount = 1 } : n)],
        });
        for (var i = 0; i < 300; i++)
        {
            colony.Tick();
            var targets = colony.People.Where(p => p.Order?.Kind == OrderKind.Gather).GroupBy(p => p.Order!.TargetId!.Value);
            Assert.All(
                targets.Where(t => colony.Nodes.First(n => n.Id == t.Key).Kind == NodeKind.BerryBush), t => Assert.Single(t));
        }
    }

    [Fact]
    public void Practice_makes_people_better()
    {
        var colony = StartSettlement(new() { [ResourceKind.Water] = 40, [ResourceKind.Food] = 48, [ResourceKind.Stone] = 8 });
        var bento = colony.People.First(p => p.Name == "Bento");
        var before = colony.SkillPercent(bento, SkillKind.Strength);
        colony.RunUntil(() => colony.SkillPercent(bento, SkillKind.Strength) > before, 6 * GameTime.MinutesPerDay);

        Assert.True(colony.SkillPercent(bento, SkillKind.Strength)
            <= 100 + bento.Aptitudes[SkillKind.Strength] + colony.Rules.Settlement.MaxPracticePercent);
    }

    [Fact]
    public void Skill_speeds_the_work_up()
    {
        // As mesmas duas pessoas, com e sem jeito para a madeira.
        Assert.True(WoodAfterADay(30) > WoodAfterADay(-30));

        static int WoodAfterADay(int strength)
        {
            var colony = StartSettlement(
                new() { [ResourceKind.Water] = 40, [ResourceKind.Food] = 48, [ResourceKind.Stone] = 8 },
                new Dictionary<SkillKind, int> { [SkillKind.Strength] = strength });
            colony.SetPriority(Goal.Wood, PriorityLevel.High);
            colony.RunMinutes(5 * 60);
            return colony.Stock[ResourceKind.Wood] + colony.People.Where(p => p.Cargo?.Resource == ResourceKind.Wood).Sum(p => p.Cargo!.Value.Amount);
        }
    }

    [Theory]
    [InlineData(PriorityLevel.Stopped, ShortageCause.Stopped)]
    [InlineData(PriorityLevel.Normal, ShortageCause.BeingSolved)]
    public void A_shortage_is_announced_early_with_its_cause(PriorityLevel level, ShortageCause cause)
    {
        var colony = StartSettlement(new(Plenty) { [ResourceKind.Food] = 9 });
        colony.SetPriority(Goal.Food, level);
        colony.RunMinutes(30);

        var alert = Assert.Single(colony.GetAlerts(), a => a.Kind == AlertKind.RunningOut);
        Assert.Equal((ResourceKind.Food, cause), (alert.Resource, alert.Cause));
        Assert.DoesNotContain(colony.GetAlerts(), a => a.Kind == AlertKind.PersonInDanger);
    }

    [Fact]
    public void The_last_tool_of_a_kind_is_replaced_before_it_breaks()
    {
        var colony = StartSettlement(Plenty);
        var snapshot = colony.ToSnapshot();
        colony = Colony.FromSnapshot(colony.Rules with { CraftingDay = 1 }, TestGame.Map, snapshot with
        {
            Tools = [new ToolSnapshot(1, ToolKind.Axe, 5)],
        });
        colony.RunMinutes(6 * 60);

        Assert.Equal(2, colony.Tools.Count(t => t.Kind == ToolKind.Axe));
    }

    [Fact]
    public void Saving_in_the_middle_does_not_change_what_happens()
    {
        var colony = StartSettlement(new() { [ResourceKind.Water] = 10, [ResourceKind.Food] = 10 });
        colony.SetPriority(Goal.Wood, PriorityLevel.High);
        colony.RunMinutes(200);
        var saved = SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot()));
        var loaded = Colony.FromSnapshot(colony.Rules, TestGame.Map, saved, TestGame.Scenario);
        colony.RunMinutes(1500);
        loaded.RunMinutes(1500);

        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    /// <summary>Com ferramentas, o grupo atravessa dois anos sem nenhuma ordem e sem ninguém em perigo.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void An_equipped_settlement_runs_without_orders(int seed)
    {
        var colony = WinterTests.PlayUntilWinter(seed, hasFirewood: true, hasCoats: true);
        while (colony.Time.Day < 38)
        {
            if (colony.PendingDilemma is { } dilemma)
            {
                colony.Decide(dilemma == DilemmaKind.WinterFood ? DilemmaChoice.EatWell : DilemmaChoice.Welcome);
            }

            colony.Tick();
            if (colony.IsSettlement && colony.Time is { Minute: 0, Day: < 20 })
            {
                Equip(colony);
            }

            Assert.All(colony.People, p => Assert.True(p.IsAlive, $"{p.Name} morreu no dia {colony.Time.Day}."));
            Assert.True(colony.Time.Day < 16 || colony.Stock[ResourceKind.Food] > 0 && colony.Stock[ResourceKind.Water] > 0);
        }
    }

    internal static Dictionary<ResourceKind, int> Plenty => new()
    {
        [ResourceKind.Water] = 40,
        [ResourceKind.Food] = 40,
        [ResourceKind.Wood] = 40,
        [ResourceKind.Stone] = 40,
    };

    private static void Equip(Colony colony)
    {
        colony.Place(BuildingKind.Workbench, new(22, 19));
        foreach (var kind in new[] { ToolKind.Axe, ToolKind.FishingRod, ToolKind.Bucket, ToolKind.Basket, ToolKind.Spear, ToolKind.Hammer })
        {
            if (colony.Tools.All(t => t.Kind != kind) && colony.CraftJobs.All(j => j.Kind != kind))
            {
                colony.Craft(kind);
            }
        }
    }

    /// <summary>Assentamento desde o primeiro minuto, com as barracas prontas.</summary>
    internal static Colony StartSettlement(Dictionary<ResourceKind, int> stock, IReadOnlyDictionary<SkillKind, int>? aptitudes = null)
    {
        var rules = TestGame.Rules with { Settlement = TestGame.Rules.Settlement with { StartDay = 1 } };
        var scenario = TestGame.Scenario with
        {
            Stock = stock,
            People = [.. TestGame.Scenario.People.Select(p => p with { Aptitudes = aptitudes ?? p.Aptitudes })],
        };
        var snapshot = Colony.Start(rules, TestGame.Map, scenario).ToSnapshot();
        var colony = Colony.FromSnapshot(rules, TestGame.Map, snapshot with
        {
            NextBuildingId = 5,
            Minute = snapshot.Minute + GameTime.MinutesPerDay,
            Buildings =
            [
                .. snapshot.People.Select(p => new BuildingSnapshot(p.Id, BuildingKind.Tent, new(16 + p.Id, 17), 90, true, p.Id)),
            ],
        });
        colony.Tick();
        return colony;
    }
}
