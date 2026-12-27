using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Sem ordem por um tempo, quem lidera ajuda sozinho; a ordem do jogador vale acima de tudo.</summary>
public class HelpingTests
{
    private const int Day = 30;

    private static int Wait => TestGame.Rules.Founder.HelpAfterMinutes;

    /// <summary>Um assentamento em que falta de tudo, mais do que três moradores resolvem em duas horas.</summary>
    private static Colony Lacking(int water = 8, int food = 8, int wood = 0, Func<ColonySnapshot, ColonySnapshot>? change = null) =>
        CommunityTests.Start(Day, s => (change ?? (x => x))(s with
        {
            Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Water] = water, [ResourceKind.Food] = food, [ResourceKind.Wood] = wood },
        }));

    private static Colony Reload(Colony colony) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);

    private static bool IsOnOwnIdea(Colony colony) => colony.Founder.Order is { IsOwnIdea: true };

    [Fact]
    public void Without_orders_the_leader_waits_and_then_helps_with_what_is_missing()
    {
        var colony = Lacking();
        var left = colony.MinutesUntilHelp!.Value;
        Assert.InRange(left, Wait - 5, Wait);
        colony.RunMinutes(left - 1);
        Assert.Null(colony.Founder.Order);
        Assert.False(colony.IsFounderHelping);

        colony.RunUntil(() => IsOnOwnIdea(colony), 20);

        var goal = colony.Founder.Choice!.Goal;
        Assert.True(colony.ProgressOf(goal) < colony.TargetOf(goal) || goal is Goal.Works or Goal.Animals or Goal.Fields);
        Assert.Single(colony.Events, e => e.Kind == EventKind.FounderHelps);
        Assert.Null(colony.MinutesUntilHelp);
    }

    [Fact]
    public void An_order_replaces_at_once_whatever_the_leader_was_doing_and_keeps_the_load()
    {
        var kinds = new HashSet<OrderKind>();
        var colony = Lacking();
        var cell = colony.Camp;
        for (var i = 0; i < 3 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            if (!IsOnOwnIdea(colony) || !kinds.Add(colony.Founder.Order!.Kind))
            {
                continue;
            }

            // A mesma partida, com uma ordem no meio desta atividade.
            var other = Reload(colony);
            var cargo = other.Founder.Cargo;
            Assert.Equal(CommandResult.Ok, other.MoveFounder(cell));
            Assert.Equal((OrderKind.Move, false), (other.Founder.Order!.Kind, other.Founder.Order.IsOwnIdea));
            Assert.Null(other.Founder.Choice);
            Assert.Equal(cargo, other.Founder.Cargo);
            Assert.Equal(colony.Tools.Count, other.Tools.Count);
            other.RunUntil(() => other.Founder.Order is null, 600);
            Assert.InRange(other.MinutesUntilHelp ?? 0, Wait - 1, Wait);
        }

        Assert.Contains(OrderKind.Gather, kinds);
    }

    [Fact]
    public void Steering_by_hand_also_starts_the_wait_again()
    {
        var colony = Lacking();
        colony.RunUntil(() => IsOnOwnIdea(colony), Wait + 20);
        colony.SteerFounder(1, 0);
        Assert.Null(colony.Founder.Order);
        colony.RunMinutes(20);
        Assert.False(colony.IsFounderHelping);
        colony.SteerFounder(0, 0);
        colony.RunMinutes(Wait - 20);
        Assert.False(IsOnOwnIdea(colony));
    }

    [Fact]
    public void Told_to_stay_the_leader_does_not_help_until_told_so()
    {
        var colony = Lacking();
        Assert.Equal(CommandResult.Ok, colony.StayWithFounder());
        var place = colony.Founder.Position;
        for (var i = 0; i < 4 * Wait; i++)
        {
            colony.Tick();
            Assert.Null(colony.Founder.Order);
        }

        Assert.Equal(place, colony.Founder.Position);
        Assert.Null(colony.MinutesUntilHelp);

        // Dorme em casa e, de manhã, continua sem ajudar, também depois de salvar.
        var next = Reload(colony);
        next.RunUntilTime(Day + 1, 12);
        Assert.True(next.Founder.IsStaying);
        Assert.False(IsOnOwnIdea(next));

        Assert.Equal(CommandResult.Ok, next.HelpWithFounder());
        next.RunUntil(() => IsOnOwnIdea(next), 60);
        Assert.False(next.Founder.IsStaying);
    }

    [Fact]
    public void With_nothing_useful_to_do_the_leader_waits_and_says_why()
    {
        var colony = CommunityTests.Start(Day);
        colony.HelpWithFounder();
        colony.RunMinutes(30);
        Assert.True(colony.IsFounderHelping);
        Assert.Null(colony.Founder.Order);
        Assert.NotNull(colony.WhyIdle(colony.Founder));
        Assert.NotEqual(IdleKind.Deciding, colony.WhyIdle(colony.Founder)!.Kind);
    }

    [Fact]
    public void The_first_mission_and_stopped_goals_are_left_to_the_player()
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario);
        var mission = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, colony.ToSnapshot() with { Mission = MissionStage.Camping }, TestGame.Scenario);
        mission.RunMinutes(3 * Wait);
        Assert.False(IsOnOwnIdea(mission));

        var stopped = Lacking();
        foreach (var goal in Enum.GetValues<Goal>())
        {
            stopped.SetPriority(goal, PriorityLevel.Stopped);
        }

        for (var i = 0; i < 3 * Wait; i++)
        {
            stopped.Tick();
            Assert.False(IsOnOwnIdea(stopped));
        }
    }

    [Fact]
    public void The_leader_sleeps_at_night_goes_on_in_the_morning_and_spends_no_coins()
    {
        var colony = Lacking();
        colony.HelpWithFounder();
        var coins = colony.Founder.Coins;
        var helped = new HashSet<int>();
        for (var i = 0; i < 4 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            Assert.False(IsOnOwnIdea(colony) && colony.IsNight && colony.Founder.Order!.Kind is not (OrderKind.Rest or OrderKind.Move) && colony.Time.Minute > 10);
            Assert.False(IsOnOwnIdea(colony) && colony.Founder.Order!.Kind is OrderKind.Shop or OrderKind.Bank or OrderKind.Pastime);
            if (IsOnOwnIdea(colony))
            {
                helped.Add(colony.Time.Day);
            }
        }

        Assert.True(helped.Count > 1);
        Assert.Equal(coins, colony.Founder.Coins);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void In_the_morning_the_leader_gets_up_with_the_others_unless_told_to_stay(bool stays)
    {
        var colony = Lacking();
        colony.RunUntil(() => colony.Time.Hour == 17, GameTime.MinutesPerDay);
        colony.MoveFounder(colony.Camp);
        if (stays)
        {
            colony.StayWithFounder();
        }

        colony.RunUntil(() => colony.IsNight, GameTime.MinutesPerDay);
        colony.RunUntil(() => !colony.IsNight, GameTime.MinutesPerDay);
        colony.RunMinutes(20);
        Assert.Contains(colony.People, p => !p.IsFounder && p.Order is { Kind: not OrderKind.Rest });
        Assert.Equal(!stays, IsOnOwnIdea(colony));
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(colony.Camp));
        Assert.False(IsOnOwnIdea(colony));
    }

    [Fact]
    public void Saving_in_the_middle_changes_nothing()
    {
        var colony = Lacking();
        colony.RunUntil(() => IsOnOwnIdea(colony), Wait + 20);
        colony.RunMinutes(25);
        var copy = Reload(colony);
        colony.RunMinutes(GameTime.MinutesPerDay);
        copy.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(copy.ToSnapshot()));
    }
}
