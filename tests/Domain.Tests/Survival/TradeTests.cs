using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Infrastructure;

namespace NovosHorizontes.Domain.Tests.Survival;

public class TradeTests
{
    private const int Founder = 1;
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Day = 40;

    private static TradeRule Rule => TestGame.Rules.Trades;

    [Fact]
    public void A_house_takes_up_what_has_been_lacking_and_its_most_practiced_person_leads()
    {
        var colony = Start(s => WithPractice(WithNeed(s, Goal.Wood), Goal.Wood, (Ana, 300), (Bento, 900)));
        colony.RunUntil(() => colony.TradersOf(Goal.Wood).Count > 0, GameTime.MinutesPerDay);

        Assert.Equal([Bento], colony.TradersOf(Goal.Wood).Select(p => p.Id));
        Assert.Equal(Rule.Hour, colony.Time.Hour);
        Assert.Contains(colony.Chronicle, e => e is { Kind: ChronicleKind.TradeStarted, PersonId: Bento, Goal: Goal.Wood });
        Assert.Equal(0, colony.Reload().ToSnapshot().TradeNeed[Goal.Wood]);
    }

    [Fact]
    public void Nobody_takes_up_a_trade_without_a_lack_without_practice_or_before_its_day()
    {
        var full = Start(s => WithPractice(s, Goal.Wood, (Bento, 900)));
        var untrained = Start(s => WithNeed(s, Goal.Stone));
        var early = Start(s => WithPractice(WithNeed(s, Goal.Wood), Goal.Wood, (Bento, 900)), Rule.StartDay - 2);
        foreach (var colony in new[] { full, untrained, early })
        {
            colony.RunUntil(() => colony.Time is { Hour: 11, Minute: 0 }, GameTime.MinutesPerDay);
            Assert.All(colony.People, p => Assert.Null(p.Trade));
        }
    }

    [Fact]
    public void The_couple_goes_into_the_trade_together_but_never_the_founder()
    {
        var colony = Start(s => WithPractice(WithNeed(s, Goal.Wood), Goal.Wood, (Founder, 5000), (Bento, 900)) with
        {
            Bonds = [.. s.Bonds, new Bond(Ana, Bento, 9500, BondKind.Couple)],
        });
        colony.RunUntil(() => colony.TradersOf(Goal.Wood).Count > 0, GameTime.MinutesPerDay);

        Assert.Equal([Ana, Bento], colony.TradersOf(Goal.Wood).Select(p => p.Id));
        Assert.Null(colony.Founder.Trade);
    }

    [Fact]
    public void High_priority_makes_the_lack_count_double()
    {
        var normal = Start(WithoutWood);
        var high = Start(s => WithoutWood(s) with { Priorities = new Dictionary<Goal, PriorityLevel> { [Goal.Wood] = PriorityLevel.High } });
        foreach (var colony in new[] { normal, high })
        {
            colony.RunUntil(() => colony.Time is { Hour: 8, Minute: 1 }, GameTime.MinutesPerDay);
        }

        Assert.True(normal.TradeNeedPercent(Goal.Wood) > 0);
        Assert.True(high.TradeNeedPercent(Goal.Wood) > normal.TradeNeedPercent(Goal.Wood));
    }

    [Fact]
    public void Who_has_a_trade_does_it_first_and_masters_do_more()
    {
        var beginner = Start(s => WithTrade(WithoutWood(s), Ana, Goal.Wood, minutes: 0));
        var master = Start(s => WithTrade(WithoutWood(s), Ana, Goal.Wood, Rule.MasterFrom));
        foreach (var colony in new[] { beginner, master })
        {
            colony.RunUntil(() => colony.FindPerson(Ana)!.Choice is not null, GameTime.MinutesPerDay);
            Assert.Equal(new WorkChoice(Goal.Wood, ChoiceReason.OwnTrade, colony.FindPerson(Ana)!.Choice!.IsTalented), colony.FindPerson(Ana)!.Choice);
        }

        Assert.Equal(TradeLevel.Beginner, beginner.TradeLevelOf(beginner.FindPerson(Ana)!));
        Assert.Equal(TradeLevel.Master, master.TradeLevelOf(master.FindPerson(Ana)!));
        Assert.True(Rule.WorkPercent[TradeLevel.Master] > Rule.WorkPercent[TradeLevel.Beginner]);
    }

    [Fact]
    public void Practice_turns_a_beginner_into_a_skilled_worker_and_a_save_keeps_it()
    {
        var colony = Start(s => WithTrade(WithoutWood(s), Ana, Goal.Wood, Rule.SkilledFrom - 5)).Reload();
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.TradeImproved), 2 * GameTime.MinutesPerDay);

        var loaded = colony.Reload();
        Assert.Equal(TradeLevel.Skilled, loaded.TradeLevelOf(loaded.FindPerson(Ana)!));
        Assert.Equal(colony.FindPerson(Ana)!.Trade, loaded.FindPerson(Ana)!.Trade);
        Assert.Equal(colony.MinutesOn(colony.FindPerson(Ana)!, Goal.Wood), loaded.MinutesOn(loaded.FindPerson(Ana)!, Goal.Wood));
    }

    [Fact]
    public void A_trade_without_work_for_days_is_given_up()
    {
        var colony = Start(s => WithTrade(s, Ana, Goal.Wood, minutes: 900) with
        {
            Priorities = new Dictionary<Goal, PriorityLevel> { [Goal.Wood] = PriorityLevel.Stopped },
        });
        colony.RunUntil(() => colony.FindPerson(Ana)!.Trade is null, (Rule.IdleDays + 1) * GameTime.MinutesPerDay);

        Assert.Contains(colony.Events, e => e is { Kind: EventKind.TradeLeft, PersonId: Ana, Goal: Goal.Wood });
        Assert.True(colony.Time.Day >= Day + Rule.IdleDays - 1);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(-10, false)]
    public void A_child_who_comes_of_age_follows_the_trade_only_with_a_gift_for_it(int aptitude, bool follows)
    {
        const int Child = 30;
        var colony = Start(s =>
        {
            var home = WithTrade(s, Ana, Goal.Wood, minutes: 900);
            return home with
            {
                People =
                [
                    .. home.People, home.People[1] with
                    {
                        Id = Child, Name = "Lia", ParentIds = [Ana], Trade = null,
                        BirthDay = Day - (TestGame.Rules.Succession.YouthFrom * TestGame.Rules.Succession.DaysPerYearOfLife),
                        Aptitudes = new Dictionary<SkillKind, int> { [SkillKind.Strength] = aptitude }, Practice = new Dictionary<SkillKind, int>(),
                    },
                ],
            };
        });
        colony.RunUntil(() => colony.Time is { Hour: 11, Minute: 0 }, GameTime.MinutesPerDay);

        Assert.Equal(follows ? Goal.Wood : null, colony.FindPerson(Child)!.Trade?.Goal);
    }

    private static Colony Start(Func<ColonySnapshot, ColonySnapshot> change, int day = Day) => CommunityTests.Start(day, change);

    private static ColonySnapshot WithNeed(ColonySnapshot s, Goal goal) => s with
    {
        TradeNeed = new Dictionary<Goal, int> { [goal] = Rule.NeedFrom + 5 },
    };

    private static ColonySnapshot WithoutWood(ColonySnapshot s) => s with
    {
        Stock = new Dictionary<ResourceKind, int>(s.Stock) { [ResourceKind.Wood] = 10 },
    };

    private static ColonySnapshot WithPractice(ColonySnapshot s, Goal goal, params (int Id, int Minutes)[] people) => s with
    {
        People =
        [
            .. s.People.Select(p => people.Where(x => x.Id == p.Id).Select(x => p with { GoalMinutes = new Dictionary<Goal, int> { [goal] = x.Minutes } })
                .FirstOrDefault(p)),
        ],
    };

    private static ColonySnapshot WithTrade(ColonySnapshot s, int id, Goal goal, int minutes)
    {
        var practiced = WithPractice(s, goal, (id, minutes));
        return practiced with { People = [.. practiced.People.Select(p => p.Id == id ? p with { Trade = new Trade(goal, Day) } : p)] };
    }
}

internal static class ColonyReload
{
    public static Colony Reload(this Colony colony) => Colony.FromSnapshot(
        colony.Rules, colony.Map, SaveFile.Parse(SaveFile.Serialize(colony.ToSnapshot())), TestGame.Scenario);
}
