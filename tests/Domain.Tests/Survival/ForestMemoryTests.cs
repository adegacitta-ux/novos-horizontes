using System.Text.Json.Nodes;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public sealed class ForestMemoryTests
{
    private static readonly GameRules QuietRules = TestGame.Rules with
    {
        Founder = TestGame.Rules.Founder with { HelpAfterMinutes = 1_000_000 },
        Needs = TestGame.Rules.Needs.ToDictionary(pair => pair.Key, pair => pair.Value with { LossPerMinute = 0 }),
        Settlement = TestGame.Rules.Settlement with { StartDay = 1_000 },
        Buildings = TestGame.Rules.Buildings.ToDictionary(
            pair => pair.Key,
            pair => pair.Key == BuildingKind.Tent
                ? pair.Value with { AvailableDay = 1_000 }
                : pair.Value with { AvailableDay = 1 }),
        Nodes = TestGame.Rules.Nodes.ToDictionary(
            pair => pair.Key,
            pair => pair.Key == NodeKind.Tree ? pair.Value with { RequiresTool = false } : pair.Value),
    };

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Fallow_does_not_change_tree_amount_or_regrowth_progress(
        bool isSapling, bool isFallow)
    {
        var colony = StartQuiet();
        var initial = colony.ToSnapshot();
        var tree = initial.Nodes.First(n => n.Kind == NodeKind.Tree);
        var regrowMinutes = colony.Rules.Nodes[NodeKind.Tree].RegrowMinutes;
        var snapshot = initial with
        {
            Minute = 500,
            Stock = new Dictionary<ResourceKind, int>(initial.Stock)
            {
                [ResourceKind.Wood] = colony.StorageCapacity,
            },
            Nodes =
            [
                .. initial.Nodes.Select(n => n.Id == tree.Id
                    ? n with
                    {
                        Amount = 2,
                        RegrowProgress = regrowMinutes - 3,
                        IsPlanted = isSapling,
                    }
                    : n),
            ],
        };
        var regionId = colony.ForestRegions.Single(region => region.NodeIds.Contains(tree.Id)).Id;
        var ordinary = Reload(snapshot);
        var fallow = Reload(isFallow ? snapshot with
        {
            ForestMemories =
            [
                new ForestRegionMemorySnapshot(
                    regionId,
                    [],
                    ForestTrend.Unknown,
                    snapshot.Minute + GameTime.MinutesPerDay * 2),
            ],
        } : snapshot);
        var minutes = regrowMinutes + 5;

        ordinary.RunMinutes(minutes);
        fallow.RunMinutes(minutes);

        var ordinaryNodes = ordinary.ToSnapshot().Nodes.ToDictionary(n => n.Id);
        var fallowNodes = fallow.ToSnapshot().Nodes.ToDictionary(n => n.Id);
        Assert.Equal(ordinaryNodes.Keys.Order(), fallowNodes.Keys.Order());
        foreach (var id in ordinaryNodes.Keys)
        {
            Assert.Equal(
                (ordinaryNodes[id].Amount, ordinaryNodes[id].RegrowProgress),
                (fallowNodes[id].Amount, fallowNodes[id].RegrowProgress));
        }
    }

    [Fact]
    public void Grouping_ids_and_order_do_not_depend_on_input_order()
    {
        var (near, adjacent, remote) = TreePositions();
        var snapshot = TreeSnapshot((near, 4), (adjacent, 6), (remote, 2));

        var ordered = Reload(snapshot).ForestRegions;
        var reversed = Reload(snapshot with { Nodes = [.. snapshot.Nodes.Reverse()] }).ForestRegions;

        Assert.Equal(ordered.Select(region => region.Id), reversed.Select(region => region.Id));
        Assert.Equal(ordered.Select(region => region.NodeIds), reversed.Select(region => region.NodeIds));
    }

    [Fact]
    public void Disconnected_tree_does_not_contaminate_adjacent_region_totals()
    {
        var (near, adjacent, remote) = TreePositions();
        var regions = Reload(TreeSnapshot((near, 2), (adjacent, 6), (remote, 8))).ForestRegions;

        Assert.Equal(2, regions.Count);
        var connected = Assert.Single(regions, region => region.NodeIds.Count == 2);
        Assert.Equal(new[] { 1, 2 }, connected.NodeIds.Order());
        Assert.Equal(8, connected.AvailableWood);
        Assert.Equal(16, connected.Capacity);
        Assert.DoesNotContain(3, connected.NodeIds);
    }

    [Fact]
    public void Biomass_is_normalized_from_the_current_resource_nodes()
    {
        var (near, adjacent, _) = TreePositions();
        var snapshot = TreeSnapshot((near, 2), (adjacent, 6));
        var colony = Reload(snapshot);
        var region = Assert.Single(colony.ForestRegions);

        Assert.Equal(8, region.AvailableWood);
        Assert.Equal(16, region.Capacity);
        Assert.Equal(500, region.BiomassPermille);

        var changed = Reload(snapshot with
        {
            Nodes = [.. snapshot.Nodes.Select(node => node with { Amount = node.Id == 1 ? 0 : 4 })],
        }).ForestRegions.Single();

        Assert.Equal(4, changed.AvailableWood);
        Assert.Equal(250, changed.BiomassPermille);
    }

    [Fact]
    public void Measurements_are_daily_and_keep_only_the_last_seven_samples()
    {
        var colony = StartQuiet();

        colony.RunMinutes(8 * GameTime.MinutesPerDay);

        Assert.All(colony.ToSnapshot().ForestMemories, memory =>
        {
            Assert.Equal(7, memory.Measurements.Count);
            Assert.Equal(ForestTrend.Stable, memory.Trend);
            Assert.All(
                memory.Measurements.Zip(memory.Measurements.Skip(1)),
                pair => Assert.Equal(GameTime.MinutesPerDay, pair.Second.Minute - pair.First.Minute));
        });
        Assert.NotEmpty(colony.ToSnapshot().ForestMemories);
    }

    [Fact]
    public void Trend_changes_at_ten_percentage_points_and_is_stable_below_it()
    {
        Assert.Equal(ForestTrend.Declining, TrendAfterSample([600, 600, 600, 600, 600, 600]));
        Assert.Equal(ForestTrend.Recovering, TrendAfterSample([400, 400, 400, 400, 400, 400]));
        Assert.Equal(ForestTrend.Stable, TrendAfterSample([599, 599, 599, 599, 599, 599]));
    }

    [Fact]
    public void Trend_becomes_unknown_when_its_window_is_incomplete_or_stale()
    {
        var (near, adjacent, _) = TreePositions();
        var blank = Reload(TreeSnapshot((near, 4), (adjacent, 4)));
        var regionId = Assert.Single(blank.ForestRegions).Id;
        Assert.Equal(ForestTrend.Unknown, blank.ForestRegions[0].Trend);

        var oldSamples = Enumerable.Range(0, 7)
            .Select(day => new ForestMeasurement(day * (long)GameTime.MinutesPerDay, 800 - (day * 50)))
            .ToArray();
        var stale = TreeSnapshot((near, 4), (adjacent, 4)) with
        {
            Minute = 10 * (long)GameTime.MinutesPerDay,
            ForestMemories =
            [
                new ForestRegionMemorySnapshot(regionId, oldSamples, ForestTrend.Declining, null),
            ],
        };

        Assert.Equal(ForestTrend.Unknown, Reload(stale).ForestRegions.Single().Trend);
    }

    [Fact]
    public void Declining_low_region_enters_fallow_and_automatic_gathering_uses_another_region()
    {
        var (near, adjacent, remote) = TreePositions();
        var trees = TreeSnapshot((near, 4), (adjacent, 4), (remote, 8)) with
        {
            Minute = (6 * (long)GameTime.MinutesPerDay) - 1,
            People = [.. StartQuiet(2).ToSnapshot().People],
        };
        var regionId = Reload(trees).ForestRegions.Single(region => region.NodeIds.Contains(1)).Id;
        var samples = new[] { 900, 800, 700, 600, 550, 525 }
            .Select((value, day) => new ForestMeasurement(day * (long)GameTime.MinutesPerDay, value))
            .ToArray();
        var colony = Reload(trees with
        {
            ForestMemories =
            [
                new ForestRegionMemorySnapshot(regionId, samples, ForestTrend.Unknown, null),
            ],
        });

        colony.Tick();

        var fallow = colony.ForestRegions.Single(region => region.Id == regionId);
        Assert.Equal(ForestTrend.Declining, fallow.Trend);
        Assert.True(fallow.IsFallow);
        Assert.Equal(colony.Time.TotalMinutes + 3 * (long)GameTime.MinutesPerDay, fallow.FallowUntilMinute);

        colony.RunUntilTime(7, 8);
        Assert.Equal(CommandResult.Ok, colony.Assign(colony.People[1].Id, Assignment.Wood));
        colony.RunMinutes(1);

        Assert.Equal(3, colony.People[1].Order?.TargetId);
    }

    [Fact]
    public void Direct_founder_order_can_gather_from_a_region_in_fallow()
    {
        var (near, adjacent, _) = TreePositions();
        var snapshot = TreeSnapshot((near, 4), (adjacent, 4)) with { Minute = 500 };
        var regionId = Reload(snapshot).ForestRegions.Single().Id;
        var colony = Reload(snapshot with
        {
            ForestMemories =
            [
                new ForestRegionMemorySnapshot(
                    regionId, [], ForestTrend.Unknown, snapshot.Minute + 3 * (long)GameTime.MinutesPerDay),
            ],
        });

        Assert.True(colony.ForestRegions.Single().IsFallow);
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(1));
        colony.RunUntil(() => colony.Nodes.Single(node => node.Id == 1).Amount < 4, 500);

        Assert.Equal(3, colony.Nodes.Single(node => node.Id == 1).Amount);
    }

    [Fact]
    public void Automatic_gather_already_assigned_is_interrupted_when_its_forest_enters_fallow()
    {
        var (near, adjacent, remote) = TreePositions();
        var snapshot = TreeSnapshot((near, 4), (adjacent, 4), (remote, 4)) with
        {
            Minute = 500,
            People =
            [
                .. StartQuiet(2).ToSnapshot().People.Select(person => person.Id == 2
                    ? person with
                    {
                        Assignment = Assignment.Wood,
                        Order = new Order(OrderKind.Gather, TargetId: 1),
                    }
                    : person),
            ],
        };
        var beforeFallow = Reload(snapshot);
        Assert.Equal(OrderKind.Gather, beforeFallow.People.Single(person => person.Id == 2).Order?.Kind);

        var stateBeforeFallow = beforeFallow.ToSnapshot();
        var fallowUntil = stateBeforeFallow.Minute + (3 * (long)GameTime.MinutesPerDay);
        var fallowMemories = beforeFallow.ForestRegions.Select(region => new ForestRegionMemorySnapshot(
            region.Id, [], ForestTrend.Unknown, fallowUntil)).ToArray();
        var colony = Reload(stateBeforeFallow with { ForestMemories = fallowMemories });
        Assert.All(colony.ForestRegions, region => Assert.True(region.IsFallow));

        colony.Tick();

        Assert.Null(colony.People.Single(person => person.Id == 2).Order);
        Assert.Equal(4, colony.Nodes.Single(node => node.Id == 1).Amount);
    }

    [Fact]
    public void Save_load_preserves_window_trend_and_fallow_idempotently()
    {
        var (near, adjacent, _) = TreePositions();
        var snapshot = TreeSnapshot((near, 4), (adjacent, 4)) with
        {
            Minute = (6 * (long)GameTime.MinutesPerDay) + 60,
        };
        var regionId = Reload(snapshot).ForestRegions.Single().Id;
        var measurements = Enumerable.Range(0, 7)
            .Select(day => new ForestMeasurement(day * (long)GameTime.MinutesPerDay, 500))
            .ToArray();
        snapshot = snapshot with
        {
            ForestMemories =
            [
                new ForestRegionMemorySnapshot(
                    regionId, measurements, ForestTrend.Stable, snapshot.Minute + GameTime.MinutesPerDay),
            ],
        };
        var json = SaveFile.Serialize(snapshot);
        var loaded = Reload(SaveFile.Parse(json));

        Assert.Equal(json, SaveFile.Serialize(loaded.ToSnapshot()));
        Assert.Equal(snapshot.Nodes, loaded.ToSnapshot().Nodes);
        Assert.Equal(snapshot.Stock, loaded.ToSnapshot().Stock);
        var savedMemory = Assert.Single(snapshot.ForestMemories);
        var loadedMemory = Assert.Single(loaded.ToSnapshot().ForestMemories);
        Assert.Equal(savedMemory.RegionId, loadedMemory.RegionId);
        Assert.Equal(savedMemory.Measurements, loadedMemory.Measurements);
        Assert.Equal(savedMemory.Trend, loadedMemory.Trend);
        Assert.Equal(savedMemory.FallowUntilMinute, loadedMemory.FallowUntilMinute);
        Assert.DoesNotContain("availableWood", json);

        var uninterrupted = Reload(snapshot);
        uninterrupted.RunMinutes(GameTime.MinutesPerDay + 120);
        loaded.RunMinutes(GameTime.MinutesPerDay + 120);
        Assert.Equal(SaveFile.Serialize(uninterrupted.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void Older_save_without_forest_memory_loads_unknown_without_changing_node_stock()
    {
        var (near, adjacent, _) = TreePositions();
        var snapshot = TreeSnapshot((near, 4), (adjacent, 4));
        var oldSave = JsonNode.Parse(SaveFile.Serialize(snapshot))!.AsObject();
        oldSave["game"]!.AsObject().Remove("forestMemories");

        var parsed = SaveFile.Parse(oldSave.ToJsonString());
        var loaded = Reload(parsed);

        Assert.Empty(parsed.ForestMemories);
        Assert.All(loaded.ForestRegions, region => Assert.Equal(ForestTrend.Unknown, region.Trend));
        Assert.Equal(snapshot.Nodes, loaded.ToSnapshot().Nodes);
        Assert.Equal(snapshot.Stock, loaded.ToSnapshot().Stock);
        Assert.Equal(SaveFile.Serialize(loaded.ToSnapshot()), SaveFile.Serialize(Reload(loaded.ToSnapshot()).ToSnapshot()));
    }

    private static ForestTrend TrendAfterSample(IReadOnlyList<int> previous)
    {
        var (near, adjacent, _) = TreePositions();
        var snapshot = TreeSnapshot((near, 4), (adjacent, 4)) with
        {
            Minute = (6 * (long)GameTime.MinutesPerDay) - 1,
        };
        var regionId = Reload(snapshot).ForestRegions.Single().Id;
        var measurements = previous.Select((value, day) =>
            new ForestMeasurement(day * (long)GameTime.MinutesPerDay, value)).ToArray();
        var colony = Reload(snapshot with
        {
            ForestMemories =
            [
                new ForestRegionMemorySnapshot(regionId, measurements, ForestTrend.Unknown, null),
            ],
        });

        colony.Tick();
        return colony.ForestRegions.Single().Trend;
    }

    private static Colony StartQuiet(int people = 1)
    {
        var scenario = TestGame.Scenario with
        {
            People = [.. TestGame.Scenario.People.Take(people)],
        };
        return Colony.Start(QuietRules, TestGame.Map, scenario);
    }

    private static ColonySnapshot TreeSnapshot(params (GridPosition Position, int Amount)[] trees)
    {
        var colony = StartQuiet();
        return colony.ToSnapshot() with
        {
            Nodes =
            [
                .. trees.Select((tree, index) => new NodeSnapshot(index + 1, NodeKind.Tree, tree.Position, tree.Amount, 0)),
            ],
            ForestMemories = [],
        };
    }

    private static (GridPosition Near, GridPosition Adjacent, GridPosition Remote) TreePositions()
    {
        var map = TestGame.Map;
        var walkable = map.Positions().Where(position => Pathfinder.IsWalkable(map, position)).ToArray();
        var camp = TestGame.Scenario.Camp;
        foreach (var near in walkable.Where(position => position != camp && position.DistanceTo(camp) == 1)
            .OrderBy(position => position.Y).ThenBy(position => position.X))
        {
            var adjacent = walkable.FirstOrDefault(position => position != near && position.DistanceTo(near) == 1);
            if (adjacent == default)
            {
                continue;
            }

            var remote = walkable.FirstOrDefault(position =>
                position.DistanceTo(near) > 1 && position.DistanceTo(adjacent) > 1);
            if (remote != default)
            {
                return (near, adjacent, remote);
            }
        }

        throw new InvalidOperationException("O mapa de teste não tem três células caminháveis para as regiões.");
    }

    private static Colony Reload(ColonySnapshot snapshot) =>
        Colony.FromSnapshot(QuietRules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(snapshot)));
}
