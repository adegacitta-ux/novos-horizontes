using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O suporte das ferramentas e o conserto na bancada. Ver docs/EQUIPMENT_AND_SHARED_INVENTORY.md.</summary>
public class ToolRackTests
{
    private const int AxeId = 1;
    private static readonly GridPosition Bench = new(19, 23);

    [Fact]
    public void Who_works_fetches_the_tool_and_brings_it_back()
    {
        var colony = Start([new(AxeId, ToolKind.Axe, 200)], hasBench: true);
        Assert.Equal(Bench, colony.ToolPlace);
        Assert.Single(colony.ToolsOnRack);

        Assert.Equal(CommandResult.Ok, colony.Assign(2, Assignment.Wood));
        var ana = colony.People[1];
        colony.RunUntil(() => colony.ToolBeingFetchedBy(ana) is not null);

        // Até chegar lá, o machado continua no suporte e já não serve a mais ninguém.
        Assert.Null(colony.ToolOf(ana));
        Assert.Single(colony.ToolsOnRack);
        Assert.Equal(ana.Id, colony.Tools[0].HolderId);

        colony.RunUntil(() => colony.ToolOf(ana) is not null);
        Assert.True(ana.Position.DistanceTo(colony.ToolPlace) <= 1);
        Assert.Empty(colony.ToolsOnRack);

        colony.RunUntil(() => ana.Position.DistanceTo(colony.ToolPlace) > 2 && colony.ToolOf(ana) is not null);
        colony.Assign(2, Assignment.None);
        Assert.Empty(colony.ToolsOnRack);
        colony.RunUntil(() => colony.ToolsOnRack.Any());
        Assert.True(ana.Position.DistanceTo(colony.ToolPlace) <= 2);
        Assert.Null(colony.Tools[0].HolderId);
    }

    [Fact]
    public void Without_a_workbench_the_rack_stands_by_the_fire()
    {
        var colony = Start([new(AxeId, ToolKind.Axe, 200)], hasBench: false);
        Assert.Equal(colony.Camp, colony.ToolPlace);
        Assert.Equal(CommandResult.NeedsWorkbench, colony.CanMend());
    }

    [Fact]
    public void Mending_costs_less_than_a_new_one_and_makes_it_like_new()
    {
        var rule = TestGame.Rules.Tools[ToolKind.Axe];
        var worn = (rule.Uses * TestGame.Rules.Mending.BelowPercent / 100) - 1;
        var colony = Start([new(AxeId, ToolKind.Axe, worn)], hasBench: true);
        var (wood, stone) = colony.MendingCost(ToolKind.Axe);
        Assert.True(wood + stone > 0 && wood <= rule.WoodCost && stone <= rule.StoneCost && wood + stone < rule.WoodCost + rule.StoneCost);

        var before = (colony.Stock[ResourceKind.Wood], colony.Stock[ResourceKind.Stone]);
        Assert.Equal(CommandResult.Ok, colony.MendWithFounder());
        colony.RunUntil(() => colony.Tools[0].MendWork > 0);
        Assert.Equal((before.Item1 - wood, before.Item2 - stone), (colony.Stock[ResourceKind.Wood], colony.Stock[ResourceKind.Stone]));

        // Salvar no meio do conserto não cobra de novo nem perde o que foi feito.
        colony.RunMinutes(3);
        var again = Load(colony.ToSnapshot());
        Assert.Equal(colony.Tools[0].MendWork, again.Tools[0].MendWork);
        again.RunUntil(() => again.Tools[0].UsesLeft == rule.Uses);
        Assert.Equal(before.Item1 - wood, again.Stock[ResourceKind.Wood]);
        Assert.Equal(0, again.Tools[0].MendWork);
        Assert.Equal(CommandResult.NothingToDo, again.CanMend());
    }

    [Fact]
    public void Mending_waits_for_wear_and_for_material()
    {
        Assert.Equal(CommandResult.NothingToDo, Start([new(AxeId, ToolKind.Axe, TestGame.Rules.Tools[ToolKind.Axe].Uses)], hasBench: true).CanMend());
        var poor = Start([new(AxeId, ToolKind.Axe, 5)], hasBench: true, wood: 0, stone: 0);
        Assert.Contains(poor.CanMend(), new[] { CommandResult.NotEnoughWood, CommandResult.NotEnoughStone });
        Assert.NotEqual(CommandResult.Ok, poor.MendWithFounder());
    }

    [Fact]
    public void A_worker_mends_the_axe_before_it_breaks()
    {
        var colony = Start([new(AxeId, ToolKind.Axe, 45)], hasBench: true);
        Assert.Equal(CommandResult.Ok, colony.Assign(2, Assignment.Wood));
        colony.RunUntil(() => colony.Tools[0].UsesLeft > 100);
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.ToolBroke);
    }

    [Fact]
    public void A_tool_in_a_save_from_before_the_rack_is_simply_free()
    {
        var colony = Start([new(AxeId, ToolKind.Axe, 90, 2)], hasBench: true);
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.Null(colony.Tools[0].HolderId);
    }

    [Fact]
    public void The_circle_arrives_on_the_eighth_day() =>
        Assert.Equal(8, TestGame.Rules.Buildings[BuildingKind.Benches].AvailableDay);

    private static Colony Start(ToolSnapshot[] tools, bool hasBench, int wood = 15, int stone = 20)
    {
        var snapshot = TestGame.Start().ToSnapshot();
        return Load(snapshot with
        {
            // Manhã do segundo dia, quando já se corta madeira.
            Minute = GameTime.MinutesPerDay + (8 * 60),
            Tools = [.. tools],
            NextToolId = 10,
            NextBuildingId = 10,
            Stock = new Dictionary<ResourceKind, int>(snapshot.Stock) { [ResourceKind.Wood] = wood, [ResourceKind.Stone] = stone },
            Buildings = hasBench ? [.. snapshot.Buildings, new BuildingSnapshot(5, BuildingKind.Workbench, Bench, 150, true)] : snapshot.Buildings,
        });
    }

    private static Colony Load(ColonySnapshot snapshot) =>
        Colony.FromSnapshot(TestGame.Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(snapshot)), TestGame.Scenario);
}
