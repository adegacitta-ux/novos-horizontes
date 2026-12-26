using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A mata que cresce: o toco não volta ali, a muda nasce por perto, só a adulta dá madeira cheia e a mata ganha nome.</summary>
public class TreeGrowthTests
{
    private static readonly ForestRule Rule = TestGame.Rules.Forest;

    private static Colony Reload(ColonySnapshot snapshot) =>
        Colony.FromSnapshot(TestGame.Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(snapshot)), TestGame.Scenario);

    /// <summary>Uma partida em que ninguém corta nada, com as árvores mudadas por <paramref name="change"/>.</summary>
    private static Colony Quiet(Func<NodeSnapshot, NodeSnapshot> change)
    {
        var snapshot = TestGame.Start().ToSnapshot();
        var colony = Reload(snapshot with
        {
            Nodes = [.. snapshot.Nodes.Select(n => n.Kind == NodeKind.Tree ? change(n) : n)],
            Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Stopped),
            People = [.. snapshot.People.Select(p => p with { IsTakingTimeOff = !p.IsFounder, Order = null })],
            Buildings = [.. snapshot.People.Select(p => new BuildingSnapshot(p.Id, BuildingKind.Tent, new GridPosition(16 + p.Id, 17), 90, true, p.Id))],
            NextBuildingId = 10,
            Stock = snapshot.Stock.ToDictionary(r => r.Key, _ => 5000),
        });
        colony.StayWithFounder();
        return colony;
    }

    private static NodeSnapshot Stump(NodeSnapshot tree, bool planted = false) =>
        tree with { Amount = 0, RegrowProgress = 0, IsPlanted = planted, Stage = planted ? TreeStage.Seedling : TreeStage.Stump };

    private static ResourceNode Tree(Colony colony, int id) => colony.Nodes.First(n => n.Id == id);

    private static int SomeTree() => TestGame.Start().Nodes.Where(n => n.Kind == NodeKind.Tree).ElementAt(20).Id;

    private static void RunDays(Colony colony, int days)
    {
        for (var i = 0; i < days * GameTime.MinutesPerDay; i++)
        {
            if (colony.PendingDilemma is { } dilemma)
            {
                colony.Decide(Colony.ChoicesOf(dilemma)[0]);
            }

            colony.Tick();
        }
    }

    [Fact]
    public void A_felled_tree_never_returns_to_its_place_and_ages_step_by_step()
    {
        var id = SomeTree();
        var colony = Quiet(n => n.Id == id ? Stump(n) : n);
        var place = Tree(colony, id).Position;
        Assert.Equal(Rule.StumpDays + Rule.SeedlingDays + Rule.YoungDays, colony.DaysToGrow(Tree(colony, id)));

        RunDays(colony, Rule.StumpDays);
        colony.RunMinutes(60);
        var tree = Tree(colony, id);
        Assert.Equal(TreeStage.Seedling, tree.Stage);
        Assert.NotEqual(place, tree.Position);
        Assert.InRange(tree.Position.DistanceTo(place), 1, 2 * Rule.SeedReach);
        Assert.Null(colony.NodeAt(place));
        Assert.Equal(0, tree.Amount);
        Assert.Single(colony.Chronicle, e => e.Kind == ChronicleKind.FirstSeedling);

        RunDays(colony, Rule.SeedlingDays);
        Assert.Equal((TreeStage.Young, Rule.YoungWood), (tree.Stage, tree.Amount));
        RunDays(colony, Rule.YoungDays);
        Assert.Equal((TreeStage.Adult, colony.CapacityOf(tree)), (tree.Stage, tree.Amount));
        Assert.Null(colony.DaysToGrow(tree));
    }

    [Fact]
    public void Without_adult_trees_nearby_the_stump_stays_until_someone_plants()
    {
        var colony = Quiet(n => Stump(n));
        RunDays(colony, Rule.StumpDays + 3);

        Assert.All(colony.Nodes.Where(n => n.Kind == NodeKind.Tree), n => Assert.Equal(TreeStage.Stump, n.Stage));
        Assert.All(colony.Forests, f => Assert.Equal(f.TreeCount, f.BareStumps));
        Assert.Null(colony.DaysToGrow(colony.Nodes.First(n => n.Kind == NodeKind.Tree)));

        // Plantada, a muda cresce ali mesmo e em menos tempo.
        var id = SomeTree();
        var planted = Quiet(n => Stump(n, planted: n.Id == id));
        var place = Tree(planted, id).Position;
        var days = planted.DaysToGrow(Tree(planted, id))!.Value;
        Assert.Equal((Rule.SeedlingDays + Rule.YoungDays) / TestGame.Rules.Pastimes.PlantedGrowth, days);
        RunDays(planted, days);
        Assert.Equal((TreeStage.Adult, place), (Tree(planted, id).Stage, Tree(planted, id).Position));
    }

    [Fact]
    public void Seedlings_only_take_free_ground_of_the_forest_or_beside_it()
    {
        var colony = Quiet(n => n.Id % 2 == 0 ? Stump(n) : n);
        RunDays(colony, Rule.StumpDays + 1);

        var trees = colony.Nodes.Where(n => n.Kind == NodeKind.Tree).ToList();
        Assert.Contains(trees, n => n.Stage == TreeStage.Seedling);
        Assert.Equal(colony.Nodes.Count, colony.Nodes.Select(n => n.Position).Distinct().Count());
        Assert.All(trees, n => Assert.True(TestGame.Map.GetTerrain(n.Position) is TerrainType.Forest or TerrainType.Grass));
        // Perto do acampamento, o campo é lugar de construir: a mata não avança sobre ele.
        Assert.All(trees.Where(n => TestGame.Map.GetTerrain(n.Position) == TerrainType.Grass),
            n => Assert.True(n.Position.DistanceTo(colony.Camp) > Rule.ClearOfCamp));
        Assert.All(trees.Where(n => n.Stage == TreeStage.Seedling), n => Assert.DoesNotContain(colony.Buildings, b => b.Position.DistanceTo(n.Position) < 2));
    }

    [Fact]
    public void The_group_spares_young_trees_but_the_founder_may_cut_one()
    {
        var colony = Quiet(n => n with { Amount = Rule.YoungWood, Stage = TreeStage.Young });
        var snapshot = colony.ToSnapshot();
        colony = Reload(snapshot with
        {
            Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Normal),
            People = [.. snapshot.People.Select(p => p with { IsTakingTimeOff = false })],
            Stock = snapshot.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? 0 : 100),
        });
        colony.StayWithFounder();
        foreach (var person in colony.People.Where(p => !p.IsFounder))
        {
            colony.Assign(person.Id, Assignment.Wood);
        }

        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.All(colony.Nodes.Where(n => n.Kind == NodeKind.Tree), n => Assert.Equal(Rule.YoungWood, n.Amount));

        var near = colony.Nodes.Where(n => n.Kind == NodeKind.Tree).MinBy(n => n.Position.DistanceTo(colony.Founder.Position))!;
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(near.Id));
        colony.RunUntil(() => near.Amount < Rule.YoungWood, GameTime.MinutesPerDay);
    }

    [Fact]
    public void Who_belongs_to_each_forest_survives_moving_and_saving()
    {
        var colony = Quiet(n => n.Id % 3 == 0 ? Stump(n) : n);
        var before = colony.Nodes.Where(n => n.Kind == NodeKind.Tree).ToDictionary(n => n.Id, n => colony.ForestOf(n)!.Anchor);
        RunDays(colony, Rule.StumpDays + 2);
        var loaded = Reload(colony.ToSnapshot());

        Assert.Equal(before, loaded.Nodes.Where(n => n.Kind == NodeKind.Tree).ToDictionary(n => n.Id, n => loaded.ForestOf(n)!.Anchor));
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void The_largest_forest_is_old_and_its_trees_hold_more_wood()
    {
        var colony = TestGame.Start();
        var old = Assert.Single(colony.Forests, f => f.IsOld);
        Assert.Equal(colony.Forests.Max(f => f.TreeCount), old.TreeCount);
        var common = TestGame.Rules.Nodes[NodeKind.Tree].Capacity;
        Assert.All(colony.Nodes.Where(n => n.Kind == NodeKind.Tree), n =>
            Assert.Equal(common + (colony.ForestOf(n)!.Anchor == old.Anchor ? Rule.OldForestWood : 0), n.Amount));
    }

    [Fact]
    public void An_older_save_turns_empty_trees_into_stumps_and_planted_ones_into_seedlings()
    {
        var snapshot = TestGame.Start().ToSnapshot();
        var ids = snapshot.Nodes.Where(n => n.Kind == NodeKind.Tree).Take(3).Select(n => n.Id).ToList();
        var colony = Reload(snapshot with
        {
            Forests = [],
            Nodes = [.. snapshot.Nodes.Select(n => n with { Stage = null, Amount = n.Id == ids[0] || n.Id == ids[1] ? 0 : n.Amount, IsPlanted = n.Id == ids[1] })],
        });

        Assert.Equal(new[] { TreeStage.Stump, TreeStage.Seedling, TreeStage.Adult }, ids.Select(id => Tree(colony, id).Stage).ToArray());
    }

    [Fact]
    public void A_forest_is_named_once_for_being_lost_and_again_when_it_returns()
    {
        var anchor = TestGame.Start().Forests[0].Anchor;
        var probe = TestGame.Start();
        var ids = probe.Nodes.Where(n => probe.ForestOf(n)?.Anchor == anchor).Select(n => n.Id).ToList();
        // Uma em cada seis de pé: crítica, mas com semente para voltar.
        var kept = ids.Where((_, i) => i % 6 == 0).ToHashSet();
        var colony = Quiet(n => ids.Contains(n.Id) && !kept.Contains(n.Id) ? Stump(n) : n);

        RunDays(colony, 1);
        Assert.Equal(ForestName.Lost, colony.Forests.First(f => f.Anchor == anchor).Name);
        RunDays(colony, 30);
        Assert.Equal(ForestName.Reborn, colony.Forests.First(f => f.Anchor == anchor).Name);
        Assert.Equal(2, colony.Chronicle.Count(e => e.Kind == ChronicleKind.ForestNamed));
        Assert.Equal(ForestName.Reborn, Reload(colony.ToSnapshot()).Forests.First(f => f.Anchor == anchor).Name);
    }

    [Fact]
    public void A_forest_left_to_rest_that_recovers_is_named_for_it()
    {
        var probe = TestGame.Start();
        var anchor = probe.Forests[0].Anchor;
        var ids = probe.Nodes.Where(n => probe.ForestOf(n)?.Anchor == anchor).Select(n => n.Id).ToList();
        var colony = Quiet(n => ids.Contains(n.Id) && ids.IndexOf(n.Id) % 2 == 0 ? Stump(n) : n);
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(anchor, fallow: true));
        RunDays(colony, 25);
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(anchor, fallow: false));

        Assert.Equal(ForestName.Kept, colony.Forests.First(f => f.Anchor == anchor).Name);
    }
}
