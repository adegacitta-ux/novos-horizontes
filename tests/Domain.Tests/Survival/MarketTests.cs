using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>Moedas, preços e trocas entre as casas.</summary>
public class MarketTests
{
    private const int Founder = 1;
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Clara = 4;
    private const int Day = 40;
    private const int MarketId = 95;

    private static MarketRule Rule => TestGame.Rules.Market;

    [Fact]
    public void No_coin_appears_or_disappears_whatever_the_houses_do()
    {
        var colony = Start(s => WithMarket(s) with { Stock = Stock(food: 100, wood: 100) });
        colony.Tick();
        Assert.Equal((Rule.CoinsPerPerson + Rule.ChestPerPerson) * colony.People.Count, colony.CoinsIssued);
        Assert.All(colony.People, p => Assert.Equal(Rule.CoinsPerPerson, p.Coins));
        for (var minute = 0; minute < 6 * GameTime.MinutesPerDay; minute++)
        {
            colony.Tick();
            Assert.Equal(colony.CoinsIssued, CoinsOf(colony));
            Assert.All(colony.People, p => Assert.True(p.Coins >= 0));
        }

        Assert.True(colony.MarketDays.Sum(d => d.Sold) > 0);
        Assert.Contains(colony.People, p => p.Coins != Rule.CoinsPerPerson);
        Assert.Equal((Rule.CoinsPerPerson + Rule.ChestPerPerson) * colony.People.Count, colony.CoinsIssued);
        Assert.Single(colony.Events, e => e.Kind == EventKind.MarketOpened);
        Assert.Single(colony.Chronicle, e => e.Kind == ChronicleKind.FirstSale);
    }

    [Fact]
    public void The_ground_in_front_of_the_counter_stays_clear()
    {
        var colony = Start(s => WithMarket(s) with { Stock = Stock(food: 100, wood: 100) });
        var market = colony.Market!;
        var counter = Colony.CounterOf(market);
        Assert.NotEqual(CommandResult.Ok, colony.CanPlace(BuildingKind.Torch, counter));
        Assert.Equal(CommandResult.NeedsCounter, colony.CanPlace(BuildingKind.Storehouse, new GridPosition(counter.X, counter.Y - 1)));

        colony.Demolish(market.Id);
        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Torch, counter));
        Assert.Equal(CommandResult.NeedsCounter, colony.CanPlace(BuildingKind.Market, market.Position));
    }

    [Fact]
    public void A_meal_costs_the_buyer_what_it_gives_the_seller()
    {
        var colony = Start(s => WithHunger(WithCoins(WithMarket(s, new MarketLot(Bento, ResourceKind.Food, 5, FoodSource.Fish)), (Ana, 10)), Ana));
        var stock = colony.Stock[ResourceKind.Food];
        colony.RunUntil(() => Find(colony, Ana).MealDay == Day, 600);

        var price = colony.PriceOf(ResourceKind.Food);
        Assert.Equal((10 - price, price), (Find(colony, Ana).Coins, Find(colony, Bento).Coins));
        Assert.Equal(4, colony.OnSale(ResourceKind.Food));
        Assert.Equal(NeedKind.Food, Find(colony, Ana).Refreshing?.Need);
        Assert.Contains(colony.MoodFactorsOf(Find(colony, Ana)), f => f is { Cause: MoodCause.GoodMeal, Amount: < 0 });
        Assert.Contains(FoodSource.Fish, colony.RecentFoods);
        Assert.True(colony.Stock[ResourceKind.Food] <= stock);
    }

    [Fact]
    public void Who_has_no_coins_keeps_eating_from_the_common_stock()
    {
        var colony = Start(s => WithCoins(WithMarket(s, new MarketLot(null, ResourceKind.Food, 15)), (Ana, 0)), WithoutSupply());
        colony.RunMinutes(3 * GameTime.MinutesPerDay);

        Assert.Equal(15, colony.OnSale(ResourceKind.Food));
        Assert.All(colony.People, p => Assert.True(p.IsAlive && p.GetNeed(NeedKind.Food).Value > 4000));
    }

    [Theory]
    [InlineData(0, 30, 1)]
    [InlineData(15, 0, -1)]
    [InlineData(0, 0, 0)]
    public void The_price_follows_what_was_missing_or_left_over(int onSale, int coins, int change)
    {
        var colony = Start(
            s =>
            {
                var rich = WithCoins(WithMarket(s), [.. s.People.Select(p => (p.Id, coins))]);
                return rich with { ForSale = onSale > 0 ? [new MarketLot(null, ResourceKind.Food, onSale)] : [], Prices = new Dictionary<ResourceKind, int> { [ResourceKind.Food] = 3 } };
            },
            WithoutSupply());
        colony.RunUntilTime(Day, Rule.ClosesHour);

        Assert.Equal(3 + change, colony.PriceOf(ResourceKind.Food));
        var today = colony.MarketDays.Single(d => d.Day == Day && d.Good == ResourceKind.Food);
        Assert.Equal((3, onSale), (today.Price, today.Left));
        Assert.Equal(change > 0, today.Missed > 0);
        Assert.Equal(3 + change, colony.Reload().PriceOf(ResourceKind.Food));
    }

    [Fact]
    public void Prices_stay_within_their_limits()
    {
        var colony = Start(
            s => WithCoins(WithMarket(s), [.. s.People.Select(p => (p.Id, 100))]) with
            {
                Prices = new Dictionary<ResourceKind, int> { [ResourceKind.Food] = Rule.MaxPrice, [ResourceKind.Wood] = Rule.MinPrice },
                ForSale = [new MarketLot(null, ResourceKind.Wood, 100)],
            },
            WithoutSupply());
        colony.RunMinutes(2 * GameTime.MinutesPerDay);

        Assert.Equal(Rule.MaxPrice, colony.PriceOf(ResourceKind.Food));
        Assert.Equal(Rule.MinPrice, colony.PriceOf(ResourceKind.Wood));
    }

    [Fact]
    public void Houses_with_little_money_bring_goods_one_load_at_a_time()
    {
        var colony = Start(s => WithMarket(s) with { Stock = Stock(food: 100, wood: 100) });
        for (var minute = 0; minute < 3 * GameTime.MinutesPerDay; minute++)
        {
            colony.Tick();
            Assert.All(colony.Houses, h => Assert.InRange(colony.OnSaleFrom(h), 0, colony.Rules.CarryCapacity));
            Assert.All(colony.Goods, g => Assert.InRange(colony.OnSale(g), 0, Rule.Capacity));
        }

        Assert.True(colony.MarketDays.Sum(d => d.Brought) > 0);
    }

    [Fact]
    public void Nobody_gathers_to_sell_while_the_group_lacks_something()
    {
        var colony = Start(s => WithMarket(s) with { Stock = Stock(food: 30, wood: 0) });
        for (var minute = 0; minute < 240; minute++)
        {
            colony.Tick();
            Assert.DoesNotContain(colony.People, p => p.Order is { ForSale: true });
        }
    }

    [Fact]
    public void Bought_wood_goes_home_and_pays_for_the_repair()
    {
        var colony = Start(
            s => WithCoins(WithMarket(s, new MarketLot(Bento, ResourceKind.Wood, 5)), (Ana, 40)) with
            {
                Stock = Stock(food: 100, wood: 100),
                Buildings =
                [
                    .. s.Buildings.Select(b => b.OwnerId == Ana ? b with { Condition = 62, Comfort = 3 } : b),
                    new BuildingSnapshot(MarketId, BuildingKind.Market, MarketCell, 240, true),
                ],
            },
            WithoutSupply());
        var home = colony.TentOf(Find(colony, Ana))!;
        colony.RunUntil(() => home.Wood > 0, GameTime.MinutesPerDay);
        Assert.Equal(colony.Rules.Upkeep.WoodCost, home.Wood);
        Assert.Equal(home.Wood, colony.Reload().TentOf(Find(colony, Ana))!.Wood);

        colony.RunUntil(() => home.Condition == 100, 3 * GameTime.MinutesPerDay);
        Assert.DoesNotContain(colony.FlowsOf(ResourceKind.Wood, 4), f => f.Flow == StockFlow.Repairs);
    }

    [Fact]
    public void The_common_chest_buys_when_the_stock_will_not_last_the_day()
    {
        var colony = Start(
            s => WithMarket(s, new MarketLot(Bento, ResourceKind.Food, 5, FoodSource.Fruit)) with
            {
                Stock = Stock(food: 4, wood: 100),
                Chest = 20,
                CoinsIssued = 20,
            },
            WithoutSupply());
        colony.RunUntil(() => colony.FlowsOf(ResourceKind.Food, 1).Any(f => f.Flow == StockFlow.Bought), 600);

        var paid = 5 * Rule.Prices[ResourceKind.Food];
        Assert.Equal((20 - paid, paid), (colony.Chest, Find(colony, Bento).Coins));
        Assert.Equal((StockFlow.Bought, 5), colony.FlowsOf(ResourceKind.Food, 1).Single(f => f.Flow == StockFlow.Bought));
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.ChestSpent, Good: ResourceKind.Food } && e.Amount == paid);
    }

    [Fact]
    public void The_leader_sells_what_is_in_hand_and_buys_a_meal()
    {
        var colony = Start(
            s => WithCoins(WithMarket(s, new MarketLot(Bento, ResourceKind.Food, 5)), (Founder, 10)) with
            {
                People =
                [
                    .. s.People.Select(p => p.Id == Founder ? p with { Coins = 10, Cargo = new Cargo(ResourceKind.Wood, 5) } : p),
                ],
            },
            WithoutSupply());
        Assert.Equal(CommandResult.Ok, colony.UseBuildingWithFounder(MarketId));
        colony.RunUntil(() => colony.Founder.Cargo is null, 200);
        Assert.Contains(new MarketLot(Founder, ResourceKind.Wood, 5), colony.ForSale);

        colony.RunUntil(() => colony.Founder.GetNeed(NeedKind.Food).Value < Rule.MealBelow, 2000);
        Assert.Equal(CommandResult.Ok, colony.UseBuildingWithFounder(MarketId));
        var coins = colony.Founder.Coins;
        colony.RunUntil(() => colony.Founder.MealDay == Day, 200);
        Assert.Equal(coins - colony.PriceOf(ResourceKind.Food), colony.Founder.Coins);
        Assert.Equal(CommandResult.NothingToTrade, colony.UseBuildingWithFounder(MarketId));
    }

    [Fact]
    public void The_leader_is_told_when_the_stall_is_full_or_the_purse_is_empty()
    {
        var full = Start(s => WithFounder(WithMarket(s, new MarketLot(null, ResourceKind.Wood, Rule.Capacity)), p => p with { Cargo = new Cargo(ResourceKind.Wood, 2) }));
        Assert.Equal(CommandResult.MarketFull, full.UseBuildingWithFounder(MarketId));

        var poor = Start(s => WithHunger(
            WithMarket(s, new MarketLot(null, ResourceKind.Food, 5)) with { Chest = 5, CoinsIssued = 5 },
            Founder));
        Assert.Equal(CommandResult.NotEnoughCoins, poor.UseBuildingWithFounder(MarketId));
    }

    [Fact]
    public void A_couple_shares_one_purse_and_the_survivor_keeps_it()
    {
        var colony = Start(s => WithCoins(WithMarket(s, new MarketLot(Ana, ResourceKind.Wood, 4)), (Ana, 9), (Bento, 3), (Clara, 5)) with
        {
            Stock = new Dictionary<ResourceKind, int>(Stock(food: 50, wood: 50)) { [ResourceKind.Water] = 0 },
            Bonds = [.. s.Bonds, new Bond(Ana, Bento, 9500, BondKind.Couple)],
            People = [.. WithCoins(s, (Ana, 9), (Bento, 3), (Clara, 5)).People.Select(p => p.Id is Ana or Clara ? Dying(p) : p)],
        });
        Assert.Equal((12, 12), (colony.PurseOf(Find(colony, Ana)), colony.PurseOf(Find(colony, Bento))));
        Assert.Equal(colony.People.Count - 1, colony.Houses.Count);
        colony.Tick();

        Assert.False(Find(colony, Ana).IsAlive);
        Assert.Equal((0, 12, 6), (Find(colony, Ana).Coins, Find(colony, Bento).Coins, colony.Chest));
        Assert.Equal(Bento, colony.ForSale.Single().SellerId);
    }

    [Fact]
    public void Taking_the_stall_down_returns_the_goods_and_a_new_one_shares_nothing()
    {
        var colony = Start(s => WithCoins(WithMarket(s, new MarketLot(Ana, ResourceKind.Food, 5)), (Ana, 7)) with { Stock = Stock(food: 20, wood: 40) });
        colony.Demolish(MarketId);
        Assert.Equal((25, 0), (colony.Stock[ResourceKind.Food], colony.ForSale.Count));

        Assert.Equal(CommandResult.Ok, colony.Place(BuildingKind.Market, MarketCell));
        colony.RunUntil(() => colony.Market is not null, 2 * GameTime.MinutesPerDay);
        colony.Tick();
        Assert.Equal((8, 8), (colony.CoinsIssued, CoinsOf(colony)));
    }

    [Fact]
    public void The_stall_comes_after_the_trades_and_the_guide_asks_for_it()
    {
        var available = TestGame.Rules.Buildings[BuildingKind.Market].AvailableDay;
        Assert.True(available > TestGame.Rules.Trades.StartDay);
        Assert.False(CommunityTests.Start(available - 1).IsAvailable(BuildingKind.Market));
        Assert.True(CommunityTests.Start(available).IsAvailable(BuildingKind.Market));
    }

    [Fact]
    public void Goods_coins_and_orders_survive_a_save_and_false_coins_are_refused()
    {
        var colony = Start(s => WithMarket(s) with { Stock = Stock(food: 100, wood: 100) });
        colony.RunMinutes(GameTime.MinutesPerDay + 300);
        var copy = colony.Reload();
        colony.RunMinutes(GameTime.MinutesPerDay);
        copy.RunMinutes(GameTime.MinutesPerDay);

        Assert.Equal(colony.People.Select(p => (p.Coins, p.Position)), copy.People.Select(p => (p.Coins, p.Position)));
        Assert.Equal(colony.ForSale, copy.ForSale);
        Assert.Equal(colony.MarketDays, copy.MarketDays);
        Assert.Throws<FormatException>(() => Colony.FromSnapshot(
            colony.Rules, colony.Map, colony.ToSnapshot() with { Chest = colony.Chest + 1 }, TestGame.Scenario));
    }

    private static GridPosition MarketCell => new(TestGame.Scenario.Camp.X + 4, TestGame.Scenario.Camp.Y + 1);

    private static int CoinsOf(Colony colony) =>
        colony.Chest + colony.People.Concat(colony.Visitors).Concat(colony.Departed).Sum(p => p.Coins) + colony.Businesses.Sum(b => b.Coins);

    private static Person Find(Colony colony, int id) => colony.People.First(p => p.Id == id);

    private static Colony Start(Func<ColonySnapshot, ColonySnapshot> change, GameRules? rules = null)
    {
        var colony = CommunityTests.Start(Day, change);
        return rules is null ? colony : Colony.FromSnapshot(
            rules with { Visits = colony.Rules.Visits }, colony.Map, colony.ToSnapshot(), TestGame.Scenario);
    }

    /// <summary>Ninguém procura o que vender: o que está na banca é só o que o teste pôs.</summary>
    private static GameRules WithoutSupply() => TestGame.Rules with
    {
        Market = Rule with { ComfortableCoins = 0 },
        Trades = TestGame.Rules.Trades with { StartDay = 30, NeedFrom = 9999 },
    };

    private static ColonySnapshot WithMarket(ColonySnapshot s, params MarketLot[] goods) => s with
    {
        Buildings = [.. s.Buildings, new BuildingSnapshot(MarketId, BuildingKind.Market, MarketCell, 240, true)],
        NextBuildingId = MarketId + 1,
        ForSale = goods,
    };

    private static ColonySnapshot WithCoins(ColonySnapshot s, params (int Id, int Coins)[] purses) => s with
    {
        People = [.. s.People.Select(p => p with { Coins = purses.FirstOrDefault(x => x.Id == p.Id).Coins })],

        // Uma moeda na caixa basta para a divisão já ter acontecido.
        Chest = 1,
        CoinsIssued = 1 + purses.Sum(x => x.Coins),
    };

    private static ColonySnapshot WithHunger(ColonySnapshot s, int id) => s with
    {
        People =
        [
            .. s.People.Select(p => p.Id == id
                ? p with { Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Food] = new Need(7000, 0) } } : p),
        ],
    };

    private static ColonySnapshot WithFounder(ColonySnapshot s, Func<PersonSnapshot, PersonSnapshot> change) => s with
    {
        People = [.. s.People.Select(p => p.Id == Founder ? change(p) : p)],
    };

    private static PersonSnapshot Dying(PersonSnapshot p) => p with
    {
        Health = 1,
        Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Water] = new Need(0, 500) },
    };

    private static Dictionary<ResourceKind, int> Stock(int food, int wood) => new()
    {
        [ResourceKind.Water] = 100,
        [ResourceKind.Food] = food,
        [ResourceKind.Wood] = wood,
        [ResourceKind.Stone] = 20,
        [ResourceKind.Hide] = 0,
    };
}
