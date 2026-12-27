using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class VisitTests
{
    private static readonly Dictionary<ResourceKind, int> Plenty = new()
    {
        [ResourceKind.Water] = 40,
        [ResourceKind.Food] = 40,
        [ResourceKind.Wood] = 40,
        [ResourceKind.Stone] = 10,
    };

    [Fact]
    public void A_boat_is_sighted_before_it_brings_visitors_who_eat_but_do_not_work()
    {
        var colony = StartWithBoats();
        colony.RunUntil(() => colony.Boat is not null);
        Assert.Empty(colony.Visitors);
        Assert.Equal(colony.Rules.Visits.SailMinutes, colony.Boat!.LandsAt - colony.Time.TotalMinutes);

        colony.RunUntil(() => colony.Visitors.Count > 0);
        var target = colony.TargetOf(Goal.Wood);
        colony.RunMinutes(GameTime.MinutesPerDay);

        var visitor = colony.Visitors[0];
        Assert.DoesNotContain(visitor, colony.People);
        Assert.False(colony.HasMood(visitor));
        Assert.Null(visitor.Choice);
        Assert.True(visitor.GetNeed(NeedKind.Food).Value > 5000);
        Assert.True(colony.TargetOf(Goal.Wood) <= target);
    }

    [Fact]
    public void Visitors_sleep_aboard()
    {
        var colony = StartWithBoats();
        colony.RunUntil(() => colony.Visitors.Count > 0);
        colony.RunUntilTime(colony.Time.Day, 23);

        Assert.All(colony.Visitors, v => Assert.True(colony.IsAboard(v)));
    }

    [Fact]
    public void Someone_who_likes_the_place_asks_to_stay_and_becomes_a_resident_only_if_accepted()
    {
        foreach (var choice in new[] { DilemmaChoice.AcceptVisitor, DilemmaChoice.DeclineVisitor })
        {
            var colony = StartWithBoats(r => r with { StayFrom = -50 });
            colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.NewResident);
            var visitor = colony.Applicant!;
            var residents = colony.People.Count;

            Assert.Equal(CommandResult.InvalidTarget, colony.CanDecide(DilemmaChoice.Welcome));
            Assert.Equal(CommandResult.Ok, colony.Decide(choice));
            var isIn = choice == DilemmaChoice.AcceptVisitor;
            Assert.Equal(isIn, colony.People.Contains(visitor));
            Assert.Equal(residents + (isIn ? 1 : 0), colony.People.Count);
            Assert.Empty(colony.Decisions);

            while (colony.PendingDilemma is not null)
            {
                colony.Decide(choice);
                colony.Tick();
            }

            colony.RunUntil(() => colony.Boat is null);
            Assert.Equal(!isIn, colony.Departed.Contains(visitor));
            Assert.Equal(isIn, colony.TentOf(visitor) is not null || visitor.Order is { ForHome: true });
        }
    }

    [Fact]
    public void Someone_who_dislikes_the_place_leaves_and_says_why()
    {
        var colony = StartWithBoats(r => r with { StayFrom = 100, MaxPeople = 1 }, change: s => s with { WinterFoodLow = 0 });
        colony.RunUntil(() => colony.Departed.Count > 0);

        var goodbye = colony.Events.First(e => e.Kind == EventKind.VisitorLeft);
        // Passado o tamanho de antes, falta um inverno com comida de sobra; o limite da ilha está em VillageTests.
        Assert.Equal(VisitCause.LeanWinter, goodbye.Visit);
        Assert.Null(colony.PendingDilemma);
    }

    [Fact]
    public void A_newcomer_takes_the_tent_nobody_owns()
    {
        var colony = StartWithBoats(r => r with { StayFrom = -50 }, change: s => s with
        {
            Buildings = [.. s.Buildings, new BuildingSnapshot(99, BuildingKind.Tent, new(25, 20), 90, true, OwnerId: 77)],
        });
        colony.RunUntil(() => colony.PendingDilemma == DilemmaKind.NewResident);
        var visitor = colony.Applicant!;
        colony.Decide(DilemmaChoice.AcceptVisitor);

        Assert.Equal(99, colony.TentOf(visitor)?.Id);
    }

    [Fact]
    public void Boats_do_not_come_in_winter()
    {
        var colony = StartWithBoats(r => r with { FirstDay = 22 });
        colony.RunUntilTime(24, 12);
        Assert.Null(colony.Boat);
        colony.RunUntilTime(25, 10);
        Assert.NotNull(colony.Boat);
    }

    [Fact]
    public void A_miserable_resident_warns_then_leaves_with_the_partner_on_the_next_boat()
    {
        var colony = StartWithBoats(
            r => r with { WarnAfterMinutes = 60, LeaveAfterMinutes = 120 }, isMiserable: p => p.Id == 2,
            bonds: [new Bond(2, 3, GameRules.Full, BondKind.Couple), new Bond(2, 4, GameRules.Full, BondKind.Friends)]);
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.LeavingConsidered));
        Assert.Contains(colony.GetAlerts(), a => a is { Kind: AlertKind.PersonMayLeave, PersonId: 2 });

        colony.RunUntil(() => colony.People[1].WantsToLeave);
        Assert.Contains(colony.GetAlerts(), a => a is { Kind: AlertKind.PersonLeaving, PersonId: 2 });
        colony.RunUntil(() => colony.Departed.Count >= 2, 8000);
        colony.RunUntil(() => colony.Boat is null);

        Assert.Equal([1, 4], colony.People.Select(p => p.Id));
        Assert.Equal("Ana", colony.FindPerson(2)!.Name);
        Assert.Equal(2, colony.Events.First(e => e is { Kind: EventKind.ResidentLeft, PersonId: 3 }).OtherId);
        Assert.Contains(colony.MoodFactorsOf(colony.People[1]), f => f is { Cause: MoodCause.Missing, PersonId: 2, Amount: > 0 });
    }

    [Fact]
    public void Someone_who_feels_better_before_the_boat_leaves_changes_their_mind()
    {
        var colony = StartWithBoats(change: s => s with
        {
            People = [.. s.People.Select(p => p.Id == 2 ? p with { WantsToLeave = true, UnhappyMinutes = 1200 } : p)],
        });
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.LeavingGivenUp));

        Assert.False(colony.People[1].WantsToLeave);
        Assert.Equal(4, colony.People.Count);
    }

    [Fact]
    public void A_visit_continues_the_same_after_saving_and_loading()
    {
        var colony = StartWithBoats(r => r with { StayFrom = -50 });
        colony.RunUntil(() => colony.Visitors.Count > 0);
        colony.RunMinutes(300);
        var loaded = Colony.FromSnapshot(
            colony.Rules, TestGame.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
        colony.RunMinutes(3000);
        loaded.RunMinutes(3000);

        Assert.Equal(colony.Applicant?.Id, loaded.Applicant?.Id);
        Assert.NotNull(loaded.Applicant);
        Assert.Equal(colony.People.Select(p => p.Position), loaded.People.Select(p => p.Position));
        Assert.Equal(colony.Visitors.Select(p => p.Position), loaded.Visitors.Select(p => p.Position));
        Assert.Equal(colony.Trails.Order(Comparer), loaded.Trails.Order(Comparer));
    }

    [Fact]
    public void A_second_storehouse_comes_with_growth()
    {
        var colony = StartWithBoats();
        Assert.Equal(1, colony.LimitOf(BuildingKind.Storehouse));

        var saved = colony.ToSnapshot();
        var more = saved.People.Skip(1).Select(p => p with { Id = p.Id + 10 });
        colony = Colony.FromSnapshot(colony.Rules, TestGame.Map, saved with { People = [.. saved.People, .. more] }, TestGame.Scenario);
        Assert.Equal(2, colony.LimitOf(BuildingKind.Storehouse));
    }

    private static readonly Comparer<GridPosition> Comparer =
        Comparer<GridPosition>.Create((a, b) => (a.X, a.Y).CompareTo((b.X, b.Y)));

    private static Colony StartWithBoats(
        Func<VisitRule, VisitRule>? visits = null, Func<ColonySnapshot, ColonySnapshot>? change = null,
        Func<PersonSnapshot, bool>? isMiserable = null, IReadOnlyList<Bond>? bonds = null)
    {
        var colony = SettlementTests.StartSettlement(Plenty);
        var first = colony.Rules.Visits with { FirstDay = 1 };
        var rules = colony.Rules with
        {
            Mood = colony.Rules.Mood with { StartDay = 1 },
            Visits = visits?.Invoke(first) ?? first,
        };
        if (isMiserable is not null)
        {
            // O estresse quase não muda, para a pessoa continuar no limite.
            rules = rules with { Mood = rules.Mood with { BaseStress = 9999, Weights = rules.Mood.Weights.ToDictionary(w => w.Key, w => Math.Max(0, w.Value)) } };
        }

        var snapshot = colony.ToSnapshot() with { IsMoodKnown = true, Bonds = bonds ?? [] };
        if (isMiserable is not null)
        {
            snapshot = snapshot with
            {
                People = [.. snapshot.People.Select(p => p with { Stress = isMiserable(p) ? 9999 : 0 })],
            };
            rules = rules with { Mood = rules.Mood with { ChangePerMinute = 1 } };
        }

        return Colony.FromSnapshot(rules, TestGame.Map, change?.Invoke(snapshot) ?? snapshot, TestGame.Scenario);
    }
}
