using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.Tests.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Infrastructure;

public sealed class SaveFileHealthNeedsRoundTripTests
{
    [Fact]
    public void Health_and_needs_survive_serialize_parse_and_colony_restore()
    {
        var original = TestGame.Start().ToSnapshot();
        var founder = original.People.Single(person => person.IsFounder);
        var needs = new Dictionary<NeedKind, Need>(founder.Needs)
        {
            [NeedKind.Water] = new Need(1_234, 17),
            [NeedKind.Food] = new Need(5_678, 0),
        };
        var expectedHealth = 4_321;
        var snapshot = original with
        {
            People =
            [
                .. original.People.Select(person => person.Id == founder.Id
                    ? person with { Health = expectedHealth, Needs = needs }
                    : person),
            ],
        };

        var json = SaveFile.Serialize(snapshot);
        var parsed = SaveFile.Parse(json);
        var restored = Colony.FromSnapshot(TestGame.Rules, TestGame.Map, parsed);
        var person = restored.People.Single(candidate => candidate.Id == founder.Id);

        Assert.Equal(expectedHealth, person.Health);
        Assert.Equal(new Need(1_234, 17), person.GetNeed(NeedKind.Water));
        Assert.Equal(new Need(5_678, 0), person.GetNeed(NeedKind.Food));
        Assert.Equal(needs.Count, parsed.People.Single(candidate => candidate.Id == founder.Id).Needs.Count);
    }
}
