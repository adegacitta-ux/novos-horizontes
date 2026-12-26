using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class MoodTests
{
    [Fact]
    public void Mood_arrives_the_day_after_the_settlement()
    {
        var colony = StartWithMood(SettlementTests.Plenty, startDay: 3);
        Assert.False(colony.IsMoodKnown);
        colony.RunUntilTime(3, 7);

        Assert.True(colony.IsMoodKnown);
        // Sem aviso: o humor aparece nas pessoas.
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.MoodLearned);
        Assert.False(colony.HasMood(colony.Founder));
        Assert.True(colony.HasMood(colony.People[1]));
    }

    [Fact]
    public void An_exhausted_person_stops_even_in_a_shortage_and_comes_back_rested()
    {
        var colony = StartWithMood([], p => p.Id == 2 ? p with { Stress = 9000, Leisure = 1000 } : p);
        var ana = colony.People[1];
        colony.RunMinutes(5);

        Assert.True(ana.IsTakingTimeOff);
        Assert.Null(ana.Choice);
        Assert.Contains(colony.Events, e => e.Kind == EventKind.PersonBrokeDown && e.PersonId == 2);
        var alert = Assert.Single(colony.GetAlerts(), a => a.Kind == AlertKind.PersonStressed);
        Assert.Equal(MoodCause.Overwork, alert.Mood);

        colony.RunUntil(() => !ana.IsTakingTimeOff);
        Assert.True(ana.Leisure > 5000);
        colony.RunMinutes(60);
        Assert.NotNull(ana.Choice);
    }

    [Fact]
    public void Without_a_shortage_people_rest_before_getting_stressed()
    {
        var colony = StartWithMood(SettlementTests.Plenty, p => p with { Leisure = 2000 });
        colony.RunMinutes(5);

        Assert.All(colony.People.Where(p => !p.IsFounder), p => Assert.True(p.IsTakingTimeOff));
        Assert.DoesNotContain(colony.Events, e => e.Kind == EventKind.PersonBrokeDown);
    }

    [Fact]
    public void Days_of_shortage_wear_people_down()
    {
        var colony = StartWithMood(new() { [ResourceKind.Water] = 4, [ResourceKind.Food] = 4 });
        var worst = 0;
        for (var i = 0; i < 4 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            worst = Math.Max(worst, colony.People.Max(p => p.Stress));
        }

        Assert.InRange(worst, colony.Rules.Mood.TenseFrom, GameRules.Full);
    }

    [Fact]
    public void The_circle_of_benches_rests_people_more_than_the_fire()
    {
        Assert.True(LeisureAfter(hasCircle: true) > LeisureAfter(hasCircle: false));

        static int LeisureAfter(bool hasCircle)
        {
            var colony = StartWithMood(SettlementTests.Plenty, hasCircle: hasCircle);
            colony.RunMinutes(8 * 60);
            return colony.People.Where(p => !p.IsFounder).Min(p => p.Leisure);
        }
    }

    [Fact]
    public void Stress_slows_the_work_down()
    {
        Assert.True(WoodWith(0) > WoodWith(GameRules.Full));

        static int WoodWith(int stress)
        {
            // Sem mudança no estresse, só o rendimento é comparado.
            var colony = StartWithMood(
                new() { [ResourceKind.Water] = 40, [ResourceKind.Food] = 48, [ResourceKind.Stone] = 8 },
                p => p with { Stress = stress, Leisure = GameRules.Full }, changePerMinute: 1);
            colony.SetPriority(Goal.Wood, PriorityLevel.High);
            colony.RunMinutes(5 * 60);
            return colony.Stock[ResourceKind.Wood]
                + colony.People.Where(p => p.Cargo?.Resource == ResourceKind.Wood).Sum(p => p.Cargo!.Value.Amount);
        }
    }

    [Fact]
    public void People_remember_decisions_and_mourn_friends_until_the_memory_fades()
    {
        var colony = StartWithMood(SettlementTests.Plenty);
        var snapshot = colony.ToSnapshot();
        colony = Colony.FromSnapshot(colony.Rules, TestGame.Map, snapshot with
        {
            Decisions = [new Decision(DilemmaKind.Castaways, DilemmaChoice.Refuse, snapshot.Minute)],
            Bonds = [new Bond(2, 3, 5000, BondKind.Friends)],
            People =
            [
                .. snapshot.People.Select(p => p.Id == 3
                    ? p with { Health = 0, DeathCause = NeedKind.Food, DiedAt = snapshot.Minute, Order = null, StepTarget = null }
                    : p),
            ],
        });
        var (ana, clara) = (colony.People[1], colony.People[3]);

        Assert.Equal(colony.Rules.Mood.Weights[MoodCause.CastawaysRefused], Amount(ana, MoodCause.CastawaysRefused));
        Assert.Equal(2 * Amount(clara, MoodCause.Grief), Amount(ana, MoodCause.Grief));
        Assert.Empty(colony.BondsOf(ana));

        colony.RunMinutes(3 * GameTime.MinutesPerDay);
        Assert.InRange(Amount(clara, MoodCause.Grief), 1, colony.Rules.Mood.Weights[MoodCause.Grief] - 1);
        colony.RunMinutes(colony.Rules.Mood.MemoryDays * GameTime.MinutesPerDay);
        Assert.Equal(0, Amount(clara, MoodCause.Grief) + Amount(clara, MoodCause.CastawaysRefused));

        int Amount(Person person, MoodCause cause) =>
            colony.MoodFactorsOf(person).Where(f => f.Cause == cause).Sum(f => f.Amount);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Living_together_makes_friends_rivals_and_couples_one_at_a_time(int seed)
    {
        var colony = StartWithMood(SettlementTests.Plenty, hasCircle: true, seed: seed);
        colony.RunMinutes(20 * GameTime.MinutesPerDay);

        var formed = colony.Events.Where(e => e.Kind == EventKind.BondFormed).ToList();
        Assert.Equal(formed.Count, formed.Select(e => e.Minute).Distinct().Count());
        Assert.NotEmpty(colony.Bonds);
        var couples = colony.Bonds.Where(b => b.Kind == BondKind.Couple).ToList();
        Assert.DoesNotContain(couples, b => b.Has(colony.Founder.Id));
        Assert.All(colony.People, p => Assert.True(couples.Count(b => b.Has(p.Id)) <= 1));
    }

    [Fact]
    public void Rivals_do_not_choose_the_same_work_while_nothing_is_running_out()
    {
        var (friends, rivals) = (0, 0);
        foreach (var (water, food, wood) in new[] { (30, 20, 0), (40, 20, 30), (25, 25, 0), (30, 30, 10), (45, 35, 10), (35, 45, 0) })
        {
            friends += MinutesTogether(BondKind.Friends, GameRules.Full, water, food, wood);
            rivals += MinutesTogether(BondKind.Rivals, -GameRules.Full, water, food, wood);
        }

        Assert.True(rivals * 3 < friends, $"Juntos: amigos {friends} minutos, rivais {rivals}.");
    }

    [Fact]
    public void Rivals_work_together_when_there_is_not_enough_for_the_day() =>
        Assert.True(MinutesTogether(BondKind.Rivals, -GameRules.Full, water: 0, food: 60, wood: 40) > 0);

    private static int MinutesTogether(BondKind kind, int affinity, int water, int food, int wood)
    {
        var colony = StartWithMood(
            new() { [ResourceKind.Water] = water, [ResourceKind.Food] = food, [ResourceKind.Wood] = wood },
            bonds: [new(2, 3, affinity, kind), new(2, 4, affinity, kind), new(3, 4, affinity, kind)]);
        var together = 0;
        for (var i = 0; i < 900; i++)
        {
            colony.Tick();
            together += colony.People.Where(p => p.Id is 2 or 3 or 4 && p.Choice is not null)
                .GroupBy(p => p.Choice!.Goal).Sum(g => g.Count() * (g.Count() - 1) / 2);
        }

        return together;
    }

    [Fact]
    public void Mood_and_bonds_survive_a_save()
    {
        var colony = StartWithMood(new() { [ResourceKind.Water] = 10, [ResourceKind.Food] = 10 });
        colony.RunMinutes(900);
        var saved = SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot()));
        var loaded = Colony.FromSnapshot(colony.Rules, TestGame.Map, saved, TestGame.Scenario);
        colony.RunMinutes(1500);
        loaded.RunMinutes(1500);

        Assert.NotEmpty(colony.Bonds);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void The_circle_needs_free_ground_on_all_sides()
    {
        var colony = TestGame.StartWithWood();
        var beside = new GridPosition(colony.Camp.X + 1, colony.Camp.Y);

        Assert.Equal(CommandResult.NeedsRoom, colony.CanPlace(BuildingKind.Benches, beside));
        Assert.Contains(TestGame.Map.Positions(), p => colony.CanPlace(BuildingKind.Benches, p) == CommandResult.Ok);
    }

    [Fact]
    public void The_founder_can_have_another_name()
    {
        var colony = Colony.Start(TestGame.Rules, TestGame.Map, TestGame.Scenario, 0, "Teresa");

        Assert.Equal("Teresa", colony.Founder.Name);
        Assert.Equal(TestGame.Scenario.People[1].Name, colony.People[1].Name);
    }

    private static Colony StartWithMood(
        Dictionary<ResourceKind, int> stock, Func<PersonSnapshot, PersonSnapshot>? change = null, bool hasCircle = false,
        int startDay = 1, int changePerMinute = 5, int seed = 0, IReadOnlyList<Bond>? bonds = null)
    {
        var colony = SettlementTests.StartSettlement(stock);
        var rules = colony.Rules with
        {
            Mood = colony.Rules.Mood with { StartDay = startDay, ChangePerMinute = changePerMinute },
        };
        var snapshot = colony.ToSnapshot();
        IEnumerable<BuildingSnapshot> circle =
            hasCircle ? [new BuildingSnapshot(9, BuildingKind.Benches, new GridPosition(17, 22), 120, true)] : [];
        colony = Colony.FromSnapshot(rules, TestGame.Map, snapshot with
        {
            Seed = seed,
            NextBuildingId = 10,
            People = [.. snapshot.People.Select(change ?? (p => p))],
            Buildings = [.. snapshot.Buildings, .. circle],
            Bonds = bonds ?? [],
        });
        colony.Tick();
        return colony;
    }
}
