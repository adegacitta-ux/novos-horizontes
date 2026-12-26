using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>
/// Integração do pousio florestal com assentamento, mercado, ordens em andamento e ordem direta do fundador.
/// Os cenários colocam as regiões em pousio pelo snapshot, como nos testes de memória, e exercitam o fluxo
/// completo de decisão dos moradores, conferindo ordens, cargas e o estado final das árvores.
/// </summary>
public sealed class ForestMemoryIntegrationTests
{
    private const int MarketId = 95;

    private static readonly GameRules Rules = TestGame.Rules with
    {
        Founder = TestGame.Rules.Founder with { HelpAfterMinutes = 1_000_000 },
        Needs = TestGame.Rules.Needs.ToDictionary(pair => pair.Key, pair => pair.Value with { LossPerMinute = 0 }),
        Settlement = TestGame.Rules.Settlement with { StartDay = 1 },
        Pastimes = TestGame.Rules.Pastimes with { StartDay = 1 },
        Market = TestGame.Rules.Market with { ComfortableCoins = 1_000 },
        Visits = TestGame.Rules.Visits with { FirstDay = 999 },
        Nodes = TestGame.Rules.Nodes.ToDictionary(
            pair => pair.Key,
            pair => pair.Key is NodeKind.Tree or NodeKind.BerryBush
                ? pair.Value with { RequiresTool = false }
                : pair.Value),
    };

    [Fact]
    public void Settlement_with_every_region_in_fallow_never_chooses_blocked_trees_and_settles()
    {
        var colony = Start(
            stock: Stock(water: 100, food: 100, wood: 0, stone: 100),
            fallow: _ => true);
        Assert.True(colony.IsSettlement);
        Assert.All(colony.ForestRegions, region => Assert.True(region.IsFallow));
        var treesBefore = TreeAmounts(colony);

        for (var minute = 0; minute < GameTime.MinutesPerDay; minute++)
        {
            colony.Tick();
            AssertNoAutomaticTreeOrder(colony);
        }

        // A madeira falta, mas nenhuma mata pode ser escolhida: a decisão termina sem meta de madeira,
        // sem carga de madeira e sem tocar nas árvores, em vez de insistir numa fonte bloqueada.
        Assert.All(colony.People, person =>
        {
            Assert.True(person.IsAlive);
            Assert.NotEqual(Goal.Wood, person.Choice?.Goal);
            Assert.True(person.Cargo is not { Resource: ResourceKind.Wood });
        });
        Assert.Equal(treesBefore, TreeAmounts(colony));
        Assert.Equal(0, colony.Stock[ResourceKind.Wood]);
    }

    [Fact]
    public void Market_with_every_region_in_fallow_sells_another_good_instead_of_blocked_wood()
    {
        var colony = Start(
            stock: Stock(water: 100, food: 100, wood: 100, stone: 100),
            fallow: _ => true,
            withMarket: true);
        Assert.All(colony.ForestRegions, region => Assert.True(region.IsFallow));
        var treesBefore = TreeAmounts(colony);
        var soldFood = false;

        for (var minute = 0; minute < 3 * GameTime.MinutesPerDay && !soldFood; minute++)
        {
            colony.Tick();
            AssertNoAutomaticTreeOrder(colony);
            soldFood = colony.OnSale(ResourceKind.Food) > 0
                || colony.People.Any(person => person.Cargo is { Resource: ResourceKind.Food, Use: CargoUse.ForSale });
        }

        // Madeira bloqueada não entra na banca; o vendedor busca a outra mercadoria válida e não trava.
        Assert.True(soldFood, "Ninguém buscou comida para vender com todas as matas em pousio.");
        Assert.Equal(0, colony.OnSale(ResourceKind.Wood));
        Assert.Equal(treesBefore, TreeAmounts(colony));
        Assert.All(colony.People, person => Assert.True(person.IsAlive));
    }

    [Fact]
    public void Automatic_order_whose_target_enters_fallow_is_abandoned_and_replanned()
    {
        var colony = Start(
            stock: Stock(water: 100, food: 100, wood: 0, stone: 100),
            fallow: _ => false);
        var worker = colony.People[1];
        colony.RunUntil(
            () => worker.Order is { Kind: OrderKind.Gather, TargetId: 1 or 2 },
            GameTime.MinutesPerDay);
        var blockedTarget = worker.Order!.TargetId!.Value;
        var blockedRegion = colony.ForestRegions.Single(region => region.NodeIds.Contains(blockedTarget));
        var blockedBefore = TreeAmounts(colony);

        // A mata do alvo entra em pousio com a ordem já emitida; a outra região continua livre.
        var snapshot = colony.ToSnapshot();
        colony = Reload(snapshot with
        {
            ForestMemories =
            [
                new ForestRegionMemorySnapshot(
                    blockedRegion.Id, [], ForestTrend.Declining,
                    snapshot.Minute + 10 * (long)GameTime.MinutesPerDay),
            ],
        });
        worker = colony.People.Single(person => person.Id == worker.Id);
        Assert.Equal(blockedTarget, worker.Order?.TargetId);

        colony.RunUntil(
            () => worker.Order is { Kind: OrderKind.Gather, TargetId: 3 },
            GameTime.MinutesPerDay);

        // Destino novo conferido: a ordem foi abandonada e replanejada para a outra mata,
        // sem extração adicional na região em pousio.
        Assert.Equal(3, worker.Order?.TargetId);
        foreach (var nodeId in blockedRegion.NodeIds)
        {
            Assert.Equal(blockedBefore[nodeId], TreeAmounts(colony)[nodeId]);
        }
    }

    [Fact]
    public void Founder_direct_order_already_issued_keeps_gathering_from_fallow_region()
    {
        var colony = Start(
            stock: Stock(water: 100, food: 100, wood: 0, stone: 100),
            fallow: _ => true);
        Assert.All(colony.ForestRegions, region => Assert.True(region.IsFallow));
        var before = colony.Nodes.Single(node => node.Id == 1).Amount;

        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(1));
        colony.RunUntil(() => colony.Nodes.Single(node => node.Id == 1).Amount < before, 500);

        Assert.Equal(before - 1, colony.Nodes.Single(node => node.Id == 1).Amount);
        Assert.True(
            colony.Founder.Cargo is { Resource: ResourceKind.Wood, Amount: > 0 }
            || colony.Stock[ResourceKind.Wood] > 0);
    }

    private static void AssertNoAutomaticTreeOrder(Colony colony)
    {
        var treeIds = colony.Nodes.Where(node => node.Kind == NodeKind.Tree).Select(node => node.Id).ToHashSet();
        Assert.All(colony.People, person => Assert.False(
            person.Order is { Kind: OrderKind.Gather, TargetId: { } target }
            && treeIds.Contains(target)
            && person.Order.Cutting != CuttingStep.Asked,
            $"{person.Name} recebeu ordem automática para a árvore bloqueada {person.Order?.TargetId}."));
    }

    private static Dictionary<int, int> TreeAmounts(Colony colony) =>
        colony.Nodes.Where(node => node.Kind == NodeKind.Tree).ToDictionary(node => node.Id, node => node.Amount);

    private static Dictionary<ResourceKind, int> Stock(int water, int food, int wood, int stone) => new()
    {
        [ResourceKind.Water] = water,
        [ResourceKind.Food] = food,
        [ResourceKind.Wood] = wood,
        [ResourceKind.Stone] = stone,
        [ResourceKind.Hide] = 0,
    };

    /// <summary>
    /// Assentamento no dia 40, às 9h, com barracas prontas, duas regiões de árvores e um arbusto de frutas.
    /// Árvores 1 e 2 formam uma região; a árvore 3, afastada, forma a outra; o arbusto é o nó 4.
    /// </summary>
    private static Colony Start(
        Dictionary<ResourceKind, int> stock,
        Func<ForestRegionInfo, bool> fallow,
        bool withMarket = false)
    {
        var (near, adjacent, remote, berry) = Positions();
        var initial = Colony.Start(Rules, TestGame.Map, TestGame.Scenario).ToSnapshot();
        var snapshot = initial with
        {
            Minute = (39L * GameTime.MinutesPerDay) + (9 * 60),
            IsMoodKnown = true,
            Stock = stock,
            Chest = 1,
            CoinsIssued = 1,
            People = [.. initial.People.Select(person => person with { Coins = 0 })],
            Buildings =
            [
                .. initial.People.Select(person =>
                    new BuildingSnapshot(person.Id, BuildingKind.Tent, new GridPosition(16 + person.Id, 17), 90, true, person.Id)),
                .. withMarket
                    ? new[]
                    {
                        new BuildingSnapshot(
                            MarketId, BuildingKind.Market,
                            new GridPosition(TestGame.Scenario.Camp.X + 4, TestGame.Scenario.Camp.Y + 1), 240, true),
                    }
                    : [],
            ],
            NextBuildingId = MarketId + 1,
            Nodes =
            [
                new NodeSnapshot(1, NodeKind.Tree, near, 8, 0),
                new NodeSnapshot(2, NodeKind.Tree, adjacent, 8, 0),
                new NodeSnapshot(3, NodeKind.Tree, remote, 8, 0),
                new NodeSnapshot(4, NodeKind.BerryBush, berry, 10, 0),
            ],
            ForestMemories = [],
        };
        var regions = Reload(snapshot).ForestRegions;
        Assert.Equal(2, regions.Count);
        var colony = Reload(snapshot with
        {
            ForestMemories =
            [
                .. regions.Where(fallow).Select(region => new ForestRegionMemorySnapshot(
                    region.Id, [], ForestTrend.Declining,
                    snapshot.Minute + 10 * (long)GameTime.MinutesPerDay)),
            ],
        });
        colony.Tick();
        return colony;
    }

    private static (GridPosition Near, GridPosition Adjacent, GridPosition Remote, GridPosition Berry) Positions()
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
            var berry = walkable.FirstOrDefault(position =>
                position != near && position != adjacent && position != remote
                && position.DistanceTo(near) > 1 && position.DistanceTo(adjacent) > 1
                && position.DistanceTo(remote) > 1);
            if (remote != default && berry != default)
            {
                return (near, adjacent, remote, berry);
            }
        }

        throw new InvalidOperationException("O mapa de teste não tem células caminháveis para as regiões e o arbusto.");
    }

    private static Colony Reload(ColonySnapshot snapshot) =>
        Colony.FromSnapshot(Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(snapshot)));
}
