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
    public void A_new_work_order_is_answered_at_once_and_he_rests_there()
    {
        var colony = WindedFounder();
        var from = colony.Founder.Position;
        var far = colony.Nodes.Where(n => n.Kind == NodeKind.Tree && !colony.IsEmpty(n)).MaxBy(n => n.Position.DistanceTo(from))!;

        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(far.Id));
        Assert.True(colony.IsFounderWinded);
        colony.RunMinutes(1);
        Assert.NotNull(colony.Founder.StepTarget);

        colony.RunUntil(() => colony.Founder.IsTakingBreak, 500);
        Assert.Equal(1, colony.Founder.Position.DistanceTo(far.Position));
        Assert.Equal(far.Id, colony.Founder.Order?.TargetId);
        colony.RunUntil(() => !colony.IsFounderWinded, 200);
    }

    [Fact]
    public void Insisting_on_the_same_target_does_not_cut_the_break_short()
    {
        var colony = WindedFounder();
        var target = colony.Founder.Order!.TargetId!.Value;
        Assert.Equal(CommandResult.Ok, colony.GatherWithFounder(target));
        Assert.True(colony.Founder.IsTakingBreak);
        colony.RunMinutes(1);
        Assert.True(colony.Founder.IsTakingBreak);
    }

    private static Colony WindedFounder()
    {
        var colony = TestGame.Start();
        for (var i = 0; !colony.Founder.IsTakingBreak && i < 3000; i++)
        {
            if (colony.Founder.Order is null)
            {
                colony.GatherWithFounder(colony.Nodes.First(n => n.Kind == NodeKind.Tree && !colony.IsEmpty(n)).Id);
            }

            colony.Tick();
        }

        Assert.True(colony.Founder.IsTakingBreak);
        return colony;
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
