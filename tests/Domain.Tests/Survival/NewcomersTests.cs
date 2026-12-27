using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Quem recebe o barco na praia, o filho levado para conhecer a ilha e a rua com o nome de quem fundou a vila.</summary>
public class NewcomersTests
{
    private const int Founder = 1, Ana = 2, Bento = 3;

    [Fact]
    public void A_resident_with_a_reason_waits_on_the_beach_and_meets_each_visitor()
    {
        var place = CommunityTests.Start(30).Places[0];
        var colony = WithBoat(p => p.Id == Bento ? p with { Lore = [new PlaceLore(place.Position, 900 * 100)] } : p);
        colony.RunUntil(() => colony.Greeting is not null, 10 * GameTime.MinutesPerDay);
        var greeter = colony.FindPerson(colony.Greeting!.PersonId)!;
        Assert.Equal((Bento, GreetingCause.KnowsIsland), (greeter.Id, colony.Greeting.Cause));
        colony.RunUntil(() => colony.IsWaitingForBoat(greeter), 300);
        colony = Reload(colony);
        greeter = colony.FindPerson(greeter.Id)!;

        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.GuestsGreeted), 2 * colony.Rules.Visits.SailMinutes);
        Assert.Equal(greeter.Id, colony.Events.Last(e => e.Kind == EventKind.GuestsGreeted).PersonId);
        Assert.All(colony.Visitors, v => Assert.Null(v.Refreshing));
        Assert.All(colony.Visitors, v => Assert.True(colony.BondBetween(v, greeter)!.Affinity >= colony.Rules.Visits.GreetingAffinity / 2));
        colony.RunMinutes(5);
        Assert.Null(colony.Greeting);
    }

    [Fact]
    public void Nobody_goes_without_a_reason()
    {
        var colony = WithBoat(p => p with { Lore = [] });
        colony.RunUntil(() => colony.Boat is not null, 10 * GameTime.MinutesPerDay);
        Assert.Null(colony.Greeting);
        colony.RunUntil(() => colony.Visitors.Count > 0, 2 * colony.Rules.Visits.SailMinutes);
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.GuestsGreeted);
    }

    [Fact]
    public void A_parent_takes_a_child_to_a_place_they_know()
    {
        var places = CommunityTests.Start(30).Places;
        var place = places.First(p => p.Kind == PlaceKind.Forest);
        var colony = CommunityTests.Start(30, s => s with
        {
            Bonds = [new Bond(Founder, Ana, 9000, BondKind.Couple)],
            Stock = s.Stock.ToDictionary(r => r.Key, _ => 120),
            People =
            [
                .. s.People.Select(p => p.Id == Ana ? p with { Lore = [new PlaceLore(place.Position, 900 * 100)] } : p),
                s.People[1] with { Id = 40, Name = "Rosa", BirthDay = 30 - (6 * 12), AgeFromDay = null, ParentIds = [Founder, Ana], Order = null, Coins = 0 },
            ],
        });
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ChildShownPlace), 4 * GameTime.MinutesPerDay);
        var shown = colony.Events.Last(e => e.Kind == EventKind.ChildShownPlace);
        Assert.Equal((Ana, 40, place.Position), (shown.PersonId, shown.OtherId, shown.Place));
        Assert.Equal(PlaceGrade.Visited, colony.GradeOf(colony.FindPerson(40)!, place));
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.ChildShownPlace);
    }

    [Fact]
    public void The_most_walked_paved_street_takes_the_name_of_the_founder_who_died()
    {
        var colony = Paved(cells: 8, isFounderDead: true);
        colony.RunUntil(() => colony.Street is not null, 2 * GameTime.MinutesPerDay);
        Assert.Equal(Founder, colony.Street!.PersonId);
        Assert.True(colony.Street.Place.DistanceTo(colony.Camp) >= 3);
        Assert.True(colony.IsOnStreet(colony.Street.Place));
        Assert.False(colony.IsOnStreet(colony.Camp with { X = colony.Camp.X - 9 }));
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.StreetNamed);
        Assert.Equal(colony.Street, Reload(colony).Street);
    }

    [Theory]
    [InlineData(8, false)]
    [InlineData(3, true)]
    public void The_street_waits_for_the_farewell_and_for_enough_stones(int cells, bool isFounderDead)
    {
        var colony = Paved(cells, isFounderDead);
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.Null(colony.Street);
    }

    private static Colony Paved(int cells, bool isFounderDead) => CommunityTests.Start(60, s => s with
    {
        Ground = [.. Enumerable.Range(0, cells).Select(i => new TrailCell(new GridPosition(s.Camp.X + 1 + i, s.Camp.Y + 2), 60, true, true))],
        Terms = isFounderDead ? [new LeadershipTerm(Founder, null, 1, 50), new LeadershipTerm(Ana, null, 50)] : [new LeadershipTerm(Founder, null, 1)],
        People = [.. s.People.Select(p => isFounderDead && p.Id == Founder ? p with { IsFounder = false, DiedAt = 50 * GameTime.MinutesPerDay, Health = 0 }
            : isFounderDead && p.Id == Ana ? p with { IsFounder = true } : p)],
    });

    private static Colony WithBoat(Func<PersonSnapshot, PersonSnapshot>? change = null)
    {
        var start = CommunityTests.Start(20, s => s with { People = [.. s.People.Select(p => change?.Invoke(p) ?? p)] });
        var rules = start.Rules with { Visits = start.Rules.Visits with { FirstDay = 16 }, Seasons = start.Rules.Seasons.ToDictionary(s => s.Key, s => s.Value with { RainPercent = 0 }) };
        return Colony.FromSnapshot(rules, start.Map, start.ToSnapshot(), TestGame.Scenario);
    }

    private static Colony Reload(Colony colony) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
