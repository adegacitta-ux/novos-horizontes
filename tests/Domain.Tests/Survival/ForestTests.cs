using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>
/// A mata que lembra: agrupamentos derivados das árvores, contadores por estação, pousio que
/// redireciona a coleta automática e diagnóstico. A regeneração das árvores não muda.
/// </summary>
public class ForestTests
{
    private static Colony Reload(ColonySnapshot snapshot, GameRules? rules = null) =>
        Colony.FromSnapshot(rules ?? TestGame.Rules, TestGame.Map,
            SaveFile.Parse(SaveFile.Serialize(snapshot)), TestGame.Scenario);

    private static List<ResourceNode> TreesOf(Colony colony, GridPosition anchor) =>
        colony.Nodes.Where(n => colony.ForestOf(n)?.Anchor == anchor).ToList();

    /// <summary>Recarrega a partida com as árvores de uma mata num valor só, e o resto como estava.</summary>
    private static Colony WithForestAmount(Colony colony, GridPosition anchor, int amount,
        Func<ColonySnapshot, ColonySnapshot>? change = null)
    {
        var ids = TreesOf(colony, anchor).Select(n => n.Id).ToHashSet();
        var snapshot = colony.ToSnapshot() with
        {
            Nodes = [.. colony.ToSnapshot().Nodes.Select(n => ids.Contains(n.Id) ? n with { Amount = amount } : n)],
        };
        return Reload(change?.Invoke(snapshot) ?? snapshot, colony.Rules);
    }

    [Fact]
    public void The_island_has_two_forests_with_stable_anchors()
    {
        var first = TestGame.Start();
        var second = TestGame.Start();

        Assert.Equal(2, first.Forests.Count);
        Assert.Equal([37, 57], first.Forests.Select(f => f.TreeCount).OrderBy(count => count));
        Assert.Equal(first.Forests.Select(f => f.Anchor), second.Forests.Select(f => f.Anchor));
        Assert.All(first.Forests, forest =>
        {
            Assert.Equal(100, forest.AvailabilityPercent);
            Assert.Equal(ForestSeverity.Normal, forest.Severity);
            Assert.Equal(ForestTrend.Unknown, forest.Trend);
            Assert.False(forest.IsFallow);
        });
    }

    [Fact]
    public void Availability_is_derived_from_the_trees_of_each_forest()
    {
        var colony = TestGame.Start();
        var (near, far) = (colony.Forests[0], colony.Forests[1]);
        var cut = WithForestAmount(colony, near.Anchor, amount: 4);

        // Metade da madeira em pé na mata cortada; a outra não muda.
        Assert.Equal(50, cut.Forests.First(f => f.Anchor == near.Anchor).AvailabilityPercent);
        Assert.Equal(ForestSeverity.Attention, cut.Forests.First(f => f.Anchor == near.Anchor).Severity);
        Assert.Equal(100, cut.Forests.First(f => f.Anchor == far.Anchor).AvailabilityPercent);
    }

    [Fact]
    public void Extraction_counts_only_in_the_forest_of_the_tree()
    {
        var colony = TestGame.Start();
        var tree = colony.Nodes.Where(n => n.Kind == NodeKind.Tree)
            .OrderBy(n => n.Position.DistanceTo(colony.Founder.Position)).First();
        var anchor = colony.ForestOf(tree)!.Anchor;
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(tree.Id));
        colony.RunUntil(() => colony.ToSnapshot().Forests.Sum(f => f.ExtractedInWindow) > 0);

        var forests = colony.ToSnapshot().Forests;
        Assert.True(forests.First(f => f.Anchor == anchor).ExtractedInWindow > 0);
        Assert.Equal(0, forests.First(f => f.Anchor != anchor).ExtractedInWindow);
    }

    [Fact]
    public void Fallow_redirects_the_automatic_gathering_to_the_other_forest()
    {
        var colony = TestGame.StartWithWood(wood: 0);
        var ana = colony.People[1];
        var near = colony.Forests.OrderBy(f => f.Anchor.DistanceTo(ana.Position)).First();
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(near.Anchor, fallow: true));
        Assert.Equal(CommandResult.Ok, colony.Assign(ana.Id, Assignment.Wood));

        colony.RunUntil(() => ana.Order is { Kind: OrderKind.Gather, TargetId: { } id }
            && colony.Nodes.First(n => n.Id == id).Kind == NodeKind.Tree);
        var target = colony.Nodes.First(n => n.Id == ana.Order!.TargetId);
        Assert.NotEqual(near.Anchor, colony.ForestOf(target)!.Anchor);
    }

    [Fact]
    public void The_founders_direct_order_ignores_the_fallow()
    {
        var colony = TestGame.Start();
        var tree = colony.Nodes.Where(n => n.Kind == NodeKind.Tree)
            .OrderBy(n => n.Position.DistanceTo(colony.Founder.Position)).First();
        var anchor = colony.ForestOf(tree)!.Anchor;
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(anchor, fallow: true));
        var before = tree.Amount;

        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(tree.Id));
        colony.RunUntil(() => tree.Amount < before);
        Assert.True(colony.ToSnapshot().Forests.First(f => f.Anchor == anchor).ExtractedInWindow > 0);
    }

    [Fact]
    public void With_every_forest_in_fallow_the_automatic_gathering_has_no_source()
    {
        var colony = TestGame.StartWithWood(wood: 0);
        foreach (var forest in colony.Forests)
        {
            Assert.Equal(CommandResult.Ok, colony.SetForestFallow(forest.Anchor, fallow: true));
        }

        var ana = colony.People[1];
        Assert.Equal(CommandResult.Ok, colony.Assign(ana.Id, Assignment.Wood));
        colony.RunMinutes(240);

        Assert.DoesNotContain(colony.People, person => person.Order is { Kind: OrderKind.Gather, TargetId: { } id }
            && colony.Nodes.First(n => n.Id == id).Kind == NodeKind.Tree
            && person.Id == ana.Id);
        Assert.All(colony.Forests, forest =>
            Assert.DoesNotContain(ForestAlternative.OtherForest, forest.Alternatives));
    }

    [Fact]
    public void Trend_is_unknown_until_the_first_window_closes_and_only_changes_then()
    {
        var colony = TestGame.Start();
        var anchor = colony.Forests[0].Anchor;
        // Janela com extração e nenhuma reposição, fechando no fim do dia 3.
        var loaded = Reload(colony.ToSnapshot() with
        {
            Minute = (3L * GameTime.MinutesPerDay) - 10,
            Forests = [.. colony.ToSnapshot().Forests.Select(f => f.Anchor == anchor
                ? f with { ExtractedInWindow = 5, RegeneratedInWindow = 0, WindowStartMinute = 0 }
                : f)],
            Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Stopped),
            People = [.. colony.ToSnapshot().People.Select(p => p with { IsTakingTimeOff = !p.IsFounder })],
        });
        loaded.StayWithFounder();
        Assert.Equal(ForestTrend.Unknown, loaded.Forests.First(f => f.Anchor == anchor).Trend);

        loaded.RunMinutes(9);
        Assert.Equal(ForestTrend.Unknown, loaded.Forests.First(f => f.Anchor == anchor).Trend);
        loaded.RunMinutes(2);
        Assert.Equal(ForestTrend.Falling, loaded.Forests.First(f => f.Anchor == anchor).Trend);
        Assert.Equal(0, loaded.ToSnapshot().Forests.First(f => f.Anchor == anchor).ExtractedInWindow);
    }

    [Fact]
    public void Severity_thresholds_and_the_alert_need_a_falling_trend()
    {
        var colony = TestGame.Start();
        var anchor = colony.Forests[0].Anchor;
        Colony At(int amount, ForestTrend trend) => WithForestAmount(colony, anchor, amount, snapshot => snapshot with
        {
            Forests = [.. snapshot.Forests.Select(f => f.Anchor == anchor ? f with { Trend = trend } : f)],
        });

        Assert.Equal(ForestSeverity.Attention, At(4, ForestTrend.Falling).Forests[0].Severity);
        Assert.Equal(ForestSeverity.Severe, At(3, ForestTrend.Falling).Forests[0].Severity);
        Assert.Equal(ForestSeverity.Critical, At(1, ForestTrend.Falling).Forests[0].Severity);

        var falling = At(3, ForestTrend.Falling);
        Assert.Contains(falling.GetAlerts(), alert => alert.Kind == AlertKind.ForestDegrading && alert.Place == anchor);
        var recovering = At(3, ForestTrend.Recovering);
        Assert.DoesNotContain(recovering.GetAlerts(), alert => alert.Kind == AlertKind.ForestDegrading);
        var unknown = At(3, ForestTrend.Unknown);
        Assert.DoesNotContain(unknown.GetAlerts(), alert => alert.Kind == AlertKind.ForestDegrading);
    }

    [Fact]
    public void Alternatives_only_appear_when_their_condition_holds()
    {
        var colony = TestGame.Start();
        var anchor = colony.Forests[0].Anchor;
        var cut = WithForestAmount(colony, anchor, amount: 0);
        var diagnosis = cut.Forests.First(f => f.Anchor == anchor);

        Assert.Contains(ForestAlternative.Fallow, diagnosis.Alternatives);
        Assert.Contains(ForestAlternative.OtherForest, diagnosis.Alternatives);
        Assert.Contains(ForestAlternative.PlantSeedlings, diagnosis.Alternatives);
        Assert.Contains(ForestAlternative.WaitRecovery, diagnosis.Alternatives);

        Assert.Equal(CommandResult.Ok, cut.SetForestFallow(anchor, fallow: true));
        var resting = cut.Forests.First(f => f.Anchor == anchor);
        Assert.DoesNotContain(ForestAlternative.Fallow, resting.Alternatives);
    }

    [Fact]
    public void The_chronicle_records_fallow_degradation_and_recovery_once()
    {
        var colony = TestGame.Start();
        var anchor = colony.Forests[0].Anchor;
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(anchor, fallow: true));
        Assert.Single(colony.Chronicle, e => e.Kind == ChronicleKind.ForestFallow && e.Place == anchor);

        // Mata severa a partir de um save antigo não gera fato retroativo; degradar de novo, gera um só.
        var degraded = WithForestAmount(colony, anchor, amount: 3, snapshot => snapshot with { Forests = [] });
        degraded.RunMinutes(5);
        Assert.DoesNotContain(degraded.Chronicle, e => e.Kind == ChronicleKind.ForestDegraded);

        var healthy = WithForestAmount(colony, anchor, amount: 8);
        var snapshot = healthy.ToSnapshot();
        var ids = TreesOf(healthy, anchor).Select(n => n.Id).ToHashSet();
        var falling = Reload(snapshot with
        {
            Nodes = [.. snapshot.Nodes.Select(n => ids.Contains(n.Id) ? n with { Amount = 3 } : n)],
            Forests = [.. snapshot.Forests.Select(f => f.Anchor == anchor ? f with { IsDegraded = false } : f)],
        });
        falling.RunMinutes(5);
        Assert.Single(falling.Chronicle, e => e.Kind == ChronicleKind.ForestDegraded && e.Place == anchor);
        falling.RunMinutes(60);
        Assert.Single(falling.Chronicle, e => e.Kind == ChronicleKind.ForestDegraded);

        var recoveredSnapshot = falling.ToSnapshot();
        var recovered = Reload(recoveredSnapshot with
        {
            Nodes = [.. recoveredSnapshot.Nodes.Select(n => ids.Contains(n.Id) ? n with { Amount = 8 } : n)],
        });
        recovered.RunMinutes(5);
        Assert.Single(recovered.Chronicle, e => e.Kind == ChronicleKind.ForestRecovered && e.Place == anchor);
    }

    [Fact]
    public void Regeneration_is_identical_with_and_without_fallow_for_trees_and_seedlings()
    {
        // Quatro árvores da mesma mata: normal zerada, muda zerada, normal parcial, muda parcial.
        Colony Prepare(bool fallow)
        {
            var colony = TestGame.Start();
            var anchor = colony.Forests[0].Anchor;
            var chosen = TreesOf(colony, anchor).Take(4).Select(n => n.Id).ToList();
            var snapshot = colony.ToSnapshot();
            var loaded = Reload(snapshot with
            {
                Nodes =
                [
                    .. snapshot.Nodes.Select(n => n.Id switch
                    {
                        var id when id == chosen[0] => n with { Amount = 0, RegrowProgress = 0, IsPlanted = false },
                        var id when id == chosen[1] => n with { Amount = 0, RegrowProgress = 0, IsPlanted = true },
                        var id when id == chosen[2] => n with { Amount = 3, RegrowProgress = 0, IsPlanted = false },
                        var id when id == chosen[3] => n with { Amount = 3, RegrowProgress = 0, IsPlanted = true },
                        _ => n,
                    }),
                ],
                Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Stopped),
                People = [.. snapshot.People.Select(p => p with { IsTakingTimeOff = !p.IsFounder, Order = null })],
                Stock = snapshot.Stock.ToDictionary(r => r.Key, _ => 100),
            });
            loaded.StayWithFounder();
            if (fallow)
            {
                Assert.Equal(CommandResult.Ok, loaded.SetForestFallow(anchor, fallow: true));
            }

            return loaded;
        }

        var resting = Prepare(fallow: true);
        var open = Prepare(fallow: false);
        resting.RunMinutes(2 * GameTime.MinutesPerDay);
        open.RunMinutes(2 * GameTime.MinutesPerDay);

        // Nó a nó, o pousio não muda como a árvore volta.
        Assert.Equal(
            open.Nodes.Select(n => (n.Id, n.Amount, n.IsPlanted)),
            resting.Nodes.Select(n => (n.Id, n.Amount, n.IsPlanted)));
        var chosen = TreesOf(open, open.Forests[0].Anchor).Take(4).ToList();
        Assert.Equal(1, chosen[0].Amount);
        Assert.Equal(2, chosen[1].Amount);
        Assert.Equal(4, chosen[2].Amount);
        Assert.Equal(5, chosen[3].Amount);
    }

    [Fact]
    public void The_same_seed_and_commands_give_the_same_forests()
    {
        Colony Play()
        {
            var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, seed: 7);
            colony.SetForestFallow(colony.Forests[0].Anchor, fallow: true);
            colony.Assign(colony.People[1].Id, Assignment.Wood);
            colony.RunMinutes(2 * GameTime.MinutesPerDay);
            return colony;
        }

        var first = Play();
        var second = Play();
        Assert.Equal(
            first.Forests.Select(f => (f.Anchor, f.TreeCount, f.AvailabilityPercent, f.Severity, f.Trend, f.IsFallow)),
            second.Forests.Select(f => (f.Anchor, f.TreeCount, f.AvailabilityPercent, f.Severity, f.Trend, f.IsFallow)));
        Assert.Equal(first.ToSnapshot().Forests, second.ToSnapshot().Forests);
        Assert.Equal(
            first.Chronicle.Where(e => e.Kind >= ChronicleKind.ForestFallow),
            second.Chronicle.Where(e => e.Kind >= ChronicleKind.ForestFallow));
    }

    [Fact]
    public void An_old_save_without_forest_state_loads_unknown_and_without_fallow()
    {
        var colony = TestGame.Start();
        var anchor = colony.Forests[0].Anchor;
        var degraded = WithForestAmount(colony, anchor, amount: 2);
        var old = Reload(degraded.ToSnapshot() with { Forests = [] });

        Assert.All(old.Forests, forest =>
        {
            Assert.Equal(ForestTrend.Unknown, forest.Trend);
            Assert.False(forest.IsFallow);
        });
        old.RunMinutes(5);
        Assert.DoesNotContain(old.Chronicle, e => e.Kind == ChronicleKind.ForestDegraded);
    }

    [Fact]
    public void Saving_mid_window_neither_duplicates_counters_nor_facts()
    {
        var colony = TestGame.Start();
        var anchor = colony.Forests[0].Anchor;
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(anchor, fallow: true));
        var snapshot = colony.ToSnapshot() with
        {
            Minute = (3L * GameTime.MinutesPerDay) - 30,
            Forests = [.. colony.ToSnapshot().Forests.Select(f => f.Anchor == anchor
                ? f with { ExtractedInWindow = 4, RegeneratedInWindow = 1, WindowStartMinute = 0 }
                : f)],
            Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Stopped),
            People = [.. colony.ToSnapshot().People.Select(p => p with { IsTakingTimeOff = !p.IsFounder, Order = null })],
        };
        var loaded = Reload(snapshot);
        loaded.StayWithFounder();
        Assert.Equal(4, loaded.ToSnapshot().Forests.First(f => f.Anchor == anchor).ExtractedInWindow);
        Assert.Single(loaded.Chronicle, e => e.Kind == ChronicleKind.ForestFallow);

        loaded.RunMinutes(31);
        Assert.Equal(ForestTrend.Falling, loaded.Forests.First(f => f.Anchor == anchor).Trend);
        Assert.Equal(0, loaded.ToSnapshot().Forests.First(f => f.Anchor == anchor).ExtractedInWindow);
        Assert.Single(loaded.Chronicle, e => e.Kind == ChronicleKind.ForestFallow);
    }
}
