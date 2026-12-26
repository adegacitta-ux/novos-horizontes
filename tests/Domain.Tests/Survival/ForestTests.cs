using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>
/// A mata que lembra: agrupamentos derivados das árvores, contadores por estação, pousio que
/// redireciona a coleta automática e diagnóstico. Como a árvore cresce está em TreeGrowthTests.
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
        var cut = WithForestAmount(colony, near.Anchor, colony.CapacityOf(TreesOf(colony, near.Anchor)[0]) / 2);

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
        // Três árvores da mesma mata: um toco, uma muda plantada e uma adulta com parte da madeira.
        Colony Prepare(bool fallow)
        {
            var colony = TestGame.Start();
            var anchor = colony.Forests[0].Anchor;
            var chosen = TreesOf(colony, anchor).Take(3).Select(n => n.Id).ToList();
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
                        _ => n,
                    }),
                ],
                Priorities = Enum.GetValues<Goal>().ToDictionary(g => g, _ => PriorityLevel.Stopped),
                People = [.. snapshot.People.Select(p => p with { IsTakingTimeOff = !p.IsFounder, Order = null })],
                // Barracas prontas: ninguém coleta madeira para a própria casa durante a medição.
                Buildings =
                [
                    .. snapshot.People.Select(p => new BuildingSnapshot(
                        p.Id, BuildingKind.Tent, new GridPosition(16 + p.Id, 17), 90, true, p.Id)),
                ],
                NextBuildingId = 10,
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
            open.Nodes.Select(n => (n.Id, n.Amount, n.Stage, n.IsPlanted)),
            resting.Nodes.Select(n => (n.Id, n.Amount, n.Stage, n.IsPlanted)));
        var chosen = TreesOf(open, open.Forests[0].Anchor).Take(3).ToList();
        Assert.Equal((TreeStage.Stump, 0), (chosen[0].Stage, chosen[0].Amount));
        Assert.Equal((TreeStage.Young, open.Rules.Forest.YoungWood), (chosen[1].Stage, chosen[1].Amount));
        Assert.Equal((TreeStage.Adult, 4), (chosen[2].Stage, chosen[2].Amount));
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
        Assert.Equivalent(
            first.Forests.Select(f => (f.Anchor, f.TreeCount, f.AvailabilityPercent, f.Severity, f.Trend, f.IsFallow)),
            second.Forests.Select(f => (f.Anchor, f.TreeCount, f.AvailabilityPercent, f.Severity, f.Trend, f.IsFallow)));
        Assert.Equivalent(first.ToSnapshot().Forests, second.ToSnapshot().Forests);
        Assert.Equivalent(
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

    [Fact]
    public void An_automatic_order_already_under_way_abandons_a_forest_that_enters_fallow()
    {
        var colony = TestGame.StartWithWood(wood: 0);
        var ana = colony.People[1];
        Assert.Equal(CommandResult.Ok, colony.Assign(ana.Id, Assignment.Wood));
        colony.RunUntil(() => ana.Order is { Kind: OrderKind.Gather, TargetId: { } id }
            && colony.Nodes.First(n => n.Id == id).Kind == NodeKind.Tree);
        var abandoned = colony.Nodes.First(n => n.Id == ana.Order!.TargetId);
        var anchor = colony.ForestOf(abandoned)!.Anchor;
        var extractedBefore = colony.ToSnapshot().Forests.First(f => f.Anchor == anchor).ExtractedInWindow;

        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(anchor, fallow: true));

        // Não basta parar: ela replaneja e o novo destino é uma árvore da outra mata.
        colony.RunUntil(() => ana.Order is { Kind: OrderKind.Gather, TargetId: { } id }
            && colony.Nodes.First(n => n.Id == id) is { Kind: NodeKind.Tree } target
            && colony.ForestOf(target)!.Anchor != anchor, 2 * GameTime.MinutesPerDay);
        var replanned = colony.Nodes.First(n => n.Id == ana.Order!.TargetId);
        Assert.NotEqual(abandoned.Id, replanned.Id);
        Assert.NotEqual(anchor, colony.ForestOf(replanned)!.Anchor);
        Assert.Equal(extractedBefore,
            colony.ToSnapshot().Forests.First(f => f.Anchor == anchor).ExtractedInWindow);
    }

    [Fact]
    public void Wood_for_ones_own_tent_also_respects_the_fallow()
    {
        var ana = 2;
        var colony = CommunityTests.Start(40, s => s with
        {
            Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? 0 : 100),
            Buildings = [.. s.Buildings.Where(b => !(b.Kind == BuildingKind.Tent && b.OwnerId == ana))],
            People = [.. s.People.Select(p => p.Id == ana ? p with { Order = null, Cargo = null } : p)],
        });
        colony.StayWithFounder();
        var person = colony.People.First(p => p.Id == ana);
        var near = colony.Forests.OrderBy(f => f.Anchor.DistanceTo(person.Position)).First();
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(near.Anchor, fallow: true));

        colony.RunUntil(() => person.Order is { Kind: OrderKind.Gather, ForHome: true, TargetId: { } id }
            && colony.Nodes.First(n => n.Id == id).Kind == NodeKind.Tree, GameTime.MinutesPerDay);
        var target = colony.Nodes.First(n => n.Id == person.Order!.TargetId);
        Assert.NotEqual(near.Anchor, colony.ForestOf(target)!.Anchor);
    }

    [Fact]
    public void A_business_job_also_respects_the_fallow()
    {
        var (ana, bento, day) = (2, 3, 40);
        var camp = TestGame.Scenario.Camp;
        var colony = CommunityTests.Start(day, s => s with
        {
            Minute = s.Minute - 5,
            Stock = s.Stock.ToDictionary(r => r.Key, _ => 100),
            Buildings =
            [
                .. s.Buildings,
                new BuildingSnapshot(95, BuildingKind.Market, new GridPosition(camp.X + 4, camp.Y + 1), 240, true),
                new BuildingSnapshot(96, BuildingKind.Workshop, new GridPosition(camp.X + 4, camp.Y + 5), 360, true, ana),
            ],
            NextBuildingId = 97,
            Businesses =
            [
                new Business(1, ana, ana, ResourceKind.Wood, 96, day - 3, 100, TestGame.Rules.Businesses.StartWage)
                {
                    Employees = [new Employee(bento, day - 1)],
                },
            ],
            LastBusinessDay = day,
            Chest = 1,
            CoinsIssued = 201,
            People = [.. s.People.Select(p => p with { Coins = p.Id == ana ? 100 : 0, Order = null, Cargo = null })],
        });
        colony.StayWithFounder();
        var worker = colony.People.First(p => p.Id == bento);
        var near = colony.Forests.OrderBy(f => f.Anchor.DistanceTo(worker.Position)).First();
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(near.Anchor, fallow: true));

        colony.RunUntil(() => worker.Order is { Kind: OrderKind.Gather, ForSale: true, BusinessId: 1, TargetId: { } id }
            && colony.Nodes.First(n => n.Id == id).Kind == NodeKind.Tree, GameTime.MinutesPerDay);
        var target = colony.Nodes.First(n => n.Id == worker.Order!.TargetId);
        Assert.NotEqual(near.Anchor, colony.ForestOf(target)!.Anchor);
    }

    [Fact]
    public void Gathering_to_sell_at_the_market_also_respects_the_fallow()
    {
        var ana = 2;
        var camp = TestGame.Scenario.Camp;
        var colony = CommunityTests.Start(40, s => s with
        {
            Stock = s.Stock.ToDictionary(r => r.Key, _ => 100),
            Buildings =
            [
                .. s.Buildings,
                new BuildingSnapshot(95, BuildingKind.Market, new GridPosition(camp.X + 4, camp.Y + 1), 240, true),
            ],
            NextBuildingId = 96,
            Chest = 1,
            CoinsIssued = 1,
            People =
            [
                .. s.People.Select(p => p.Id == ana
                    ? p with
                    {
                        Coins = 0,
                        Order = null,
                        Cargo = null,
                        Trade = new Trade(Goal.Wood, 30),
                        GoalMinutes = new Dictionary<Goal, int> { [Goal.Wood] = TestGame.Rules.Trades.SkilledFrom },
                    }
                    : p with { Coins = 0 }),
            ],
        });
        colony.StayWithFounder();
        var seller = colony.People.First(p => p.Id == ana);
        var near = colony.Forests.OrderBy(f => f.Anchor.DistanceTo(seller.Position)).First();
        Assert.Equal(CommandResult.Ok, colony.SetForestFallow(near.Anchor, fallow: true));

        colony.RunUntil(() => seller.Order is { Kind: OrderKind.Gather, ForSale: true, BusinessId: null, TargetId: { } id }
            && colony.Nodes.First(n => n.Id == id).Kind == NodeKind.Tree, 2 * GameTime.MinutesPerDay);
        var target = colony.Nodes.First(n => n.Id == seller.Order!.TargetId);
        Assert.NotEqual(near.Anchor, colony.ForestOf(target)!.Anchor);
    }

    [Fact]
    public void Severity_thresholds_put_the_exact_limit_in_the_upper_band()
    {
        // Convenção: atenção abaixo de 60, severa abaixo de 40, crítica abaixo de 20.
        // Nos pontos exatos vale a faixa superior: 60 Normal, 40 Atenção, 20 Severa.
        var colony = TestGame.Start();
        var anchor = colony.Forests.OrderBy(f => f.TreeCount).First().Anchor;
        var trees = TreesOf(colony, anchor);
        var capacity = trees.Count * colony.Rules.Nodes[NodeKind.Tree].Capacity;

        Colony AtPercent(int percent)
        {
            // Menor total cuja porcentagem inteira é exatamente o valor pedido.
            var total = Enumerable.Range(0, capacity + 1).First(x => 100 * x / capacity == percent);
            var remaining = total;
            var amounts = trees.ToDictionary(n => n.Id, _ =>
            {
                var amount = Math.Min(colony.Rules.Nodes[NodeKind.Tree].Capacity, remaining);
                remaining -= amount;
                return amount;
            });
            var snapshot = colony.ToSnapshot();
            return Reload(snapshot with
            {
                Nodes = [.. snapshot.Nodes.Select(n => amounts.TryGetValue(n.Id, out var amount)
                    ? n with { Amount = amount }
                    : n)],
            });
        }

        foreach (var (percent, severity) in new[]
        {
            (60, ForestSeverity.Normal), (59, ForestSeverity.Attention),
            (40, ForestSeverity.Attention), (39, ForestSeverity.Severe),
            (20, ForestSeverity.Severe), (19, ForestSeverity.Critical),
        })
        {
            var diagnosis = AtPercent(percent).Forests.First(f => f.Anchor == anchor);
            Assert.Equal(percent, diagnosis.AvailabilityPercent);
            Assert.Equal(severity, diagnosis.Severity);
        }
    }

    [Fact]
    public void With_every_forest_in_fallow_the_settlement_does_other_work()
    {
        // Falta água e falta madeira: ninguém fica preso à madeira que não pode cortar.
        var colony = RestEveryForest(SettlementTests.StartSettlement(StockWith(water: 0)));
        colony.RunMinutes(180);

        Assert.True(colony.WorkersOn(Goal.Water) > 0);
        Assert.Equal(0, colony.WorkersOn(Goal.Wood));
        Assert.DoesNotContain(colony.People, person => person.Assignment == Assignment.Wood);
    }

    [Fact]
    public void With_every_forest_in_fallow_an_idle_resident_says_so()
    {
        var colony = RestEveryForest(SettlementTests.StartSettlement(StockWith(water: 40)));
        colony.SetPriority(Goal.Hides, PriorityLevel.Stopped);
        colony.RunMinutes(120);

        Assert.DoesNotContain(colony.People, person => person.Choice?.Goal == Goal.Wood);
        var causes = colony.People.Select(colony.WhyIdle).OfType<IdleCause>().ToList();
        Assert.Contains(causes, cause => cause is { Kind: IdleKind.ForestFallow, Work: Assignment.Wood });
        Assert.DoesNotContain(causes, cause => cause.Kind == IdleKind.Deciding);
    }

    [Fact]
    public void A_resident_without_a_tent_says_the_forests_are_in_fallow()
    {
        var colony = CommunityTests.Start(40, s => s with
        {
            Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? 0 : 100),
            Buildings = [.. s.Buildings.Where(b => !(b.Kind == BuildingKind.Tent && b.OwnerId == 2))],
            People = [.. s.People.Select(p => p.Id == 2 ? p with { Order = null, Cargo = null } : p)],
        });
        RestEveryForest(colony);
        var ana = colony.People.First(p => p.Id == 2);

        colony.RunUntil(() => colony.WhyIdle(ana) is { Kind: IdleKind.ForestFallow }, GameTime.MinutesPerDay);
    }

    [Fact]
    public void The_founder_stops_cutting_and_says_why_when_every_forest_enters_fallow()
    {
        var colony = TestGame.StartWithWood(wood: 0);
        var tree = colony.Nodes.Where(n => n.Kind == NodeKind.Tree)
            .OrderBy(n => n.Position.DistanceTo(colony.Founder.Position)).First();
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(tree.Id));
        RestEveryForest(colony);

        // A árvore pedida é cortada e entregue; o corte só não segue sozinho para a próxima.
        colony.RunUntil(() => colony.Founder.CuttingHalt is not null, GameTime.MinutesPerDay);
        Assert.Equal(IdleKind.ForestFallow, colony.Founder.CuttingHalt!.Kind);
    }

    [Fact]
    public void Helping_on_their_own_the_founder_also_spares_a_resting_forest()
    {
        var colony = RestEveryForest(CommunityTests.Start(30, s => s with { Stock = StockWith(water: 8) }));
        var helped = false;
        for (var i = 0; i < GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            if (colony.Founder.Order is not { IsOwnIdea: true } order)
            {
                continue;
            }

            helped = true;
            Assert.DoesNotContain(colony.Nodes, n => n.Kind == NodeKind.Tree && order.Kind == OrderKind.Gather && n.Id == order.TargetId);
        }

        Assert.True(helped);
    }

    [Fact]
    public void With_every_forest_in_fallow_the_market_sells_something_else()
    {
        var camp = TestGame.Scenario.Camp;
        var colony = RestEveryForest(CommunityTests.Start(40, s => s with
        {
            Stock = s.Stock.ToDictionary(r => r.Key, _ => 100),
            Buildings =
            [
                .. s.Buildings,
                new BuildingSnapshot(95, BuildingKind.Market, new GridPosition(camp.X + 4, camp.Y + 1), 240, true),
            ],
            NextBuildingId = 96,
            Prices = new Dictionary<ResourceKind, int> { [ResourceKind.Food] = 1, [ResourceKind.Wood] = 6 },
        }));

        colony.RunUntil(
            () => colony.People.Any(person => person.Order is { ForSale: true, Good: ResourceKind.Food }), GameTime.MinutesPerDay);
        Assert.DoesNotContain(colony.People, person => person.Order is { ForSale: true, Good: ResourceKind.Wood });
    }

    private static Dictionary<ResourceKind, int> StockWith(int water) => new()
    {
        [ResourceKind.Water] = water,
        [ResourceKind.Food] = 40,
        [ResourceKind.Wood] = 0,
        [ResourceKind.Stone] = 40,
    };

    private static Colony RestEveryForest(Colony colony)
    {
        foreach (var forest in colony.Forests)
        {
            Assert.Equal(CommandResult.Ok, colony.SetForestFallow(forest.Anchor, fallow: true));
        }

        return colony;
    }
}
