using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Domain.Tests.Survival;

public sealed class WorkCoverageTests
{
    [Fact]
    public void An_idle_resident_covers_one_gather_unit_while_the_assigned_worker_takes_refreshment()
    {
        var initial = TestGame.Start().ToSnapshot();
        var node = initial.Nodes.First(n => n.Kind == NodeKind.BerryBush);
        const int originalId = 2;
        const int substituteId = 3;

        var people = initial.People.Select(person => person.Id switch
        {
            originalId => person with
            {
                Assignment = Assignment.Food,
                Order = new Order(OrderKind.Gather, TargetId: node.Id),
                Refreshing = new Refreshment(NeedKind.Water, 3),
                Cargo = null,
                GatherProgress = 0,
            },
            substituteId => person with
            {
                Assignment = Assignment.Food,
                Order = null,
                Refreshing = null,
                Cargo = null,
                IsTakingBreak = false,
                IsTakingTimeOff = false,
                StepTarget = null,
                GatherProgress = 0,
            },
            _ => person,
        }).ToArray();

        var colony = Colony.FromSnapshot(
            TestGame.Rules,
            TestGame.Map,
            initial with { People = people },
            TestGame.Scenario);

        var before = colony.Nodes.Single(n => n.Id == node.Id).Amount;
        colony.RunUntil(
            () => colony.WorkCoverages.Any(c => c.OriginalPersonId == originalId
                && c.SubstitutePersonId == substituteId
                && c.Status == WorkCoverageStatus.Completed),
            1_000);

        var coverage = Assert.Single(colony.WorkCoverages);
        Assert.Equal(originalId, coverage.OriginalPersonId);
        Assert.Equal(substituteId, coverage.SubstitutePersonId);
        Assert.Equal(Assignment.Food, coverage.Assignment);
        Assert.Equal(NeedKind.Water, coverage.Cause);
        Assert.Equal(WorkCoverageStatus.Completed, coverage.Status);
        Assert.Equal(before - 1, colony.Nodes.Single(n => n.Id == node.Id).Amount);
        Assert.Equal(ResourceKind.Food, colony.People.Single(p => p.Id == substituteId).Cargo?.Resource);
        Assert.Equal(1, colony.People.Single(p => p.Id == substituteId).Cargo?.Amount);
    }
}
