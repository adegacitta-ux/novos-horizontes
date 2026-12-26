using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class ToolTests
{
    [Fact]
    public void The_first_season_brings_tools_and_the_workbench_and_then_comes_the_hunt()
    {
        var colony = TestGame.Start();
        colony.RunUntilTime(1, 13);
        Assert.False(colony.IsCraftingKnown);
        colony.RunUntilTime(1, 14);
        Assert.True(colony.IsCraftingKnown);
        Assert.False(colony.IsAvailable(BuildingKind.Workbench));

        colony.RunUntilTime(3, 6);
        Assert.True(colony.IsAvailable(BuildingKind.Workbench));
        Assert.Equal(Season.Spring, colony.Season);
        Assert.False(colony.IsAvailable(Assignment.Hunt));
        colony.RunUntilTime(4, 7);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.HuntingLearned);
    }

    [Fact]
    public void The_old_axe_doubles_the_work_wears_out_and_breaks()
    {
        var withAxe = StartCrafting();
        var bareHands = StartCrafting(tools: []);
        var tree = NodeKind.Tree;
        foreach (var colony in new[] { withAxe, bareHands })
        {
            var node = colony.Nodes.First(n => n.Kind == tree);
            colony.GatherWithFounder(node.Id);
            colony.RunUntil(() => colony.Founder.StepTarget is null && colony.Founder.Position.DistanceTo(node.Position) <= 1);
            colony.RunMinutes(75);
        }

        Assert.Equal((4, 2), (withAxe.Founder.Cargo?.Amount, bareHands.Founder.Cargo?.Amount));
        Assert.True(withAxe.Founder.Energy > bareHands.Founder.Energy);

        var old = StartCrafting(tools: [new(ToolKind.Axe, 3)]);
        Assert.Contains(old.GetAlerts(), a => a is { Kind: AlertKind.ToolWorn, Tool: ToolKind.Axe });
        old.GatherWithFounder(old.Nodes.First(n => n.Kind == tree).Id);
        old.RunUntil(() => old.Tools.Count == 0);
        Assert.Contains(old.Events, e => e is { Kind: EventKind.ToolBroke, Tool: ToolKind.Axe });
        Assert.Equal(OrderKind.Gather, old.Founder.Order?.Kind);
    }

    [Fact]
    public void One_axe_serves_one_person_at_a_time()
    {
        var colony = StartCrafting();
        colony.Assign(2, Assignment.Wood);
        colony.Assign(3, Assignment.Wood);
        colony.RunUntil(() => colony.Stock[ResourceKind.Wood] > 20);
        Assert.Single(colony.Tools, t => t.Kind == ToolKind.Axe);
        Assert.Contains(colony.Tools[0].HolderId, new int?[] { null, 2, 3 });

        colony.Assign(2, Assignment.None);
        colony.Assign(3, Assignment.None);
        colony.RunUntil(() => colony.Tools[0].HolderId is null);
    }

    [Fact]
    public void Crafting_needs_the_day_the_material_and_for_a_rod_the_workbench()
    {
        Assert.Equal(CommandResult.NotAvailableYet, TestGame.Start().Craft(ToolKind.Axe));
        Assert.Equal(CommandResult.NotEnoughWood, StartCrafting(wood: 0).Craft(ToolKind.Bucket));
        Assert.Equal(CommandResult.NotEnoughStone, StartCrafting(wood: 10, stone: 0).Craft(ToolKind.Axe));
        Assert.Equal(CommandResult.NeedsWorkbench, StartCrafting().Craft(ToolKind.FishingRod));

        var colony = StartCrafting(wood: 20, stone: 20);
        Assert.Equal(CommandResult.Ok, colony.Craft(ToolKind.Hammer));
        Assert.Equal(CommandResult.Ok, colony.Craft(ToolKind.Bucket));
        Assert.Equal(14, colony.Stock[ResourceKind.Wood]);

        // Interrompido, o fundador volta à fabricação quando o jogador pede.
        colony.MoveFounder(new(24, 21));
        colony.RunMinutes(30);
        Assert.Equal(CommandResult.Ok, colony.CraftWithFounder());
        colony.RunUntil(() => colony.CraftJobs.Count == 0);
        Assert.Equal(CommandResult.NothingToDo, colony.CraftWithFounder());
        Assert.Contains(colony.Tools, t => t.Kind == ToolKind.Hammer);
        Assert.Contains(colony.Tools, t => t.Kind == ToolKind.Bucket);
    }

    [Fact]
    public void Fishing_needs_a_rod_and_feeds_the_group()
    {
        var colony = StartCrafting(wood: 30, stone: 20);
        var spot = colony.Nodes.First(n => n.Kind == NodeKind.FishSpot);
        Assert.Equal(CommandResult.NeedsTool, colony.GatherWithFounder(spot.Id));
        Assert.Equal(CommandResult.NotAvailableYet, colony.Assign(2, Assignment.Fish));

        colony.Place(BuildingKind.Workbench, new(22, 20));
        colony.UseBuildingWithFounder(colony.Buildings.First(b => b.Kind == BuildingKind.Workbench).Id);
        colony.RunUntil(() => colony.HasWorkbench);
        Assert.Equal(CommandResult.Ok, colony.Craft(ToolKind.FishingRod));
        colony.RunUntil(() => colony.Tools.Any(t => t.Kind == ToolKind.FishingRod));

        Assert.Equal(CommandResult.Ok, colony.Assign(2, Assignment.Fish));
        colony.RunUntil(() => colony.People[1].Cargo is { Resource: ResourceKind.Food, Amount: > 0 });
        Assert.All(
            colony.Nodes.Where(n => n.Kind == NodeKind.FishSpot),
            n => Assert.Equal(TerrainType.Water, colony.Map.GetTerrain(n.Position)));
        Assert.All(
            colony.Nodes.Where(n => n.Kind == NodeKind.FishSpot),
            n => Assert.NotNull(Pathfinder.Find(colony.Map, colony.Camp, p => p.DistanceTo(n.Position) <= 1)));
    }

    [Fact]
    public void Tools_survive_saving_and_old_saves_receive_what_they_lack()
    {
        var colony = StartCrafting(wood: 20, stone: 20);
        colony.Craft(ToolKind.Hammer);
        colony.Assign(2, Assignment.Wood);
        colony.RunMinutes(70);
        var json = SaveFile.Serialize(colony.ToSnapshot());
        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(json), TestGame.Scenario);
        Assert.Equal(json, SaveFile.Serialize(loaded.ToSnapshot()));

        var before = colony.ToSnapshot();
        var old = before with
        {
            Tools = null,
            Stock = before.Stock.Where(s => s.Key != ResourceKind.Stone).ToDictionary(),
            Nodes = [.. before.Nodes.Where(n => n.Kind is not (NodeKind.Boulder or NodeKind.FishSpot))],
        };
        var upgraded = Colony.FromSnapshot(colony.Rules, colony.Map, old, TestGame.Scenario);
        Assert.Equal(TestGame.Scenario.Tools.Count, upgraded.Tools.Count);
        Assert.Equal(0, upgraded.Stock[ResourceKind.Stone]);
        Assert.Equal(colony.Nodes.Count, upgraded.Nodes.Count);
        Assert.Equal(upgraded.Nodes.Count, upgraded.Nodes.Select(n => n.Id).Distinct().Count());
    }

    [Fact]
    public void Guide_leads_from_stone_to_fishing()
    {
        var colony = StartCrafting(tools: [], stone: 0);
        colony.Assign(2, Assignment.Water);
        colony.Place(BuildingKind.Tent, new(18, 21));
        colony.Place(BuildingKind.Storehouse, new(20, 18));
        var seen = new List<ObjectiveKind>();
        for (var i = 0; i < 6 * GameTime.MinutesPerDay && !seen.Contains(ObjectiveKind.GoFishing); i++)
        {
            colony.Tick();
            if (Guide.Next(colony)?.Kind is not { } step || seen.LastOrDefault() == step)
            {
                continue;
            }

            seen.Add(step);
            _ = step switch
            {
                ObjectiveKind.GetFood => colony.Assign(3, Assignment.Food),
                ObjectiveKind.FinishTent => colony.UseBuildingWithFounder(colony.TentOf(colony.Founder)!.Id),
                ObjectiveKind.GetStone => colony.Assign(4, Assignment.Stone),
                ObjectiveKind.CraftAxe => colony.Craft(ToolKind.Axe),
                ObjectiveKind.PlaceWorkbench => colony.Place(BuildingKind.Workbench, new(22, 20)),
                ObjectiveKind.CraftRod => colony.Craft(ToolKind.FishingRod),
                _ => CommandResult.Ok,
            };
        }

        Assert.Contains(ObjectiveKind.CraftAxe, seen);
        Assert.Contains(ObjectiveKind.FinishWorkbench, seen);
        Assert.Contains(ObjectiveKind.CraftRod, seen);
        Assert.Equal(ObjectiveKind.GoFishing, seen[^1]);
        colony.Assign(4, Assignment.Fish);
        Assert.NotEqual(ObjectiveKind.GoFishing, Guide.Next(colony)?.Kind);
    }

    /// <summary>Partida em que tudo já está liberado no primeiro dia.</summary>
    private static Colony StartCrafting(int wood = 0, int stone = 10, IReadOnlyList<ScenarioTool>? tools = null)
    {
        var rules = TestGame.Rules with
        {
            CraftingDay = 1,
            CraftingHour = 6,
            Buildings = TestGame.Rules.Buildings.ToDictionary(b => b.Key, b => b.Value with { AvailableDay = 1 }),
        };
        var stock = new Dictionary<ResourceKind, int>(TestGame.Scenario.Stock)
        {
            [ResourceKind.Wood] = wood == 0 && tools is { Count: 0 } && stone == 0 ? 40 : wood,
            [ResourceKind.Stone] = stone,
        };
        return Colony.Start(rules, TestGame.Map, TestGame.Scenario with
        {
            Stock = stock,
            Tools = tools ?? TestGame.Scenario.Tools,
        });
    }
}
