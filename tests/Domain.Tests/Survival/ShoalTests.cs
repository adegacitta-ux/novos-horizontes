using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O que se pesca sai do cardume, e a volta depende de quantos peixes sobraram.</summary>
public class ShoalTests
{
    private const int Day = 12;

    private static readonly int Capacity = TestGame.Rules.Nodes[NodeKind.FishSpot].Capacity;

    /// <summary>Um acampamento sem ninguém pescando, com os cardumes nas quantidades pedidas.</summary>
    private static Colony Start(Func<int, int> amountOf)
    {
        var index = 0;
        return CommunityTests.Start(Day, s => s with
        {
            Nodes = [.. s.Nodes.Select(n => n.Kind == NodeKind.FishSpot
                ? n with { Amount = amountOf(index++), RegrowProgress = 0, IsThin = false, AmountBefore = null, AmountAtMidnight = null } : n)],
            Tools = [.. s.Tools!.Where(t => TestGame.Rules.Tools[t.Kind].Node != NodeKind.FishSpot)],
        });
    }

    private static List<ResourceNode> ShoalsOf(Colony colony) => [.. colony.Nodes.Where(n => n.Kind == NodeKind.FishSpot)];

    private static Colony Reload(Colony colony) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);

    /// <summary>Peixes que voltam em um dia, sem vara nem rede no acampamento.</summary>
    private static int GrowthInADay(int amount)
    {
        var colony = Start(_ => amount);
        var before = ShoalsOf(colony).Sum(s => s.Amount);
        colony.RunMinutes(GameTime.MinutesPerDay);
        return ShoalsOf(colony).Sum(s => s.Amount) - before;
    }

    [Fact]
    public void Half_a_shoal_recovers_faster_than_a_few_fish_or_a_crowded_spot()
    {
        var (few, half, crowded) = (GrowthInADay(1), GrowthInADay(Capacity / 2), GrowthInADay(Capacity - 2));
        Assert.True(half > 2 * few, $"poucos {few}, metade {half}");
        Assert.True(half > crowded, $"metade {half}, cheio {crowded}");
    }

    [Fact]
    public void An_empty_shoal_left_alone_comes_back_and_takes_days()
    {
        var colony = Start(_ => 0);
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.All(ShoalsOf(colony), s => Assert.True(s.Amount < Capacity / 2));

        colony.RunUntil(() => ShoalsOf(colony).All(s => s.Amount >= Capacity / 2), 30 * GameTime.MinutesPerDay);
        Assert.DoesNotContain(ShoalsOf(colony), s => s.IsThin);
    }

    [Fact]
    public void Fewer_fish_make_each_one_take_longer()
    {
        var colony = Start(i => i switch { 0 => Capacity, 1 => Capacity / 2, 2 => Capacity / 4, _ => 1 });
        var rates = ShoalsOf(colony).Select(colony.CatchPercentOf).ToList();
        Assert.Equal([100, 100], rates.Take(2));
        Assert.InRange(rates[2], rates[3] + 1, 99);
        Assert.InRange(rates[3], TestGame.Rules.Shoals.LeastCatchPercent, 50);
    }

    [Fact]
    public void Every_fish_caught_leaves_its_shoal()
    {
        // Sem volta nenhuma, o que saiu dos cardumes tem de ser igual ao que entrou nas mãos.
        var still = TestGame.Rules with
        {
            Nodes = new Dictionary<NodeKind, NodeRule>(TestGame.Rules.Nodes)
            {
                [NodeKind.FishSpot] = TestGame.Rules.Nodes[NodeKind.FishSpot] with { RegrowMinutes = 10_000_000 },
            },
        };
        var start = Start(_ => Capacity);
        var colony = Colony.FromSnapshot(still, start.Map, WithRod(start), TestGame.Scenario);
        var shoal = ShoalsOf(colony)[0];
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(shoal.Id));
        var caught = 0;
        var hands = 0;
        for (var i = 0; i < 2 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            var now = colony.Founder.Cargo is { Source: FoodSource.Fish } fish ? fish.Amount : 0;
            caught += Math.Max(0, now - hands);
            hands = now;
            if (colony.Founder.Order is not { Kind: OrderKind.Gather })
            {
                break;
            }
        }

        Assert.True(caught > 0);
        Assert.True(ShoalsOf(colony).Sum(s => Capacity - s.Amount) >= caught);
        Assert.True(shoal.Amount <= Capacity - caught);
    }

    [Fact]
    public void A_falling_shoal_warns_once_and_says_where()
    {
        var thin = Capacity * TestGame.Rules.Shoals.ThinBelow / 100;
        var colony = Start(i => i == 0 ? thin : Capacity);
        colony.Tick();
        var warning = Assert.Single(colony.Events, e => e.Kind == EventKind.ShoalThinned);
        Assert.Equal(ShoalsOf(colony)[0].Id, warning.NodeId);
        Assert.DoesNotContain(colony.GetAlerts(), a => a.Kind == AlertKind.ShoalThin);
        colony.RunMinutes(300);
        Assert.Single(colony.Events, e => e.Kind == EventKind.ShoalThinned);
    }

    /// <summary>Uma partida em que só o peixe dá comida, com varas para todos e o fundador à espera de ordem.</summary>
    private static Colony Fishing(Func<int, int> amountOf, int food)
    {
        var start = Start(amountOf);
        var snapshot = WithRod(start);
        var colony = Colony.FromSnapshot(start.Rules, start.Map, snapshot with
        {
            Nodes = [.. snapshot.Nodes.Select(n => n.Kind == NodeKind.BerryBush ? n with { Amount = 0, RegrowProgress = 0 } : n)],
            Animals = [],
            Stock = new Dictionary<ResourceKind, int>(snapshot.Stock) { [ResourceKind.Food] = food },
        }, TestGame.Scenario);
        colony.StayWithFounder();
        return colony;
    }

    private static bool IsFishedByResidents(Colony colony) => colony.People.Any(
        p => !p.IsFounder && p.Order is { Kind: OrderKind.Gather } order && ShoalsOf(colony).Exists(s => s.Id == order.TargetId));

    [Fact]
    public void Residents_leave_thin_shoals_alone_unless_food_is_running_out()
    {
        // Comida para mais de um dia, mas abaixo da meta: há motivo para pescar, e o grupo espera mesmo assim.
        var waiting = Fishing(_ => 3, food: 24);
        for (var i = 0; i < 240; i++)
        {
            waiting.Tick();
            Assert.False(IsFishedByResidents(waiting));
        }

        var hungry = Fishing(_ => 3, food: 1);
        hungry.RunUntil(() => IsFishedByResidents(hungry), 600);
        Assert.Contains(hungry.GetAlerts(), a => a.Kind == AlertKind.ShoalThin);
    }

    [Fact]
    public void The_player_can_still_send_the_founder_to_a_thin_shoal()
    {
        var colony = Fishing(_ => 3, food: 24);
        colony.Tick();
        var shoal = ShoalsOf(colony)[0];
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(shoal.Id));
        Assert.Contains(colony.GetAlerts(), a => a.Kind == AlertKind.ShoalThin && a.NodeId == shoal.Id && a.Amount == 1);
        colony.RunUntil(() => shoal.Amount < 3, 600);
    }

    [Fact]
    public void Residents_prefer_a_fuller_shoal_to_a_nearly_empty_one()
    {
        // Só dois pontos com peixe: um quase vazio e outro cheio, em cada ordem. O cheio ganha nas duas.
        foreach (var full in new[] { 0, 1 })
        {
            var colony = Fishing(i => i == full ? Capacity : i < 2 ? 1 : 0, food: 0);
            var shoals = ShoalsOf(colony);
            colony.RunUntil(() => colony.People.Any(p => shoals.Exists(s => p.Order?.TargetId == s.Id && p.Order.Kind == OrderKind.Gather)), 600);
            Assert.Contains(colony.People, p => p.Order?.TargetId == shoals[full].Id);
        }
    }

    [Fact]
    public void Trend_compares_with_the_day_before_and_survives_saving()
    {
        var colony = Start(_ => Capacity / 2);
        Assert.All(ShoalsOf(colony), s => Assert.Equal(ShoalTrend.Steady, colony.TrendOf(s)));
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.All(ShoalsOf(colony), s => Assert.Equal(ShoalTrend.Rising, colony.TrendOf(s)));
        var loaded = Reload(colony);
        Assert.All(ShoalsOf(loaded), s => Assert.Equal(ShoalTrend.Rising, loaded.TrendOf(s)));

        colony.RunMinutes(3 * GameTime.MinutesPerDay);
        loaded.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    private static ColonySnapshot WithRod(Colony colony)
    {
        var snapshot = colony.ToSnapshot();
        var tools = snapshot.Tools ?? [];
        return snapshot with { Tools = [.. tools, .. Enumerable.Range(900, 3).Select(id => tools[0] with { Id = id, Kind = ToolKind.FishingRod, UsesLeft = 500, HolderId = null })] };
    }
}
