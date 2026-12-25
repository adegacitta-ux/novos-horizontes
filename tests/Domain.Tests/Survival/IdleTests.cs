using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>A causa mostrada para quem está parado é a mesma que o fez parar.</summary>
public class IdleTests
{
    private static readonly Dictionary<ResourceKind, int> Plenty =
        new() { [ResourceKind.Water] = 40, [ResourceKind.Food] = 40, [ResourceKind.Wood] = 40, [ResourceKind.Stone] = 40 };

    [Fact]
    public void Nobody_is_idle_for_a_reason_at_night_or_when_leading()
    {
        var colony = Settled(Plenty);
        Assert.Null(colony.WhyIdle(colony.Founder));
        while (!colony.IsNight)
        {
            colony.Tick();
        }

        Assert.All(colony.People, p => Assert.Null(colony.WhyIdle(p)));
    }

    [Fact]
    public void Before_the_settlement_it_says_there_is_no_task_and_what_blocks_one()
    {
        var colony = TestGame.Start();
        colony.Assign(2, Assignment.None);
        Assert.Equal(IdleKind.NoTask, colony.WhyIdle(colony.People[1])!.Kind);

        colony = Changed(colony, s => s with { Minute = s.Minute + (3 * GameTime.MinutesPerDay) });
        Assert.Equal(CommandResult.Ok, colony.Assign(3, Assignment.Food));
        colony = Changed(colony, s => s with { Nodes = Without(s, NodeKind.BerryBush) });
        Assert.Equal((IdleKind.SourceEmpty, Assignment.Food), (colony.WhyIdle(colony.People[2])!.Kind, colony.WhyIdle(colony.People[2])!.Work));
    }

    [Fact]
    public void With_everything_stored_the_goals_are_met()
    {
        var colony = Settled(Plenty);
        colony.SetPriority(Goal.Hides, PriorityLevel.Stopped);
        Assert.Equal(IdleKind.GoalsMet, CauseOf(colony).Kind);
    }

    [Fact]
    public void Work_that_the_player_stopped_is_named()
    {
        var colony = Settled(With(ResourceKind.Wood, 0));
        colony.SetPriority(Goal.Wood, PriorityLevel.Stopped);
        Assert.Equal(new IdleCause(IdleKind.Stopped, Assignment.Wood, Goal.Wood), CauseOf(colony));

        // Em Parar, mas sem falta: não é isso que deixa a pessoa parada.
        colony = Settled(Plenty);
        colony.SetPriority(Goal.Wood, PriorityLevel.Stopped);
        Assert.Equal(IdleKind.GoalsMet, CauseOf(colony).Kind);
    }

    [Fact]
    public void Missing_and_taken_tools_are_told_apart()
    {
        var empty = Changed(Settled(With(ResourceKind.Food, 5)), s => s with { Nodes = Without(s, NodeKind.BerryBush), Tools = [], Animals = [] });
        Assert.NotEqual(IdleKind.NoTool, CauseOf(empty).Kind);

        var hunger = Changed(Settled(With(ResourceKind.Food, 5)), s => s with { Nodes = Without(s, NodeKind.BerryBush), Tools = [], Minute = s.Minute + (4 * GameTime.MinutesPerDay) });
        Assert.Equal((IdleKind.NoTool, Assignment.Hunt), (CauseOf(hunger).Kind, CauseOf(hunger).Work));

        var taken = Changed(hunger, s => s with { Tools = [new ToolSnapshot(1, ToolKind.Spear, 30, s.People[1].Id)] });
        Assert.Equal((IdleKind.ToolInUse, 1, ToolKind.Spear), (CauseOf(taken).Kind, CauseOf(taken).Count, CauseOf(taken).Tool));
    }

    [Fact]
    public void Repairs_without_wood_say_how_much_is_missing()
    {
        var colony = Changed(Settled(With(ResourceKind.Wood, 0)), s => s with
        {
            Nodes = Without(s, NodeKind.Tree),
            Buildings = [.. s.Buildings.Select(b => b with { Condition = 1 })],
        });
        colony.SetPriority(Goal.Wood, PriorityLevel.Stopped);
        var cause = CauseOf(colony);
        Assert.True(cause.Kind is IdleKind.GoalsMet or IdleKind.NoMaterial, cause.ToString());
    }

    [Fact]
    public void When_others_are_enough_it_counts_them()
    {
        var colony = Settled(With(ResourceKind.Stone, 5));
        colony.RunMinutes(30);
        var idle = colony.People.Where(p => colony.WhyIdle(p) is { Kind: IdleKind.EnoughHands }).ToList();
        Assert.NotEmpty(idle);
        Assert.All(idle, p => Assert.InRange(colony.WhyIdle(p)!.Count, 1, 3));
    }

    [Fact]
    public void Looking_for_the_cause_changes_nothing()
    {
        var (watched, alone) = (Settled(With(ResourceKind.Wood, 4)), Settled(With(ResourceKind.Wood, 4)));
        for (var i = 0; i < 3 * GameTime.MinutesPerDay; i++)
        {
            watched.Tick();
            alone.Tick();
            foreach (var person in watched.People)
            {
                watched.WhyIdle(person);
            }
        }

        Assert.Equal(alone.People.Select(p => (p.Position, p.Health, p.Order?.Kind)), watched.People.Select(p => (p.Position, p.Health, p.Order?.Kind)));
        Assert.Equal(alone.Stock.Values, watched.Stock.Values);
    }

    /// <summary>Um ano de assentamento: ninguém parado de dia fica sem causa conhecida.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Every_idle_moment_has_a_known_cause(int seed)
    {
        var colony = WinterTests.PlayUntilWinter(seed, hasFirewood: true, hasCoats: true);
        var seen = new Dictionary<IdleKind, int>();
        while (colony.Time.Day < 26 && !colony.IsOver)
        {
            if (colony.PendingDilemma is { } dilemma)
            {
                colony.Decide(Colony.ChoicesOf(dilemma)[0]);
            }

            colony.Tick();
            foreach (var cause in colony.People.Where(p => p.Order is null && p.Cargo is null).Select(colony.WhyIdle).OfType<IdleCause>())
            {
                seen[cause.Kind] = seen.GetValueOrDefault(cause.Kind) + 1;
            }
        }

        Assert.DoesNotContain(IdleKind.Unknown, seen.Keys);
        Assert.True(seen.GetValueOrDefault(IdleKind.Deciding) < seen.Values.Sum() / 4, string.Join(", ", seen));
    }

    private static Colony Settled(Dictionary<ResourceKind, int> stock) => Changed(SettlementTests.StartSettlement(stock), s => s with
    {
        People = [.. s.People.Select(p => p with { Order = null, StepTarget = null, Choice = null, Assignment = Assignment.None })],
    });

    private static Dictionary<ResourceKind, int> With(ResourceKind resource, int amount) => new(Plenty) { [resource] = amount };

    private static List<NodeSnapshot> Without(ColonySnapshot snapshot, NodeKind kind) =>
        [.. snapshot.Nodes.Select(n => n.Kind == kind ? n with { Amount = 0 } : n)];

    private static Colony Changed(Colony colony, Func<ColonySnapshot, ColonySnapshot> change) =>
        Colony.FromSnapshot(colony.Rules, TestGame.Map, change(colony.ToSnapshot()), TestGame.Scenario);

    private static IdleCause CauseOf(Colony colony) => colony.WhyIdle(colony.People[2])!;
}
