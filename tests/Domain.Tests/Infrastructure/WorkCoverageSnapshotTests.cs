using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.Tests.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class WorkCoverageSnapshotTests
{
    [Fact]
    public void Active_work_coverage_survives_save_load_round_trip()
    {
        var colony = TestGame.Start();
        var people = colony.People;
        var original = people[1];
        var substitute = people[2];
        var node = colony.Nodes.First(node => node.Kind == NodeKind.FreshWater);
        var coverage = new WorkCoverage(
            original.Id,
            substitute.Id,
            Assignment.Water,
            node.Id,
            NeedKind.Water,
            colony.Time.TotalMinutes);

        var snapshot = colony.ToSnapshot() with { WorkCoverages = [coverage] };
        var parsed = SaveFile.Parse(SaveFile.Serialize(snapshot));
        var restored = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, parsed);

        Assert.Equal([coverage], restored.WorkCoverages);
        Assert.Equal([coverage], restored.ToSnapshot().WorkCoverages);
    }

    [Fact]
    public void Old_saves_without_work_coverage_load_with_an_empty_collection()
    {
        var snapshot = TestGame.Start().ToSnapshot();
        var parsed = SaveFile.Parse(SaveFile.Serialize(snapshot));

        Assert.Empty(parsed.WorkCoverages);
        Assert.Empty(Colony.FromSnapshot(TestGame.Rules, TestGame.Map, parsed).WorkCoverages);
    }
}
