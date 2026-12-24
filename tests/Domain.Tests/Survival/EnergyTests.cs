using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class EnergyTests
{
    private static EnergyRule Rule => TestGame.Rules.Energy;

    [Fact]
    public void Hard_work_tires_until_a_break_and_then_resumes()
    {
        var colony = TestGame.StartWithWood(wood: 0);
        var ana = colony.People[1];
        colony.Assign(ana.Id, Assignment.Wood);

        colony.RunUntil(() => ana.IsTakingBreak);
        Assert.True(ana.Energy < Rule.RestBelow);
        Assert.Single(colony.Events, e => e.Kind == EventKind.FirstBreak);
        var order = ana.Order;
        var resting = ana.Position;

        colony.RunUntil(() => !ana.IsTakingBreak);
        Assert.True(ana.Energy >= Rule.RestUntil - TestGame.Rules.Nodes[NodeKind.Tree].Effort);
        Assert.Equal(order, ana.Order);
        Assert.Equal(resting, ana.Position);
    }

    [Fact]
    public void Moving_the_founder_ends_the_break()
    {
        var colony = TestGame.Start();
        colony.GatherWithFounder(colony.Nodes.First(n => n.Kind == NodeKind.FreshWater).Id);
        for (var i = 0; !colony.Founder.IsTakingBreak && i < 3000; i++)
        {
            if (colony.Founder.Order is null)
            {
                colony.GatherWithFounder(colony.Nodes.First(n => n.Kind == NodeKind.Tree && !colony.IsEmpty(n)).Id);
            }

            colony.Tick();
        }

        Assert.True(colony.Founder.IsTakingBreak);
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(new(18, 18)));
        colony.RunMinutes(1);
        Assert.False(colony.Founder.IsTakingBreak);
    }

    [Fact]
    public void A_night_of_sleep_restores_the_group()
    {
        var colony = TestGame.Start();
        foreach (var person in colony.People.Skip(1))
        {
            colony.Assign(person.Id, person.Id == 2 ? Assignment.Water : person.Id == 3 ? Assignment.Food : Assignment.Wood);
        }

        colony.RunUntil(() => colony.Time is { Day: 4, Hour: 5, Minute: 50 });
        Assert.All(colony.People.Skip(1), p => Assert.True(p.IsAlive && p.Energy > 9000, $"{p.Name}: {p.Energy}"));
    }

    [Fact]
    public void Break_survives_saving_and_loading()
    {
        var colony = TestGame.StartWithWood(wood: 0);
        var ana = colony.People[1];
        colony.Assign(ana.Id, Assignment.Wood);
        colony.RunUntil(() => ana.IsTakingBreak);

        var loaded = Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())));

        Assert.True(loaded.People[1].IsTakingBreak);
        Assert.Equal(ana.Energy, loaded.People[1].Energy);
    }
}
