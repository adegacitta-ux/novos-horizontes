using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Os primeiros negócios: oficina, emprego, salário, herança e fechamento.</summary>
public class BusinessTests
{
    private const int Founder = 1;
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Clara = 4;
    private const int Day = 40;
    private const int MarketId = 95;
    private const int WorkshopId = 96;

    private static BusinessRule Rule => TestGame.Rules.Businesses;

    [Fact]
    public void Someone_skilled_with_savings_opens_a_business_and_pays_for_it()
    {
        var colony = Start(s => WithCoins(WithTrade(s, Ana, TestGame.Rules.Trades.SkilledFrom), (Ana, Rule.OpenCoins + 2), (Bento, 30)));
        var (wood, chest) = (colony.Stock[ResourceKind.Wood], colony.Chest);
        colony.RunUntil(() => colony.Businesses.Count > 0, GameTime.MinutesPerDay);

        var business = colony.Businesses.Single();
        Assert.Equal((Ana, ResourceKind.Wood, Rule.OpenCoins - Rule.MaterialCoins), (business.OwnerId, business.Good, business.Coins));
        Assert.Equal((2, chest + Rule.MaterialCoins), (Find(colony, Ana).Coins, colony.Chest));
        Assert.True(colony.Stock[ResourceKind.Wood] <= wood - colony.Rules.Buildings[BuildingKind.Workshop].WoodCost + colony.Rules.CarryCapacity);
        Assert.False(colony.IsRunning(business));

        colony.RunUntil(() => colony.IsRunning(colony.Businesses[0]), 2 * GameTime.MinutesPerDay);
        Assert.Contains(colony.Chronicle, e => e is { Kind: ChronicleKind.BusinessOpened, PersonId: Ana, BusinessId: 1 });
    }

    [Theory]
    [InlineData(0, 40)]
    [InlineData(1, 5)]
    public void Beginners_and_empty_purses_do_not_open_one(int isSkilled, int coins)
    {
        var colony = Start(s => WithCoins(WithTrade(s, Ana, isSkilled * TestGame.Rules.Trades.SkilledFrom), (Ana, coins)));
        colony.RunMinutes(6 * 60);
        Assert.Empty(colony.Businesses);
    }

    [Fact]
    public void The_same_load_yields_more_after_the_workshop()
    {
        var colony = Start(s => WithBusiness(WithCoins(s, (Ana, 0)), Ana));
        colony.RunUntil(() => colony.People.Any(colony.IsPreparing), GameTime.MinutesPerDay);
        var worker = colony.People.First(colony.IsPreparing);
        Assert.Contains(worker.Position, Colony.YardOf(WorkshopCell));
        Assert.Equal(TestGame.Rules.CarryCapacity, worker.Cargo!.Value.Amount);

        colony.RunUntil(() => colony.ForSale.Any(l => l.BusinessId == 1), 600);
        Assert.Equal(TestGame.Rules.CarryCapacity + Rule.ExtraPerLoad, colony.ForSale.First(l => l.BusinessId == 1).Amount);
        Assert.Equal(1, colony.Businesses[0].Days[^1].Loads);
    }

    [Fact]
    public void Sales_go_to_the_business_which_pays_for_each_load()
    {
        var colony = Start(
            s => WithBusiness(WithCoins(s, (Ana, 100), (Bento, 0)), Ana, b => b with { Employees = [new Employee(Bento, Day - 1)] }));
        colony.RunUntil(() => Find(colony, Bento).LoadsToday > 0, GameTime.MinutesPerDay);
        var coins = Find(colony, Bento).Coins;
        colony.RunUntil(() => colony.Time is { Hour: 17, Minute: 59 }, GameTime.MinutesPerDay);
        var loads = Find(colony, Bento).LoadsToday;
        var before = Find(colony, Bento).Coins;
        colony.Tick();

        Assert.InRange(loads, 1, Rule.LoadsPerDay);
        Assert.Equal(before + (loads * Rule.StartWage), Find(colony, Bento).Coins);
        Assert.Equal((loads * Rule.StartWage, 0), (colony.Businesses[0].Days[^1].Wages, Find(colony, Bento).LoadsToday));
        Assert.True(coins >= 0);
    }

    [Fact]
    public void A_poor_neighbor_takes_the_job_and_a_rival_never_does()
    {
        var hired = Start(s => WithSales(WithBusiness(WithCoins(s, (Ana, 5), (Bento, 0), (Clara, 2)), Ana)) with
        {
            Bonds = [new Bond(Ana, Bento, -5000, BondKind.Rivals)],
        });
        hired.RunUntil(() => hired.Businesses[0].Employees.Count > 0, GameTime.MinutesPerDay + 60);
        Assert.Equal(Clara, hired.Businesses[0].Employees.Single().PersonId);
        Assert.Equal((1, null), (hired.JobOf(Find(hired, Clara))?.Id, hired.JobOf(Find(hired, Bento))));
        Assert.Contains(hired.Events, e => e is { Kind: EventKind.WorkerHired, PersonId: Clara, OtherId: Ana });

        // Quem tem de sobra não troca o dia por esse pagamento.
        var rich = Start(s => WithSales(WithBusiness(WithCoins(s, (Ana, 5), (Bento, 90), (Clara, 90)), Ana)));
        rich.RunMinutes(120);
        Assert.Empty(rich.Businesses[0].Employees);
    }

    [Fact]
    public void Nobody_stays_where_the_pay_does_not_come()
    {
        var colony = Start(s => WithBusiness(WithCoins(s, (Ana, 0), (Bento, 0)), Ana, b => b with
        {
            Coins = 0,
            Employees = [new Employee(Bento, Day - 3, UnpaidDays: Rule.UnpaidDays - 1)],
        }) with
        { People = WithLoads(s, Bento, Ana, Bento) });
        Assert.Contains(colony.MoodFactorsOf(Find(colony, Bento)), f => f is { Cause: MoodCause.Unpaid, Amount: > 0 });
        colony.RunUntil(() => colony.Time.Hour == 18, GameTime.MinutesPerDay);

        Assert.Empty(colony.Businesses[0].Employees);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.WorkerLeft, PersonId: Bento, Amount: (int)JobEnd.Unpaid });
    }

    [Fact]
    public void Without_work_the_business_closes_and_the_workshop_serves_another()
    {
        var colony = Start(
            s => WithBusiness(WithCoins(s, (Ana, 1)), Ana, b => b with { IdleDays = Rule.CloseDays - 1 }) with { Stock = Stock(food: 0, wood: 0) });
        colony.RunUntil(() => colony.Businesses[0].IsClosed, GameTime.MinutesPerDay);
        Assert.Equal((BusinessEnd.NoWork, 0, Day), (colony.Businesses[0].End, colony.Businesses[0].Coins, colony.Businesses[0].ClosedDay));
        Assert.Null(colony.Buildings.First(b => b.Id == WorkshopId).OwnerId);
        Assert.Contains(colony.MoodFactorsOf(Find(colony, Ana)), f => f is { Cause: MoodCause.LostBusiness, Amount: > 0 });
        Assert.Equal(colony.CoinsIssued, CoinsOf(colony));

        var other = Colony.FromSnapshot(colony.Rules, colony.Map, WithFounderCoins(colony.ToSnapshot(), 50), TestGame.Scenario);
        Assert.Equal(CommandResult.Ok, other.UseBuildingWithFounder(WorkshopId));
        Assert.Equal((2, Rule.OpenCoins), (other.FounderBusiness!.Id, other.FounderBusiness.Coins));
        Assert.True(other.IsRunning(other.FounderBusiness));
    }

    [Fact]
    public void The_partner_goes_on_with_everything_and_without_family_it_ends()
    {
        var left = Start(s => WithBusiness(WithCoins(s, (Ana, 9)), Ana, b => b with { Employees = [new Employee(Clara, 38)] }) with
        {
            Bonds = [new Bond(Ana, Bento, 9500, BondKind.Couple)],
            Stock = Stock(food: 50, wood: 50, water: 0),
            People = Dying(WithCoins(s, (Ana, 9)), Ana),
        });
        left.Tick();
        var business = left.Businesses.Single();
        Assert.Equal((Bento, Ana, false), (business.OwnerId, business.FounderId, business.IsClosed));
        Assert.Equal(Clara, business.Employees.Single().PersonId);
        Assert.Contains(left.Chronicle, e => e is { Kind: ChronicleKind.BusinessInherited, PersonId: Bento, OtherId: Ana });

        var alone = Start(s => WithBusiness(WithCoins(s, (Ana, 9)), Ana) with
        {
            Stock = Stock(food: 50, wood: 50, water: 0),
            People = Dying(WithCoins(s, (Ana, 9)), Ana),
        });
        alone.Tick();
        Assert.Equal(BusinessEnd.NoHeir, alone.Businesses.Single().End);
        Assert.Equal(alone.CoinsIssued, CoinsOf(alone));
    }

    [Fact]
    public void The_leader_opens_one_decides_the_pay_and_only_takes_down_the_own()
    {
        var colony = Start(s => WithFounderCoins(s, 40) with { Stock = Stock(food: 100, wood: 100) });
        Assert.Equal(CommandResult.InvalidTarget, colony.SetWage(4));
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Workshop, WorkshopCell));
        Assert.Equal((Founder, 40 - Rule.OpenCoins), (colony.FounderBusiness!.OwnerId, colony.Founder.Coins));
        Assert.Equal(CommandResult.AlreadyBuilt, colony.CanPlace(BuildingKind.Workshop, WorkshopCell));

        Assert.Equal(CommandResult.Ok, colony.SetWage(Rule.MaxWage));
        Assert.Equal(CommandResult.InvalidTarget, colony.SetWage(Rule.MaxWage + 1));
        Assert.Equal(CommandResult.Ok, colony.SetGood(ResourceKind.Food));
        Assert.Equal((Rule.MaxWage, ResourceKind.Food), (colony.FounderBusiness!.Wage, colony.FounderBusiness.Good));

        Assert.Equal(CommandResult.Ok, colony.Demolish(colony.FounderBusiness.WorkshopId));
        Assert.Equal((null, BusinessEnd.Dismantled), (colony.FounderBusiness, colony.Businesses[0].End));
        Assert.Equal(colony.CoinsIssued, CoinsOf(colony));

        var others = Start(s => WithBusiness(WithCoins(s, (Ana, 9)), Ana));
        Assert.Equal(CommandResult.NotYours, others.Demolish(WorkshopId));
        Assert.Equal(CommandResult.NotYours, others.UseBuildingWithFounder(WorkshopId));
    }

    [Fact]
    public void The_leader_can_work_in_the_own_workshop()
    {
        var colony = Start(s =>
        {
            var next = WithBusiness(WithCoins(s, (Founder, 5)), Founder);
            return next with
            {
                People = [.. next.People.Select(p => p.IsFounder ? p with { Cargo = new Cargo(ResourceKind.Wood, TestGame.Rules.CarryCapacity) } : p)],
            };
        });
        Assert.Equal(CommandResult.Ok, colony.UseBuildingWithFounder(WorkshopId));
        colony.RunUntil(() => colony.IsPreparing(colony.Founder), 300);
        colony.RunUntil(() => colony.Founder.Cargo is null, 400);
        Assert.Contains(colony.ForSale, l => l.BusinessId == 1 && l.Amount == colony.BusinessLoad);
    }

    [Fact]
    public void The_front_of_the_workshop_stays_clear()
    {
        var colony = Start(s => WithBusiness(WithCoins(s, (Ana, 9)), Ana));
        Assert.All(Colony.YardOf(WorkshopCell), c => Assert.Equal(CommandResult.InvalidPlace, colony.CanPlace(BuildingKind.Torch, c)));
        var founders = Start(s => WithFounderCoins(s, 40));
        Assert.Equal(CommandResult.NeedsYard, founders.CanPlace(BuildingKind.Workshop, new GridPosition(MarketCell.X - 1, MarketCell.Y)));
    }

    [Fact]
    public void A_rich_leader_weighs_on_the_others_until_the_coins_are_shared()
    {
        var colony = Start(s => WithFounderCoins(s, 60));
        Assert.True(colony.IsLeaderHoarding);
        Assert.Contains(colony.GetAlerts(), a => a.Kind == AlertKind.LeaderHoards);
        Assert.Contains(colony.MoodFactorsOf(Find(colony, Ana)), f => f.Cause == MoodCause.LeaderHoards);
        for (var i = 0; colony.IsLeaderHoarding; i++)
        {
            Assert.True(i < 20);
            Assert.Equal(CommandResult.Ok, colony.ShareWithAll(fromChest: false));
        }

        Assert.True(Find(colony, Ana).Coins > 0);
        Assert.Equal(CommandResult.NotEnoughCoins, colony.ShareWithAll(fromChest: true));
        Assert.Equal(colony.CoinsIssued, CoinsOf(colony));
    }

    [Fact]
    public void Coins_never_appear_and_a_save_goes_on_the_same_way()
    {
        var colony = Start(s => WithSales(WithBusiness(WithCoins(s, (Ana, 9), (Bento, 12), (Clara, 12)), Ana)));
        for (var minute = 0; minute < 3 * GameTime.MinutesPerDay; minute++)
        {
            colony.Tick();
            Assert.Equal(colony.CoinsIssued, CoinsOf(colony));
        }

        var copy = colony.Reload();
        colony.RunMinutes(2 * GameTime.MinutesPerDay);
        copy.RunMinutes(2 * GameTime.MinutesPerDay);
        Assert.Equal(colony.People.Select(p => (p.Coins, p.Position, p.LoadsToday)), copy.People.Select(p => (p.Coins, p.Position, p.LoadsToday)));
        Assert.Equal(
            colony.Businesses.Select(b => (b.Coins, b.Wage, b.IdleDays, b.Employees.Count, b.Days.Sum(d => d.Income))),
            copy.Businesses.Select(b => (b.Coins, b.Wage, b.IdleDays, b.Employees.Count, b.Days.Sum(d => d.Income))));

        var snapshot = colony.ToSnapshot();
        Assert.Throws<FormatException>(() => Colony.FromSnapshot(
            colony.Rules, colony.Map, snapshot with { Businesses = [snapshot.Businesses[0] with { ClosedDay = null, WorkshopId = 999 }] }, TestGame.Scenario));
    }

    private static GridPosition MarketCell => new(TestGame.Scenario.Camp.X + 4, TestGame.Scenario.Camp.Y + 1);

    private static GridPosition WorkshopCell => new(TestGame.Scenario.Camp.X + 4, TestGame.Scenario.Camp.Y + 5);

    private static int CoinsOf(Colony colony) =>
        colony.Chest + colony.People.Concat(colony.Visitors).Concat(colony.Departed).Sum(p => p.Coins) + colony.Businesses.Sum(b => b.Coins);

    private static Person Find(Colony colony, int id) => colony.People.First(p => p.Id == id);

    /// <summary>Uma partida com a banca pronta e o estoque cheio, pouco antes das nove da manhã.</summary>
    private static Colony Start(Func<ColonySnapshot, ColonySnapshot> change)
    {
        var colony = CommunityTests.Start(Day, s => change(s with
        {
            Minute = s.Minute - 5,
            Stock = Stock(food: 100, wood: 100),
            Buildings = [.. s.Buildings, new BuildingSnapshot(MarketId, BuildingKind.Market, MarketCell, 240, true)],
            NextBuildingId = WorkshopId + 1,
            Chest = 1,
            CoinsIssued = 1,
        }));

        // Quatro pessoas já bastam para o primeiro negócio dos moradores.
        var rules = colony.Rules with { Businesses = Rule with { PeoplePerBusiness = 4 } };
        return Colony.FromSnapshot(rules, colony.Map, colony.ToSnapshot(), TestGame.Scenario);
    }

    private static ColonySnapshot WithBusiness(ColonySnapshot s, int ownerId, Func<Business, Business>? change = null)
    {
        var business = new Business(1, ownerId, ownerId, ResourceKind.Wood, WorkshopId, Day - 3, 10, Rule.StartWage);
        business = change?.Invoke(business) ?? business;
        return s with
        {
            Buildings = [.. s.Buildings, new BuildingSnapshot(WorkshopId, BuildingKind.Workshop, WorkshopCell, 360, true, ownerId)],
            Businesses = [business],
            LastBusinessDay = Day,
            CoinsIssued = s.CoinsIssued + business.Coins,
        };
    }

    private static ColonySnapshot WithSales(ColonySnapshot s) => s with
    {
        MarketDays = [new MarketDay(Day - 1, ResourceKind.Wood, 1, 10, 10), new MarketDay(Day - 1, ResourceKind.Food, 2, 10, 10)],
    };

    private static ColonySnapshot WithCoins(ColonySnapshot s, params (int Id, int Coins)[] purses) => s with
    {
        People = [.. s.People.Select(p => p with { Coins = purses.FirstOrDefault(x => x.Id == p.Id).Coins })],
        CoinsIssued = 1 + purses.Sum(x => x.Coins),
    };

    private static ColonySnapshot WithFounderCoins(ColonySnapshot s, int coins)
    {
        var own = s.People.First(p => p.IsFounder).Coins;
        return s with { People = [.. s.People.Select(p => p.IsFounder ? p with { Coins = coins } : p)], CoinsIssued = s.CoinsIssued + coins - own };
    }

    private static ColonySnapshot WithTrade(ColonySnapshot s, int id, int minutes) => s with
    {
        People =
        [
            .. s.People.Select(p => p.Id == id
                ? p with { Trade = new Trade(Goal.Wood, 30), GoalMinutes = new Dictionary<Goal, int> { [Goal.Wood] = minutes } } : p),
        ],
    };

    private static List<PersonSnapshot> WithLoads(ColonySnapshot s, int worker, params int[] ids) =>
        [.. s.People.Select(p => ids.Contains(p.Id) ? p with { Coins = 0, LoadsToday = p.Id == worker ? Rule.LoadsPerDay : 0 } : p)];

    private static List<PersonSnapshot> Dying(ColonySnapshot s, int id) =>
    [
        .. s.People.Select(p => p.Id == id
            ? p with { Health = 1, Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Water] = new Need(0, 500) } } : p),
    ];

    private static Dictionary<ResourceKind, int> Stock(int food, int wood, int water = 100) => new()
    {
        [ResourceKind.Water] = water,
        [ResourceKind.Food] = food,
        [ResourceKind.Wood] = wood,
        [ResourceKind.Stone] = 20,
        [ResourceKind.Hide] = 0,
    };
}
