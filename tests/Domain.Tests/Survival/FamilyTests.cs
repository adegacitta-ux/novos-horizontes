using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Casamento, filhos, velhice e troca de liderança dentro da partida.</summary>
public class FamilyTests
{
    private const int Day = 40;
    private const int Founder = 1, Ana = 2, Bento = 3, Clara = 4, Rosa = 10, Caio = 11;

    [Fact]
    public void The_leader_marries_a_friend_by_choice()
    {
        var strangers = CommunityTests.Start(Day);
        Assert.Equal(CommandResult.NeedsFriendship, strangers.CanMarry(Ana));

        var colony = CommunityTests.Start(Day, WithBond(Founder, Ana, BondKind.Friends));
        Assert.Equal(CommandResult.Ok, colony.Marry(Ana));
        Assert.Equal(Ana, colony.PartnerOf(colony.Founder)?.Id);
        Assert.Equal(CommandResult.AlreadyPaired, colony.CanMarry(Ana));
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.Couple && e.Involves(Founder) && e.Involves(Ana));

        var early = CommunityTests.Start(TestGame.Rules.Succession.StartDay - 1, WithBond(Founder, Ana, BondKind.Friends));
        Assert.Equal(CommandResult.NotAvailableYet, early.CanMarry(Ana));
    }

    [Fact]
    public void Close_family_and_distant_ages_do_not_marry()
    {
        var kin = CommunityTests.Start(Day, s => WithBond(Founder, Rosa, BondKind.Friends)(WithChild(s, Rosa, "Rosa", 20)));
        Assert.Equal(CommandResult.SameFamily, kin.CanMarry(Rosa));

        var old = CommunityTests.Start(Day, s => WithAge(WithAge(WithBond(Founder, Ana, BondKind.Friends)(s), Ana, 48), Founder, 32));
        Assert.Equal(CommandResult.AgesDoNotMatch, old.CanMarry(Ana));
    }

    [Fact]
    public void A_child_is_born_at_home_and_belongs_to_both_parents()
    {
        var colony = CommunityTests.Start(
            Day, s => WithAge(WithAge(WithBond(Founder, Ana, BondKind.Couple)(s), Ana, 27), Founder, 30));
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.ChildBorn), 40 * GameTime.MinutesPerDay);

        var child = colony.People[^1];
        Assert.Equal(0, colony.AgeOf(child));
        Assert.Equal([Founder, Ana], colony.ParentsOf(child).Select(p => p.Id).Order());
        Assert.Equal([child], colony.ChildrenOf(colony.Founder));
        Assert.Equal("Ronan", child.Name);
        Assert.True(colony.TentOf(child) is { IsComplete: true });
        Assert.False(colony.HasMood(child));
        Assert.Contains(colony.MemoriesOf(colony.Founder), m => m.Entry.Kind == ChronicleKind.Born && m.IsLasting);
    }

    [Fact]
    public void Children_eat_less_and_do_not_work_but_youths_help()
    {
        var colony = CommunityTests.Start(Day, s => WithChild(WithChild(s, Rosa, "Rosa", 5), Caio, "Caio", 14) with
        {
            Stock = s.Stock.ToDictionary(r => r.Key, _ => 0),
        });
        var hadWork = new HashSet<int>();
        for (var i = 0; i < 300; i++)
        {
            colony.Tick();
            hadWork.UnionWith(colony.People.Where(p => p.Choice is not null).Select(p => p.Id));
        }

        Assert.DoesNotContain(Rosa, hadWork);
        Assert.Contains(Caio, hadWork);
        Assert.True(colony.FindPerson(Rosa)!.GetNeed(NeedKind.Food).Value > colony.FindPerson(Caio)!.GetNeed(NeedKind.Food).Value);
    }

    [Fact]
    public void Old_age_is_announced_and_the_player_picks_the_heir()
    {
        var colony = WithDyingFounder(s => WithChild(WithChild(s, Rosa, "Rosa", 24), Caio, "Caio", 19));
        Assert.Contains(colony.GetAlerts(), a => a.Kind == AlertKind.NoHeirNamed);
        Assert.Equal(CommandResult.Ok, colony.NameHeir(Caio));
        Assert.DoesNotContain(colony.GetAlerts(), a => a.Kind == AlertKind.NoHeirNamed);

        colony.RunUntil(() => colony.PendingSuccession is not null, 12 * GameTime.MinutesPerDay);

        Assert.Contains(colony.Events, e => e is { Kind: EventKind.FarewellNear, PersonId: Founder });
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.PersonDied, PersonId: Founder, Need: null });
        Assert.False(colony.IsOver);
        var plan = colony.PendingSuccession!;
        Assert.Equal((SuccessionKind.ChildSucceeds, true), (plan.Kind, plan.IsPlayersChoice));
        Assert.Equal([Caio, Rosa], plan.Candidates.Select(c => c.PersonId));

        var stopped = colony.Time;
        colony.Tick();
        Assert.Equal(stopped, colony.Time);
        Assert.Equal(CommandResult.InvalidTarget, colony.ChooseSuccessor(Bento));

        Assert.Equal(CommandResult.Ok, colony.ChooseSuccessor(Rosa));
        Assert.Equal(Rosa, colony.Founder.Id);
        Assert.Equal(AcceptanceCause.PassedOver, colony.FindPerson(Caio)!.LeaderView?.Cause);
        Assert.Contains(colony.MoodFactorsOf(colony.FindPerson(Caio)!), f => f.Cause == MoodCause.NewLeaderDoubted);
        Assert.Equal([Founder, Rosa], colony.Terms.Select(t => t.PersonId));
        Assert.Equal(CommandResult.Ok, colony.MoveFounder(colony.Camp));
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.True(colony.Time.TotalMinutes > stopped.TotalMinutes);
    }

    [Fact]
    public void A_regent_leads_until_the_child_grows_up()
    {
        var colony = WithDyingFounder(s => WithChild(s, Rosa, "Rosa", 14));
        colony.RunUntil(() => colony.PendingSuccession is not null, 12 * GameTime.MinutesPerDay);
        var regent = colony.PendingSuccession!.Candidates.Single().PersonId;
        colony.ChooseSuccessor(regent);
        Assert.True(colony.IsRegency);
        Assert.Equal(Rosa, colony.Heir?.Id);

        colony = Reload(colony);
        colony.RunUntil(() => colony.PendingSuccession is not null, 20 * GameTime.MinutesPerDay);

        Assert.Equal(SuccessionKind.HeirComesOfAge, colony.PendingSuccession!.Kind);
        Assert.Equal([Rosa, regent], colony.PendingSuccession.Candidates.Select(c => c.PersonId));
        colony.ChooseSuccessor(Rosa);
        Assert.Equal(Rosa, colony.Founder.Id);
        Assert.False(colony.IsRegency);
        Assert.True(colony.HasMood(colony.FindPerson(regent)!));
    }

    [Fact]
    public void A_regent_who_stays_leads_for_good()
    {
        var colony = WithDyingFounder(s => WithChild(s, Rosa, "Rosa", 14));
        colony.RunUntil(() => colony.PendingSuccession is not null, 12 * GameTime.MinutesPerDay);
        var regent = colony.PendingSuccession!.Candidates.Single().PersonId;
        colony.ChooseSuccessor(regent);
        colony.RunUntil(() => colony.PendingSuccession is not null, 20 * GameTime.MinutesPerDay);
        colony.ChooseSuccessor(regent);

        Assert.Equal(regent, colony.Founder.Id);
        Assert.Single(colony.People, p => p.IsFounder);
        Assert.NotNull(colony.FindPerson(Rosa)!.LeaderView);
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Null(colony.PendingSuccession);
    }

    [Fact]
    public void Without_family_the_group_goes_on_with_someone_it_respects()
    {
        var colony = WithDyingFounder(WithBond(Bento, Clara, BondKind.Friends));
        colony.RunUntil(() => colony.PendingSuccession is not null, 12 * GameTime.MinutesPerDay);

        var plan = colony.PendingSuccession!;
        Assert.Equal(SuccessionKind.GroupMemberSucceeds, plan.Kind);
        colony.ChooseSuccessor(plan.Candidates.Single().PersonId);
        Assert.True(colony.AverageTrust < 50, $"A confiança ficou em {colony.AverageTrust}.");
        Assert.False(colony.IsOver);
    }

    [Fact]
    public void The_game_ends_when_nobody_is_left()
    {
        var colony = WithDyingFounder(s => s with { People = [.. s.People.Take(1)] });
        colony.RunUntil(() => colony.IsOver, 12 * GameTime.MinutesPerDay);

        Assert.Null(colony.PendingSuccession);
    }

    [Fact]
    public void Small_children_left_alone_are_taken_by_a_boat()
    {
        var colony = WithDyingFounder(s => s with
        {
            People = [.. WithChild(s, Rosa, "Rosa", 5).People.Where(p => p.Id is Founder or Rosa)],
        });
        colony.RunUntil(() => colony.IsOver, 12 * GameTime.MinutesPerDay);

        var end = Ending.Of(colony);
        Assert.Equal([Rosa], end.Rescued);
        Assert.Equal(Founder, end.Last?.PersonId);
        Assert.Empty(end.Left);
        Assert.DoesNotContain(colony.People, p => p.IsAlive);
        Assert.Equal(colony.Time.TotalMinutes, colony.Boat?.LeftAt);

        // Reabrir a história não a muda, e o relógio não anda mais.
        var again = Reload(colony);
        again.Tick();
        Assert.True(again.IsOver);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(again.ToSnapshot()));
    }

    [Fact]
    public void The_last_page_tells_who_came_what_was_built_and_who_was_last()
    {
        var colony = WithDyingFounder(s => s with { People = [.. s.People.Take(1)] });
        var wasLit = colony.IsFireLit;
        colony.LetFireDie();
        Assert.Equal(wasLit, colony.IsFireLit);
        colony.RunUntil(() => colony.IsOver, 12 * GameTime.MinutesPerDay);
        colony.LetFireDie();

        var end = Ending.Of(colony);
        Assert.False(colony.IsFireLit);
        Assert.Equal([Founder], end.Founders);
        Assert.Equal((Founder, 0, 0), (end.Last!.PersonId!.Value, end.Lost.Count, end.Rescued.Count));
        Assert.Equal(Story.WholeYears(colony), end.Winters);
        Assert.Equal(colony.BuildingRecords.Count, end.Built.Count);
    }

    [Fact]
    public void A_save_from_the_middle_of_a_succession_asks_again()
    {
        var colony = WithDyingFounder(s => WithChild(WithChild(s, Rosa, "Rosa", 24), Caio, "Caio", 19));
        colony.NameHeir(Rosa);
        colony.RunUntil(() => colony.PendingSuccession is not null, 12 * GameTime.MinutesPerDay);
        var loaded = Reload(colony);

        Assert.Equal(colony.PendingSuccession!.Candidates, loaded.PendingSuccession!.Candidates);
        colony.ChooseSuccessor(Rosa);
        loaded.ChooseSuccessor(Rosa);
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        loaded.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Equal(SaveFile.Serialize(colony.ToSnapshot()), SaveFile.Serialize(loaded.ToSnapshot()));
    }

    [Fact]
    public void Nobody_ages_suddenly_when_an_old_save_opens()
    {
        var start = CommunityTests.Start(Day, s => s);
        var old = SaveFile.Serialize(start.ToSnapshot() with
        {
            Terms = [],
            People = [.. start.ToSnapshot().People.Select(p => p with { BirthDay = null, StartAge = 30 + p.Id })],
        }).Replace($"\"version\":{SaveFile.CurrentVersion}", "\"version\":22");
        var colony = Colony.FromSnapshot(start.Rules, TestGame.Map, SaveFile.Parse(old), TestGame.Scenario);

        // Quarenta dias somavam três anos quando um ano de vida durava doze.
        Assert.Equal([34, 35, 36, 37], colony.People.Select(p => colony.AgeOf(p)));
        Assert.Equal(Founder, colony.Terms.Single().PersonId);
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Equal([34, 35, 36, 37], colony.People.Select(p => colony.AgeOf(p)));
        colony.RunMinutes(GameTime.MinutesPerDay);
        Assert.Equal([35, 36, 37, 38], colony.People.Select(p => colony.AgeOf(p)));
    }

    [Fact]
    public void Babies_stay_home_and_children_play_around_the_fire()
    {
        var colony = CommunityTests.Start(Day, s => WithChild(WithChild(s, Rosa, "Rosa", 0), Caio, "Caio", 6));
        colony.RunMinutes(120);
        var (rosa, caio) = (colony.FindPerson(Rosa)!, colony.FindPerson(Caio)!);
        var places = new HashSet<GridPosition>();
        for (var i = 0; i < 360; i++)
        {
            colony.Tick();
            places.Add(caio.Position);
            Assert.Equal(colony.TentOf(rosa)!.Position, rosa.Position);
        }

        Assert.True(places.Count > 5, $"A criança só passou por {places.Count} lugares.");
        Assert.All(places, p => Assert.True(p.DistanceTo(colony.Camp) <= 12));
    }

    [Fact]
    public void Children_are_not_called_to_the_pastimes_of_adults()
    {
        var colony = CommunityTests.Start(Day, s => WithChild(s, Caio, "Caio", 6));
        var enjoyed = new HashSet<int>();
        for (var i = 0; i < 2 * GameTime.MinutesPerDay; i++)
        {
            colony.Tick();
            enjoyed.UnionWith(colony.People.Where(p => p.Order?.Kind == OrderKind.Pastime).Select(p => p.Id));
        }

        Assert.NotEmpty(enjoyed);
        Assert.DoesNotContain(Caio, enjoyed);
    }

    [Fact]
    public void A_grown_child_leaves_the_parents_home_for_one_of_their_own()
    {
        var colony = CommunityTests.Start(Day, s => WithChild(s, Rosa, "Rosa", 17));
        var rosa = colony.FindPerson(Rosa)!;
        Assert.Equal(Founder, colony.TentOf(rosa)?.OwnerId);
        colony.StayWithFounder();

        colony.RunUntil(() => colony.TentOf(rosa) is { OwnerId: Rosa, IsComplete: true }, 13 * GameTime.MinutesPerDay);

        Assert.True(colony.AgeOf(rosa) >= TestGame.Rules.Succession.AdultFrom);
    }

    [Fact]
    public void Nobody_stays_cold_in_a_tent_that_is_no_longer_theirs()
    {
        var colony = CommunityTests.Start(Day, s => s with
        {
            People =
            [
                .. s.People.Select(p => p.Id == Clara
                    ? p with
                    {
                        Position = s.Buildings.First(b => b.OwnerId == Ana).Position,
                        Order = new Order(OrderKind.Rest, TargetId: s.Buildings.First(b => b.OwnerId == Ana).Id),
                        Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Shelter] = new Need(1500, 0) },
                    }
                    : p),
            ],
        });

        colony.RunMinutes(300);

        Assert.True(colony.FindPerson(Clara)!.GetNeed(NeedKind.Shelter).Value > 5000);
    }

    [Fact]
    public void Old_age_hurts_less_than_a_death_that_could_be_avoided()
    {
        Assert.InRange(GriefFor(null), 1, GriefFor(NeedKind.Food) / 2);

        static int GriefFor(NeedKind? cause)
        {
            var colony = CommunityTests.Start(Day, s => s with
            {
                People = [.. s.People.Select(p => p.Id == Bento ? p with { DiedAt = s.Minute, DeathCause = cause } : p)],
            });
            return colony.MoodFactorsOf(colony.FindPerson(Clara)!).Single(f => f.Cause == MoodCause.Grief).Amount;
        }
    }

    [Fact]
    public void New_people_keep_coming_after_every_known_visitor_has_been_here()
    {
        var start = CommunityTests.Start(Day).ToSnapshot();
        var guests = TestGame.Scenario.Visitors.Select((v, i) => start.People[1] with
        {
            Id = 20 + i, Name = v.Name, BirthDay = Day - (70 * TestGame.Rules.Succession.DaysPerYearOfLife), DepartedAt = 0, IsVisitor = true,
        });
        var colony = Colony.FromSnapshot(
            TestGame.Rules, TestGame.Map, start with { Departed = [.. guests], NextBoatDay = 0 }, TestGame.Scenario);

        colony.RunUntil(() => colony.Visitors.Count > 0, 20 * GameTime.MinutesPerDay);

        var traveler = colony.Visitors[0];
        Assert.Contains(traveler.Name, TestGame.Scenario.TravelerNames.For(traveler.IsWoman));
        Assert.InRange(colony.AgeOf(traveler), TestGame.Rules.Visits.TravelerMinAge, TestGame.Rules.Visits.TravelerMaxAge);
    }

    /// <summary>Um fundador que morre de velhice em nove dias.</summary>
    private static Colony WithDyingFounder(Func<ColonySnapshot, ColonySnapshot> change)
    {
        var life = new LifeCourse(TestGame.Rules.Succession, seed: 0);
        return CommunityTests.Start(Day, s => change(s) with
        {
            People =
            [
                .. change(s).People.Select(p => p.Id == Founder
                    ? p with { BirthDay = Day + 9 - life.NaturalDeathDay(Founder, 0) }
                    : p),
            ],
        });
    }

    private static Func<ColonySnapshot, ColonySnapshot> WithBond(int one, int other, BondKind kind) =>
        s => s with { Bonds = [.. s.Bonds, new Bond(one, other, 9500, kind)] };

    private static ColonySnapshot WithAge(ColonySnapshot s, int id, int age) => s with
    {
        People = [.. s.People.Select(p => p.Id == id ? p with { BirthDay = Day - (age * TestGame.Rules.Succession.DaysPerYearOfLife) } : p)],
    };

    private static ColonySnapshot WithChild(ColonySnapshot s, int id, string name, int age) => WithAge(
        s with { People = [.. s.People, s.People[1] with { Id = id, Name = name, ParentIds = [Founder, Ana] }] }, id, age);

    private static Colony Reload(Colony colony) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
