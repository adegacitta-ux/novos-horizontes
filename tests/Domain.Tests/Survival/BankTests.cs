using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Tests.Survival;

/// <summary>O primeiro banco: quem abre, quem guarda, a quem empresta, e o que acontece quando alguém não paga ou parte.</summary>
public class BankTests
{
    private const int Founder = 1;
    private const int Ana = 2;
    private const int Bento = 3;
    private const int Clara = 4;
    private const int Day = 48;
    private const int MarketId = 95;
    private const int WorkshopId = 96;
    private const int BankId = 97;

    private static BankRule Rule => TestGame.Rules.Bank;

    [Fact]
    public void A_house_with_idle_coins_and_a_friend_opens_the_bank()
    {
        var colony = Start(s => WithBusiness(WithCoins(s, (Ana, 40), (Bento, 60)), Clara) with { Bonds = [new Bond(Ana, Clara, 9000, BondKind.Friends)] });
        var chest = colony.Chest;
        colony.RunUntil(() => colony.Bank is not null, 60);

        // Bento tem mais, mas ninguém o conhece bem.
        Assert.Equal((Ana, 40 - Rule.WithdrawBelow - Rule.MaterialCoins), (colony.Bank!.OwnerId, colony.Bank.Vault));
        Assert.Equal((Rule.WithdrawBelow, chest + Rule.MaterialCoins), (Find(colony, Ana).Coins, colony.Chest));
        Assert.Null(colony.BankHouse);
        colony.RunUntil(() => colony.BankHouse is not null, 3 * GameTime.MinutesPerDay);
        Assert.Contains(colony.Chronicle, e => e is { Kind: ChronicleKind.BankOpened, PersonId: Ana });
        AssertCoins(colony);
    }

    [Theory]
    [InlineData(false, 60)]
    [InlineData(true, 20)]
    public void Without_businesses_or_without_coins_there_is_no_bank(bool hasBusiness, int coins)
    {
        var colony = Start(s => Prepare(s) with { Bonds = [new Bond(Ana, Clara, 9000, BondKind.Friends)] });
        colony.RunMinutes(6 * 60);
        Assert.Null(colony.Bank);

        ColonySnapshot Prepare(ColonySnapshot s) => hasBusiness ? WithBusiness(WithCoins(s, (Ana, coins)), Clara) : WithCoins(s, (Ana, coins));
    }

    [Fact]
    public void Coins_to_spare_are_kept_in_the_vault_and_come_back_when_they_run_short()
    {
        var colony = Start(s => WithBank(WithCoins(s, (Bento, 40)), Ana, 20));
        colony.RunUntil(() => colony.SavingsOf(Find(colony, Bento)) > 0, GameTime.MinutesPerDay);
        Assert.Equal((Rule.DepositAbove, 40 - Rule.DepositAbove), (Find(colony, Bento).Coins, colony.SavingsOf(Find(colony, Bento))));
        Assert.Equal(20 + 40 - Rule.DepositAbove, colony.Bank!.Vault);

        var broke = Change(colony, s => WithPurse(s, Bento, 1));
        broke.RunUntil(() => broke.SavingsOf(Find(broke, Bento)) < 40 - Rule.DepositAbove, 2 * GameTime.MinutesPerDay);
        Assert.Equal(41 - Rule.DepositAbove, broke.SavingsOf(Find(broke, Bento)) + Find(broke, Bento).Coins);
        AssertCoins(broke);
    }

    [Fact]
    public void A_rival_of_the_banker_does_not_leave_coins_there()
    {
        var colony = Start(s => WithBank(WithCoins(s, (Bento, 40)), Ana, 20) with { Bonds = [new Bond(Ana, Bento, -5000, BondKind.Rivals)] });
        colony.RunMinutes(9 * 60);
        Assert.Empty(colony.Bank!.Deposits);
        Assert.Equal(LoanAnswerKind.Rivalry, colony.Consider(Find(colony, Bento), 5).Kind);
    }

    [Fact]
    public void Each_refusal_says_what_was_missing()
    {
        var colony = Start(s => WithBank(WithBusiness(WithCoins(s, (Bento, 2)), Clara), Ana, 10) with
        {
            People = [.. WithTrade(WithCoins(s, (Bento, 2)), Bento).People],
        });
        var need = (12 * Rule.OwnPercent + 99) / 100;
        Assert.Equal(new LoanAnswer(Day, Bento, 12, LoanAnswerKind.LittleOfTheirOwn, 2, need), colony.Consider(Find(colony, Bento), 12));

        // Um negócio que nunca vendeu nada não mostra como pagaria.
        Assert.Equal((LoanAnswerKind.CannotPay, 0), (colony.Consider(Find(colony, Clara), 12) is var c ? c.Kind : default, colony.Consider(Find(colony, Clara), 12).Have));

        var rich = Change(colony, s => WithPurse(s, Bento, 12));
        Assert.Equal((LoanAnswerKind.VaultShort, 10), (rich.Consider(Find(rich, Bento), 12).Kind, rich.Consider(Find(rich, Bento), 12).Have));
        Assert.Equal(LoanAnswerKind.Granted, rich.Consider(Find(rich, Bento), 8).Kind);

        var owing = Change(rich, s => s with { Bank = s.Bank! with { Loans = [new Loan(1, Bento, 8, 2, 2, Day)] } });
        Assert.Equal(LoanAnswerKind.AlreadyOwes, owing.Consider(Find(owing, Bento), 5).Kind);
        var known = Change(rich, s => s with { Bank = s.Bank! with { Loans = [new Loan(1, Bento, 8, 2, 2, Day - 9) { State = LoanState.Lost }] } });
        Assert.Equal(LoanAnswerKind.BadRecord, known.Consider(Find(known, Bento), 5).Kind);
    }

    [Fact]
    public void The_reserve_of_the_savers_is_not_lent()
    {
        var colony = Start(s => WithBank(s, Ana, 10, b => b with { Vault = 30, Deposits = [new Deposit(Bento, 20)] }));
        Assert.Equal(30 - (20 * Rule.ReservePercent / 100), colony.CanLend);
    }

    [Fact]
    public void Someone_skilled_borrows_what_is_missing_opens_a_business_and_pays_back()
    {
        var colony = Start(s => WithBank(WithTrade(WithCoins(s, (Bento, 8), (Founder, 40), (Clara, 12)), Bento), Ana, 30));
        colony.RunUntil(() => colony.Bank!.Loans.Count > 0, GameTime.MinutesPerDay);
        var loan = colony.Bank!.Loans.Single();
        var missing = colony.Rules.Businesses.OpenCoins - 8;
        Assert.Equal((Bento, missing, missing * Rule.InterestPercent / 100), (loan.BorrowerId, loan.Amount, loan.Interest));
        Assert.Equal((30 - missing, colony.Rules.Businesses.OpenCoins), (colony.Bank.Vault, Find(colony, Bento).Coins));

        colony.RunUntil(() => colony.Businesses.Any(b => b.OwnerId == Bento), GameTime.MinutesPerDay);
        Assert.Contains(colony.Businesses, b => b.OwnerId == Bento);
        colony.RunUntil(() => colony.Bank.Loans[0].State != LoanState.Open, 12 * GameTime.MinutesPerDay);
        Assert.Equal((LoanState.Paid, 0), (colony.Bank.Loans[0].State, colony.Bank.Loans[0].Left));
        AssertCoins(colony);
    }

    [Fact]
    public void Late_payments_are_counted_and_the_bank_gives_up()
    {
        var colony = Start(s => WithBank(WithCoins(s), Ana, 30, b => b with { Vault = 22, Loans = [new Loan(1, Bento, 8, 2, 2, Day - 1)] }));
        colony.RunUntil(() => colony.Events.Any(e => e.Kind == EventKind.LoanLate), GameTime.MinutesPerDay);
        Assert.Equal((1, LoanState.Open), (colony.Bank!.Loans[0].LateDays, colony.Bank.Loans[0].State));

        colony.RunUntil(() => colony.Bank.Loans[0].State == LoanState.Lost, Rule.LateDays * GameTime.MinutesPerDay);
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.LoanLost, PersonId: Bento, Amount: 10 });
        Assert.Equal((22, null), (colony.Bank.Own, colony.Bank.End));
        AssertCoins(colony);
    }

    [Fact]
    public void Interest_at_the_end_of_the_season_goes_to_savers_and_to_the_house()
    {
        // O dia 48 fecha a estação.
        var colony = Start(s => WithBank(WithCoins(s), Ana, 20, b => b with { Vault = 34, Interest = 4, Deposits = [new Deposit(null, 7), new Deposit(Bento, 3)] }));
        colony.RunUntil(() => colony.Time.Hour == colony.Rules.Market.ClosesHour, GameTime.MinutesPerDay);
        colony.RunMinutes(1);
        Assert.Equal((9, 2), (colony.ChestSavings, 4 * Rule.SaversPercent / 100));
        Assert.Equal((0, 20), (colony.Bank!.Interest, colony.Bank.Own));
        AssertCoins(colony);
    }

    [Fact]
    public void When_the_banker_dies_alone_the_vault_pays_everyone_and_the_bank_ends()
    {
        var colony = Start(s => WithBank(WithCoins(s, (Clara, 20)), Ana, 10, b => b with { Vault = 12, Deposits = [new Deposit(null, 10), new Deposit(Bento, 5)], Loans = [new Loan(1, Clara, 3, 1, 1, Day)] }) is var t
            ? t with { Stock = Dry(t), People = Dying(t, Ana) } : s);
        colony.StayWithFounder();
        var chest = colony.Chest;
        colony.RunUntil(() => colony.Bank is not { End: null }, 120);
        Assert.Equal(BankEnd.NoHeir, colony.Bank!.End);
        Assert.False(colony.IsBankOpen);

        colony.RunUntil(() => colony.Bank is null, 12 * GameTime.MinutesPerDay);
        Assert.NotNull(colony.LastBank!.ClosedDay);
        Assert.Contains(colony.Chronicle, e => e.Kind == ChronicleKind.BankClosed);
        Assert.Equal((LoanState.Paid, chest + 10 + 1), (colony.LastBank.Loans[0].State, colony.Chest));
        AssertCoins(colony);
        AssertCoins(Change(colony, s => s));
    }

    [Fact]
    public void A_partner_takes_over_the_bank_and_the_savings()
    {
        var colony = Start(s => WithBank(WithCoins(s), Ana, 10, b => b with { Vault = 14, Deposits = [new Deposit(Bento, 4)] }) is var t
            ? t with { Stock = Dry(t), People = Dying(t, Ana), Bonds = [new Bond(Ana, Clara, 9900, BondKind.Couple)] } : s);
        colony.RunUntil(() => !Find(colony, Ana).IsAlive, 120);
        Assert.Equal((Clara, null), (colony.Bank!.OwnerId, colony.Bank.End));
        Assert.Contains(colony.Events, e => e is { Kind: EventKind.BankInherited, PersonId: Clara, OtherId: Ana });
        AssertCoins(colony);
    }

    [Fact]
    public void The_leader_saves_in_person_and_the_common_chest_increases_the_credit()
    {
        var colony = Start(s => WithBank(WithCoins(s, (Founder, 12)), Ana, 10) with { Chest = 20, CoinsIssued = 20 + 12 + 10 });
        var before = colony.CanLend;
        Assert.Equal(CommandResult.Ok, colony.MoveChest(toBank: true));
        Assert.Equal((Rule.Step, 20 - Rule.Step), (colony.ChestSavings, colony.Chest));
        Assert.True(colony.CanLend > before);
        Assert.Equal(CommandResult.Ok, colony.MoveChest(toBank: false));
        Assert.Equal((0, 20), (colony.ChestSavings, colony.Chest));

        Assert.Equal(CommandResult.Ok, colony.BankWithFounder(BankErrand.Deposit));
        Assert.Equal(0, colony.SavingsOf(colony.Founder));
        colony.RunUntil(() => colony.SavingsOf(colony.Founder) > 0, 240);
        Assert.Equal((Rule.Step, 12 - Rule.Step), (colony.SavingsOf(colony.Founder), colony.Founder.Coins));
        AssertCoins(colony);
    }

    [Fact]
    public void The_bank_cannot_be_placed_or_torn_down_by_the_leader_and_closes_at_night()
    {
        var colony = Start(s => WithBank(s, Ana, 10));
        Assert.Equal(CommandResult.NotAvailableYet, colony.CanPlace(BuildingKind.Bank, new GridPosition(BankCell.X, BankCell.Y + 3)));
        Assert.Equal(CommandResult.NotYours, colony.Demolish(BankId));
        colony.RunUntil(() => colony.Time.Hour == colony.Rules.Market.ClosesHour, GameTime.MinutesPerDay);
        Assert.Equal(CommandResult.BankClosed, colony.BankWithFounder(BankErrand.Deposit));
        Assert.Equal(CommandResult.BankClosed, colony.MoveChest(toBank: true));
    }

    [Fact]
    public void A_saved_game_keeps_the_accounts_and_refuses_coins_from_nowhere()
    {
        var colony = Start(s => WithBank(WithCoins(s), Ana, 10, b => b with
        {
            Vault = 12,
            Deposits = [new Deposit(null, 2), new Deposit(Bento, 3)],
            Loans = [new Loan(1, Clara, 3, 1, 1, Day) { Paid = 1, LateDays = 1 }],
            Answers = [new LoanAnswer(Day, Clara, 3, LoanAnswerKind.Granted, 6, 1)],
        }));
        var saved = colony.ToSnapshot();
        Assert.Equivalent(colony.Bank, Change(colony, s => s).Bank, strict: true);
        Assert.Throws<FormatException>(() => Change(colony, s => s with { Bank = saved.Bank! with { Vault = 13 } }));
        Assert.Null(Change(colony, s => s with { Bank = null, CoinsIssued = s.CoinsIssued - 12 }).Bank);
    }

    private static GridPosition MarketCell => new(TestGame.Scenario.Camp.X + 4, TestGame.Scenario.Camp.Y + 1);

    private static GridPosition WorkshopCell => new(TestGame.Scenario.Camp.X + 4, TestGame.Scenario.Camp.Y + 5);

    private static GridPosition BankCell => new(TestGame.Scenario.Camp.X + 7, TestGame.Scenario.Camp.Y + 1);

    private static void AssertCoins(Colony colony) => Assert.Equal(
        colony.CoinsIssued,
        colony.Chest + colony.People.Concat(colony.Visitors).Concat(colony.Departed).Sum(p => p.Coins) + colony.Businesses.Sum(b => b.Coins)
            + (colony.LastBank?.Vault ?? 0));

    private static Person Find(Colony colony, int id) => colony.People.First(p => p.Id == id);

    /// <summary>Uma partida com a banca pronta e o estoque cheio, pouco antes das nove da manhã.</summary>
    private static Colony Start(Func<ColonySnapshot, ColonySnapshot> change)
    {
        var colony = CommunityTests.Start(Day, s => change(s with
        {
            Minute = s.Minute - 5,
            Stock = new Dictionary<ResourceKind, int>
            {
                [ResourceKind.Water] = 100,
                [ResourceKind.Food] = 100,
                [ResourceKind.Wood] = 100,
                [ResourceKind.Stone] = 40,
                [ResourceKind.Hide] = 0,
            },
            Buildings = [.. s.Buildings, new BuildingSnapshot(MarketId, BuildingKind.Market, MarketCell, 240, true)],
            NextBuildingId = BankId + 1,
            Chest = 1,
            CoinsIssued = 1,
        }));
        var rules = colony.Rules with { Businesses = colony.Rules.Businesses with { PeoplePerBusiness = 2 } };
        return Colony.FromSnapshot(rules, colony.Map, colony.ToSnapshot(), TestGame.Scenario);
    }

    private static Colony Change(Colony colony, Func<ColonySnapshot, ColonySnapshot> change) =>
        Colony.FromSnapshot(colony.Rules, colony.Map, change(colony.ToSnapshot()), TestGame.Scenario);

    private static ColonySnapshot WithBank(ColonySnapshot s, int ownerId, int capital, Func<Bank, Bank>? change = null)
    {
        var bank = new Bank(ownerId, BankId, Day - 2, capital) { Capital = capital };
        bank = change?.Invoke(bank) ?? bank;
        return s with
        {
            Buildings = [.. s.Buildings, new BuildingSnapshot(BankId, BuildingKind.Bank, BankCell, 420, true, ownerId)],
            Bank = bank,
            CoinsIssued = s.CoinsIssued + bank.Vault,
        };
    }

    private static ColonySnapshot WithBusiness(ColonySnapshot s, int ownerId) => s with
    {
        Buildings = [.. s.Buildings, new BuildingSnapshot(WorkshopId, BuildingKind.Workshop, WorkshopCell, 360, true, ownerId)],
        Businesses = [new Business(1, ownerId, ownerId, ResourceKind.Wood, WorkshopId, Day - 3, 10, 3)],
        LastBusinessDay = Day,
        CoinsIssued = s.CoinsIssued + 10,
    };

    private static ColonySnapshot WithCoins(ColonySnapshot s, params (int Id, int Coins)[] purses) => s with
    {
        People = [.. s.People.Select(p => p with { Coins = purses.FirstOrDefault(x => x.Id == p.Id).Coins })],
        CoinsIssued = 1 + purses.Sum(x => x.Coins),
    };

    private static ColonySnapshot WithPurse(ColonySnapshot s, int id, int coins) => s with
    {
        CoinsIssued = s.CoinsIssued + coins - s.People.First(p => p.Id == id).Coins,
        People = [.. s.People.Select(p => p.Id == id ? p with { Coins = coins } : p)],
    };

    private static ColonySnapshot WithTrade(ColonySnapshot s, int id) => s with
    {
        People =
        [
            .. s.People.Select(p => p.Id == id
                ? p with { Trade = new Trade(Goal.Wood, 30), GoalMinutes = new Dictionary<Goal, int> { [Goal.Wood] = TestGame.Rules.Trades.SkilledFrom } } : p),
        ],
    };

    private static Dictionary<ResourceKind, int> Dry(ColonySnapshot s) => new(s.Stock) { [ResourceKind.Water] = 0 };

    private static List<PersonSnapshot> Dying(ColonySnapshot s, int id) =>
    [
        .. s.People.Select(p => p.Id == id
            ? p with { Health = 1, Needs = new Dictionary<NeedKind, Need>(p.Needs) { [NeedKind.Water] = new Need(0, 500) } } : p),
    ];
}
