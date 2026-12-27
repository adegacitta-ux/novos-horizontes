using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O casamento junto da fogueira: quem vai, o que o adia e o que ele deixa.</summary>
public class WeddingTests
{
    private const int Day = 40;
    private const int Founder = 1, Ana = 2, Bento = 3, Clara = 4;

    [Fact]
    public void The_couple_meets_by_the_fire_and_friends_leave_work_to_watch()
    {
        var colony = Engaged();
        Assert.Equal(WeddingStage.Planned, colony.StageOf(Assert.Single(colony.Weddings)));

        colony.RunUntil(() => colony.CurrentWedding?.VowsAt is not null, GameTime.MinutesPerDay);
        Assert.Equal(colony.Rules.Weddings.Hour, colony.Time.Hour);
        var (first, second) = colony.WeddingPlaces!.Value;
        Assert.Equal((first, second), (colony.Founder.Position, colony.FindPerson(Ana)!.Position));
        Assert.Equal(1, first.DistanceTo(second));
        var restored = Restored(colony);
        Assert.Equal(WeddingStage.Vows, restored.StageOf(restored.CurrentWedding!));

        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.WeddingHeld), 120);
        var held = colony.Events.Last(e => e.Kind == EventKind.WeddingHeld);
        Assert.Equal((Founder, Ana, 2), (held.PersonId, held.OtherId, held.Amount));
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.Wedding && e.Involves(Founder) && e.Involves(Ana));
        Assert.Equal(4, colony.People.Select(p => p.Position).Distinct().Count());

        colony.RunUntil(() => colony.Weddings.Count == 0, 120);
        Assert.Null(colony.CurrentWedding);
    }

    [Fact]
    public void A_rival_stays_away()
    {
        var colony = Engaged(s => s with { Bonds = [.. s.Bonds, new Bond(Ana, Clara, -5000, BondKind.Rivals)] });
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.WeddingHeld), 2 * GameTime.MinutesPerDay);
        Assert.Equal(1, colony.Events.Last(e => e.Kind == EventKind.WeddingHeld).Amount);
    }

    [Fact]
    public void Rain_puts_it_off_and_after_a_few_days_they_marry_without_a_party()
    {
        var colony = Engaged(rainPercent: 100);
        colony.RunUntil(() => colony.Weddings.Count == 0, 5 * GameTime.MinutesPerDay);
        Assert.Equal(Day + colony.Rules.Weddings.TriesDays, colony.Time.Day);
        Assert.Equal(0, colony.Events.Last(e => e.Kind == EventKind.WeddingHeld).Amount);
    }

    [Fact]
    public void An_order_from_the_player_comes_before_the_wedding()
    {
        var colony = Engaged();
        colony.RunUntil(() => colony.CurrentWedding is not null, GameTime.MinutesPerDay);
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(new GridPosition(colony.Camp.X, colony.Camp.Y + 8)));
        colony.RunUntil(() => colony.Founder.Order is null, 60);
        colony.StayWithFounder();
        colony.RunMinutes(colony.Rules.Weddings.GatherMinutes);
        Assert.Null(colony.CurrentWedding);
        Assert.Single(colony.Weddings);
    }

    [Fact]
    public void The_house_only_starts_after_the_wedding()
    {
        var colony = Engaged(s => s with { Stock = s.Stock.ToDictionary(r => r.Key, r => r.Key is ResourceKind.Wood or ResourceKind.Stone ? 150 : r.Value) });
        colony.RunUntil(() => colony.Events.Any(e => e is { Kind: EventKind.HomeStarted, OtherId: not null }), 4 * GameTime.MinutesPerDay);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.Wedding);
    }

    [Theory]
    [InlineData(100, false)]
    [InlineData(6000, true)]
    public void Nobody_leaves_the_vows_for_a_sip_unless_truly_thirsty(int below, bool drinks)
    {
        var colony = Engaged();
        colony.RunUntil(() => colony.CurrentWedding?.VowsAt is not null, GameTime.MinutesPerDay);
        var s = colony.ToSnapshot();
        var thirst = new Need(Math.Max(1, colony.Rules.Needs[NeedKind.Water].ConsumeBelow - below), 0);
        colony = Colony.FromSnapshot(
            colony.Rules, colony.Map,
            s with { People = [.. s.People.Select(p => p with { Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Water] = thirst } })] },
            TestGame.Scenario);
        colony.RunMinutes(3);
        Assert.Equal(drinks, colony.FindPerson(Ana)!.Refreshing is not null);
    }

    private static Colony Engaged(Func<ColonySnapshot, ColonySnapshot>? change = null, int rainPercent = 0)
    {
        var start = CommunityTests.Start(Day, s =>
        {
            s = s with { Bonds = [new Bond(Founder, Ana, 6000, BondKind.Friends)] };
            return change?.Invoke(s) ?? s;
        });
        // Chuva do começo da manhã até a meia-noite, para pegar a hora do casamento.
        var rules = start.Rules with { Rain = start.Rules.Rain with { MinHours = 16, MaxHours = 16 }, Seasons = start.Rules.Seasons.ToDictionary(s => s.Key, s => s.Value with { RainPercent = rainPercent }) };
        var colony = Colony.FromSnapshot(rules, start.Map, start.ToSnapshot(), TestGame.Scenario);
        Assert.Equal(CommandResult.Ok, colony.Marry(Ana));
        return colony;
    }

    private static Colony Restored(Colony colony) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
