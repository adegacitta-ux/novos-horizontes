using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

public class TrailTests
{
    [Fact]
    public void Ground_that_many_steps_wear_becomes_a_trail_and_is_noticed_once()
    {
        var colony = TestGame.Start(Quick(appearsFrom: 3));
        var there = new GridPosition(colony.Camp.X + 8, colony.Camp.Y);
        for (var i = 0; i < 4; i++)
        {
            Walk(colony, there);
            Walk(colony, colony.Camp);
        }

        Assert.True(colony.Trails.Count() >= 6);
        Assert.False(colony.IsTrail(colony.Camp));
        Assert.Single(colony.Events, e => e.Kind == EventKind.TrailFormed);
        Assert.True(colony.TrailVersion > 0);
    }

    [Fact]
    public void Walking_on_a_trail_is_half_again_as_fast()
    {
        var there = new GridPosition(TestGame.Scenario.Camp.X + 12, TestGame.Scenario.Camp.Y);
        var plain = TestGame.Start();
        var trail = WithTrail(plain, y: plain.Camp.Y);

        var (slow, fast) = (Walk(plain, there), Walk(trail, there));

        // Um minuto a mais para sair do lugar.
        Assert.Equal(25, slow);
        Assert.InRange(fast, 17, 18);
    }

    [Fact]
    public void People_prefer_a_trail_that_is_almost_as_short()
    {
        var there = new GridPosition(TestGame.Scenario.Camp.X + 12, TestGame.Scenario.Camp.Y);
        var colony = TestGame.Start();
        colony = WithTrail(colony, y: colony.Camp.Y + 1);
        var used = 0;
        colony.MoveFounder(there);
        colony.RunUntil(() =>
        {
            used += colony.Founder.Position.Y == colony.Camp.Y + 1 ? 1 : 0;
            return colony.Founder.Position == there;
        });

        Assert.True(used > 5);
    }

    [Fact]
    public void A_trail_nobody_uses_disappears()
    {
        var rules = TestGame.Rules with { Trails = TestGame.Rules.Trails with { FadesBelow = 50, AppearsFrom = 60 } };
        var colony = WithTrail(TestGame.Start(rules), y: 30);
        Assert.Contains(colony.Trails, t => t.Y == 30);
        colony.RunMinutes(GameTime.MinutesPerDay * 3);

        Assert.DoesNotContain(colony.Trails, t => t.Y == 30);
    }

    private static Rules.GameRules Quick(int appearsFrom) =>
        TestGame.Rules with { Trails = TestGame.Rules.Trails with { AppearsFrom = appearsFrom, FadesBelow = 1 } };

    private static Colony WithTrail(Colony colony, int y) => Colony.FromSnapshot(
        colony.Rules, colony.Map, colony.ToSnapshot() with
        {
            Ground = [.. Enumerable.Range(10, 25).Select(x => new TrailCell(new GridPosition(x, y), 60, true))],
        }, TestGame.Scenario);

    private static int Walk(Colony colony, GridPosition cell)
    {
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(cell));
        var start = colony.Time.TotalMinutes;
        colony.RunUntil(() => colony.Founder.Position == cell);
        return (int)(colony.Time.TotalMinutes - start);
    }
}
