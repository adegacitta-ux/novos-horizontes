using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Um clique basta para o fundador cortar até a meta de madeira, e ele sabe dizer por que parou.</summary>
public class CuttingTests
{
    /// <summary>Um acampamento sem noite de lobos, árvore que cresce de novo nem mata antiga, para a conta da madeira fechar.</summary>
    private static Colony Start(int wood = 0, int reserve = 4, bool needsAxe = false, int? startDay = null)
    {
        var stock = new Dictionary<ResourceKind, int>(TestGame.Scenario.Stock) { [ResourceKind.Wood] = wood };
        return Colony.Start(RulesWith(reserve, needsAxe, startDay ?? TestGame.Rules.Settlement.StartDay), TestGame.Map, TestGame.Scenario with { Stock = stock });
    }

    private static GameRules RulesWith(int reserve, bool needsAxe, int startDay) => TestGame.Rules with
    {
        Nodes = TestGame.Rules.Nodes.ToDictionary(
            n => n.Key, n => n.Key == NodeKind.Tree ? n.Value with { RegrowMinutes = 0, RequiresTool = needsAxe } : n.Value),
        Forest = TestGame.Rules.Forest with { OldForestWood = 0 },
        Settlement = TestGame.Rules.Settlement with
        {
            StartDay = startDay,
            ReservePerPerson = TestGame.Rules.Settlement.ReservePerPerson.ToDictionary(r => r.Key, r => r.Key == ResourceKind.Wood ? reserve : r.Value),
        },
    };

    private static Colony Reload(ColonySnapshot snapshot, GameRules rules) =>
        Colony.FromSnapshot(rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(snapshot)), TestGame.Scenario);

    /// <summary>Manda cortar a árvore mais perto do fundador e devolve qual foi.</summary>
    private static int Cut(Colony colony)
    {
        var tree = colony.Nodes.Where(n => n is { Kind: NodeKind.Tree, Amount: > 0 }).OrderBy(n => n.Position.DistanceTo(colony.Founder.Position))
            .First(n => colony.GatherWithFounder(n.Id) == CommandResult.Ok);
        Assert.Equal(CuttingStep.Asked, colony.Founder.Order?.Cutting);
        return tree.Id;
    }

    private static bool Halted(Colony colony) => colony.Founder.CuttingHalt is not null;

    private static int WoodInTheWorld(Colony colony) =>
        colony.Stock[ResourceKind.Wood] + colony.Nodes.Where(n => n.Kind == NodeKind.Tree).Sum(n => n.Amount)
        + colony.People.Where(p => p.Cargo?.Resource == ResourceKind.Wood).Sum(p => p.Cargo!.Value.Amount);

    [Fact]
    public void One_click_reaches_the_wood_goal_through_more_than_one_tree()
    {
        var colony = Start();
        var first = Cut(colony);
        var trees = new HashSet<int>();
        var before = WoodInTheWorld(colony);
        colony.RunUntil(() =>
        {
            Assert.Equal(before, WoodInTheWorld(colony));
            if (colony.Founder.Order?.Cutting is not null)
            {
                trees.Add(colony.Founder.Order.TargetId!.Value);
            }

            return Halted(colony);
        });

        Assert.Contains(first, trees);
        Assert.True(trees.Count > 1);
        Assert.Equal(IdleKind.GoalsMet, colony.Founder.CuttingHalt?.Kind);
        Assert.True(colony.ProgressOf(Goal.Wood) >= colony.TargetOf(Goal.Wood));
        Assert.Null(colony.Founder.Cargo);
    }

    [Fact]
    public void The_tree_the_player_asked_for_is_cut_even_with_the_goal_met()
    {
        var colony = Start(wood: 20);
        Assert.True(colony.ProgressOf(Goal.Wood) >= colony.TargetOf(Goal.Wood));
        var tree = Cut(colony);
        colony.RunUntil(() => Halted(colony));

        Assert.Equal(0, colony.Nodes.First(n => n.Id == tree).Amount);
        Assert.Equal(28, colony.Stock[ResourceKind.Wood]);
        Assert.Equal(IdleKind.GoalsMet, colony.Founder.CuttingHalt?.Kind);
    }

    [Fact]
    public void A_full_store_and_stopped_wood_end_the_work_with_the_real_reason()
    {
        var stopped = Start(startDay: 1);
        Cut(stopped);
        stopped.RunUntil(() => stopped.Founder.Order?.Cutting == CuttingStep.Following);
        Assert.Equal(CommandResult.Ok, stopped.SetPriority(Goal.Wood, PriorityLevel.Stopped));
        stopped.RunUntil(() => Halted(stopped));
        Assert.Equal(IdleKind.Stopped, stopped.Founder.CuttingHalt?.Kind);

        var plenty = Start(wood: 37, reserve: 500);
        Assert.Equal(plenty.StorageCapacity, plenty.TargetOf(Goal.Wood));
        Cut(plenty);
        plenty.RunUntil(() => Halted(plenty));
        Assert.Equal(plenty.StorageCapacity, plenty.Stock[ResourceKind.Wood]);
        Assert.Equal(IdleKind.StockFull, plenty.Founder.CuttingHalt?.Kind);
    }

    [Fact]
    public void Without_more_trees_he_stops_and_says_so()
    {
        var colony = Start();
        var only = colony.Nodes.First(n => n.Kind == NodeKind.Tree).Id;
        colony = Reload(colony.ToSnapshot() with
        {
            Nodes = [.. colony.ToSnapshot().Nodes.Select(n => n.Id == only || n.Kind != NodeKind.Tree ? n : n with { Amount = 0 })],
        }, colony.Rules);
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(only));
        colony.RunUntil(() => Halted(colony));
        Assert.Equal(IdleKind.SourceEmpty, colony.Founder.CuttingHalt?.Kind);
        Assert.Null(colony.Founder.Cargo);
    }

    [Fact]
    public void Without_a_free_axe_he_stops_when_cutting_needs_one()
    {
        var colony = Start(needsAxe: true);
        colony = Reload(colony.ToSnapshot() with { Tools = [new ToolSnapshot(1, ToolKind.Axe, 3)] }, colony.Rules);
        Cut(colony);
        colony.RunUntil(() => Halted(colony));
        Assert.Equal(IdleKind.NoTool, colony.Founder.CuttingHalt?.Kind);
    }

    [Fact]
    public void Clicking_the_same_tree_again_and_again_does_not_slow_him_down()
    {
        Assert.Equal(MinutesToFirstLog(clicksEveryMinute: false), MinutesToFirstLog(clicksEveryMinute: true));

        static int MinutesToFirstLog(bool clicksEveryMinute)
        {
            var colony = Start();
            Cut(colony);
            var tree = colony.Founder.Order!.TargetId!.Value;
            var minutes = 0;
            for (; colony.Founder.Cargo is null && minutes < 1000; minutes++)
            {
                if (clicksEveryMinute)
                {
                    Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(tree));
                }

                colony.Tick();
            }

            Assert.NotNull(colony.Founder.Cargo);
            return minutes;
        }
    }

    [Fact]
    public void Another_order_replaces_the_work_at_once_and_a_break_does_not()
    {
        var colony = Start(reserve: 12);
        Cut(colony);
        colony.RunUntil(() => colony.Founder.IsTakingBreak, 3000);
        colony.RunUntil(() => !colony.Founder.IsTakingBreak);
        colony.RunMinutes(1);
        Assert.NotNull(colony.Founder.Order?.Cutting);

        Assert.Equal(CommandResult.Ok, colony.MoveFounder(colony.Camp));
        Assert.Null(colony.Founder.Order?.Cutting);
        colony.RunUntil(() => colony.Founder.Order is null);
        colony.RunMinutes(60);
        Assert.Null(colony.Founder.Order?.Cutting);
        Assert.Null(colony.Founder.CuttingHalt);
    }

    [Fact]
    public void Night_interrupts_between_loads_and_he_goes_on_in_the_morning()
    {
        var colony = Start(reserve: 12);
        colony.RunUntil(() => colony.Time.Hour == 17);
        Cut(colony);
        colony.RunUntil(() => Halted(colony));
        Assert.True(colony.IsNight);
        Assert.Equal(IdleKind.Nightfall, colony.Founder.CuttingHalt?.Kind);
        colony.RunUntil(() => !colony.IsNight);
        colony.RunMinutes(5);
        Assert.Equal(CuttingStep.Following, colony.Founder.Order?.Cutting);
    }

    [Fact]
    public void Saving_in_the_middle_changes_nothing()
    {
        var colony = Start();
        Cut(colony);
        colony.RunUntil(() => colony.Founder.Order?.Cutting == CuttingStep.Following);
        var copy = Reload(colony.ToSnapshot(), colony.Rules);
        colony.RunMinutes(2000);
        copy.RunMinutes(2000);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(copy.ToSnapshot()));
    }
}
