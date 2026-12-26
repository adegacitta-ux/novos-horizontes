using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O primeiro banco. Uma casa de confiança abre um cofre: quem tem de sobra guarda lá, e quem tem negócio, ou quer abrir
/// um, pede emprestado. Quem cuida do banco decide sozinho e diz por quê. O jogador só pesa como os outros: guardando,
/// tirando ou pondo lá moedas da caixa comum.
/// </summary>
public sealed partial class Colony
{
    private const int KeptAnswers = 6;

    private Bank? _bank;

    /// <summary>O banco aberto, em obra ou fechando; nulo se não há nenhum.</summary>
    public Bank? Bank => _bank is { ClosedDay: null } ? _bank : null;

    /// <summary>O último banco, mesmo fechado, para as contas e a história.</summary>
    public Bank? LastBank => _bank;

    /// <summary>A casa do banco, pronta.</summary>
    public Building? BankHouse => Bank is { } bank ? _buildings.Find(b => b.Id == bank.BuildingId && b.IsComplete) : null;

    /// <summary>Se o banco atende: casa pronta, dentro do horário da banca, e sem estar fechando.</summary>
    public bool IsBankOpen => BankHouse is not null && Bank is { End: null } && Time.Hour >= Rules.Market.OpensHour && Time.Hour < Rules.Market.ClosesHour;

    /// <summary>Quanto a casa da pessoa tem guardado.</summary>
    public int SavingsOf(Person person) =>
        Bank is { } bank ? HouseOf(person).Members.Sum(m => bank.Deposits.FirstOrDefault(d => d.PersonId == m.Id)?.Amount ?? 0) : 0;

    /// <summary>Quanto a caixa comum tem guardado.</summary>
    public int ChestSavings => Bank?.Deposits.FirstOrDefault(d => d.PersonId is null)?.Amount ?? 0;

    /// <summary>O empréstimo que a casa ainda paga.</summary>
    public Loan? LoanOf(Person person) => Bank?.Loans.FirstOrDefault(l => l.State == LoanState.Open && HouseOf(person).Members.Any(m => m.Id == l.BorrowerId));

    /// <summary>Moedas que o banco pode emprestar sem tocar na reserva de quem guardou.</summary>
    public int CanLend => Bank is { } bank ? Math.Max(0, bank.Vault - ReserveOf(bank)) : 0;

    /// <summary>Quanto a casa pediria hoje, para o caixa do negócio ou para abrir um; zero se não precisa.</summary>
    public int LoanWantedBy(Person person)
    {
        var rule = Rules.Businesses;
        if (IsBankers(person))
        {
            return 0;
        }

        if (BusinessOfHouse(person) is { } business)
        {
            // Sem um dia de pagamento em caixa, com mais uma pessoa no serviço, pede para completar dois.
            var day = rule.LoadsPerDay * business.Wage * (business.Employees.Count + 1);
            return IsRunning(business) && business.Coins < day && WorkersOf(business).Count < rule.MaxWorkers && IsSellingWell(business.Good) ? Math.Min(Rules.Bank.MaxLoan, (2 * day) - business.Coins) : 0;
        }

        var missing = MissingToOpen(person) - SavingsOf(person);
        return missing > 0 ? Math.Clamp(missing, Rules.Bank.Step, Rules.Bank.MaxLoan) : 0;
    }

    /// <summary>A resposta que quem cuida do banco daria agora, com as contas que a explicam.</summary>
    public LoanAnswer Consider(Person person, int amount)
    {
        var (rule, bank) = (Rules.Bank, Bank!);
        var house = HouseOf(person).Members;
        var business = BusinessOfHouse(person);
        var own = PurseOf(person) + SavingsOf(person) + (business?.Coins ?? 0);
        var needed = Ceiling(amount * rule.OwnPercent, 100);
        var installment = Ceiling(amount + InterestOn(amount), rule.Installments);
        var earns = DailyGainOf(person, business);
        return FindPerson(bank.OwnerId) is { } banker && BondBetween(person, banker)?.Kind == BondKind.Rivals ? Answer(LoanAnswerKind.Rivalry)
            : bank.Loans.Any(l => l.State == LoanState.Lost && house.Any(m => m.Id == l.BorrowerId)) ? Answer(LoanAnswerKind.BadRecord)
            : LoanOf(person) is { } open ? Answer(LoanAnswerKind.AlreadyOwes, open.Left)
            : own < needed ? Answer(LoanAnswerKind.LittleOfTheirOwn, own, needed)
            : earns < installment ? Answer(LoanAnswerKind.CannotPay, earns, installment)
            : CanLend < amount ? Answer(LoanAnswerKind.VaultShort, CanLend, amount)
            : Answer(LoanAnswerKind.Granted, earns, installment);

        LoanAnswer Answer(LoanAnswerKind kind, int have = 0, int need = 0) => new(Time.Day, person.Id, amount, kind, have, need);
    }

    /// <summary>Quem lidera vai ao balcão guardar, tirar ou pedir emprestado.</summary>
    public CommandResult BankWithFounder(BankErrand errand)
    {
        if (BankHouse is not { } house || !IsBankOpen)
        {
            return CommandResult.BankClosed;
        }

        var problem = errand switch
        {
            _ when IsBankers(Founder) => CommandResult.NothingToDo,
            BankErrand.Deposit when PurseOf(Founder) == 0 => CommandResult.NotEnoughCoins,
            BankErrand.Withdraw when SavingsOf(Founder) == 0 => CommandResult.NothingToDo,
            BankErrand.Borrow when LoanWantedBy(Founder) == 0 => CommandResult.NothingToDo,
            _ => CommandResult.Ok,
        };
        return problem != CommandResult.Ok ? problem
            : GiveFounderOrder(new Order(OrderKind.Bank, TargetId: house.Id, Errand: errand), CounterOf(house), p => p == CounterOf(house));
    }

    /// <summary>Guarda no banco, ou tira dele, moedas da caixa comum. É assim que o jogador aumenta o crédito da vila.</summary>
    public CommandResult MoveChest(bool toBank)
    {
        if (!IsBankOpen)
        {
            return CommandResult.BankClosed;
        }

        var amount = Math.Min(Rules.Bank.Step, toBank ? Chest : ChestSavings);
        if (amount == 0)
        {
            return CommandResult.NotEnoughCoins;
        }

        if (toBank)
        {
            Chest -= amount;
            Save(null, amount);
            return CommandResult.Ok;
        }

        var paid = Take(null, amount);
        Chest += paid;
        return paid > 0 ? CommandResult.Ok : CommandResult.VaultEmpty;
    }

    private int ReserveOf(Bank bank) => Ceiling(bank.Saved * Rules.Bank.ReservePercent, 100);

    private int InterestOn(int amount) => Ceiling(amount * Rules.Bank.InterestPercent, 100);

    private static int Ceiling(int value, int by) => (value + by - 1) / by;

    /// <summary>Se a pessoa é da casa que cuida do banco: ela não guarda nem pede a si mesma.</summary>
    public bool IsBankers(Person person) => Bank is { } bank && HouseOf(person).Members.Any(m => m.Id == bank.OwnerId);

    private Business? BusinessOfHouse(Person person)
    {
        var house = HouseOf(person).Members;
        return _businesses.Find(b => !b.IsClosed && house.Any(m => m.Id == b.OwnerId));
    }

    /// <summary>Se a pessoa só não abre um negócio amanhã por falta de moedas.</summary>
    private bool CouldOpen(Person person) => AreBusinessesKnown
        && (person.IsFounder ? FounderBusiness is null : HasRoomForBusiness && IsReadyToOpen(person) && Time.Day + 1 - _lastBusinessDay >= Rules.Businesses.DaysBetween);

    /// <summary>Moedas que faltam em casa para a pessoa abrir o seu negócio; zero se ela não vai abrir.</summary>
    private int MissingToOpen(Person person) => CouldOpen(person) ? Math.Max(0, Rules.Businesses.OpenCoins - PurseOf(person)) : 0;

    /// <summary>Ganho de um dia: o que sobrou por dia ao negócio ou, para quem vai abrir, uma carga por dia no preço de hoje.</summary>
    private int DailyGainOf(Person person, Business? business)
    {
        if (business is null)
        {
            return PriceOf(person.Trade is { Goal: Goal.Food or Goal.Wood } trade ? ResourceOf(trade.Goal) : GoodMostWanted()) * BusinessLoad;
        }

        var days = business.Days.Where(d => d.Day < Time.Day).TakeLast(Rules.Bank.Installments).ToList();
        return days.Count == 0 ? 0 : Math.Max(0, days.Sum(d => d.Income - d.Wages) / days.Count);
    }

    private void Save(int? personId, int amount)
    {
        var bank = _bank!;
        var before = bank.Deposits.FirstOrDefault(d => d.PersonId == personId)?.Amount ?? 0;
        _bank = bank with { Vault = bank.Vault + amount, Deposits = WithDeposit(bank, personId, before + amount) };
    }

    /// <summary>Tira do que está guardado, até onde o cofre alcança, e devolve quanto saiu.</summary>
    private int Take(int? personId, int amount)
    {
        var bank = _bank!;
        var saved = bank.Deposits.FirstOrDefault(d => d.PersonId == personId)?.Amount ?? 0;
        var paid = Math.Min(Math.Min(amount, saved), bank.Vault);
        _bank = bank with { Vault = bank.Vault - paid, Deposits = WithDeposit(bank, personId, saved - paid) };
        return paid;
    }

    private static IReadOnlyList<Deposit> WithDeposit(Bank bank, int? personId, int amount) =>
        [.. bank.Deposits.Where(d => d.PersonId != personId).Concat(amount > 0 ? [new Deposit(personId, amount)] : []).OrderBy(d => d.PersonId ?? 0)];

    private void UpdateBank()
    {
        if (!AreCoinsKnown || Time.Minute != 0)
        {
            return;
        }

        if (Time.Hour == Rules.Businesses.Hour && _bank is null or { ClosedDay: not null })
        {
            OpenBankByInitiative();
        }
        else if (Time.Hour == Rules.Market.ClosesHour && BankHouse is not null)
        {
            // Os negócios já fecharam o dia, e sabem o que têm para pagar.
            foreach (var loan in _bank!.Loans.Where(l => l.State == LoanState.Open && l.TakenDay < Time.Day).ToList())
            {
                Collect(loan);
            }

            if (_bank!.End is null)
            {
                SettleBank();
            }

            if (_bank!.End is not null)
            {
                PayBack();
            }
        }
    }

    /// <summary>
    /// Abre a casa que tem mais moedas paradas, de alguém que está de bem com a vida e tem um amigo ou par: ninguém guarda
    /// dinheiro com quem não conhece. Pode ter um negócio, mas não um patrão.
    /// </summary>
    private void OpenBankByInitiative()
    {
        var rule = Rules.Bank;
        if (Time.Day < rule.StartDay || Market is null || _businesses.Count(b => b.OpenedDay < Time.Day) < rule.MinBusinesses
            || (_bank?.ClosedDay is { } closed && Time.Day - closed < rule.DaysBetween))
        {
            return;
        }

        var owner = _people
            .Where(p => p is { IsAlive: true, IsFounder: false, WantsToLeave: false } && StageOf(p) == LifeStage.Adult && MoodOf(p) != MoodLevel.Stressed
                && EmployeeRecordOf(p) is null && SpareToOpen(p) >= rule.OpenCoins && !HouseOf(p).Members.Any(m => m.IsFounder) && _bank?.OwnerId != p.Id
                && _bonds.Exists(b => b.Has(p.Id) && b.Kind is BondKind.Friends or BondKind.Couple))
            .OrderByDescending(SpareToOpen).ThenBy(p => p.Id)
            .FirstOrDefault();
        if (owner is null)
        {
            return;
        }

        var house = _buildings.Find(b => b is { Kind: BuildingKind.Bank, IsComplete: true });
        var material = house is null ? rule.MaterialCoins : 0;
        if (house is null)
        {
            var cost = Rules.Buildings[BuildingKind.Bank];
            if (!IsMet(Goal.Wood) || _stock[ResourceKind.Wood] - ReservedOf(ResourceKind.Wood) < cost.WoodCost + FirewoodPerNight
                || _stock[ResourceKind.Stone] - ReservedOf(ResourceKind.Stone) < cost.StoneCost || ChooseBankCell() is not { } cell)
            {
                return;
            }

            TakeFromStock(ResourceKind.Wood, cost.WoodCost, StockFlow.Construction);
            TakeFromStock(ResourceKind.Stone, cost.StoneCost, StockFlow.Construction);
            house = new Building(_nextBuildingId++, BuildingKind.Bank, cell, null) { WoodToCarry = cost.WoodCost, StoneToCarry = cost.StoneCost };
            _buildings.Add(house);
        }

        var capital = Math.Min(SpareToOpen(owner) - material, rule.MaxCapitalCoins);
        TakeCoins(owner, material + capital);
        Chest += material;
        house.OwnerId = owner.Id;
        _bank = new Bank(owner.Id, house.Id, Time.Day, capital) { Capital = capital };
        Report(new GameEvent(house.IsComplete ? EventKind.BankOpened : EventKind.BankPlanned, Time.TotalMinutes, owner.Id));
    }

    /// <summary>Moedas da casa além do que os adultos dela guardam para viver.</summary>
    private int SpareToOpen(Person person) => PurseOf(person) - (Rules.Bank.WithdrawBelow * HouseOf(person).Members.Count(IsAdult));

    private GridPosition? ChooseBankCell() => Map.Positions()
        .Where(c => c.DistanceTo(Camp) > 2 && IsFree(c) && IsFree(CounterAt(c)))
        .OrderBy(c => IsTrail(c) || IsTrail(CounterAt(c)) ? 2 : _buildings.TrueForAll(b => DistanceTo(b, c) >= 2 && DistanceTo(b, CounterAt(c)) >= 2) ? 0 : 1)
        .ThenBy(c => _nodes.Exists(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(c) <= 1))
        .ThenBy(c => c.DistanceTo(Market!.Position))
        .ThenBy(c => c.DistanceTo(Camp))
        .Cast<GridPosition?>()
        .FirstOrDefault(c => CheckGround(BuildingKind.Bank, c!.Value) == CommandResult.Ok);

    /// <summary>A ida ao banco que faz sentido agora: tirar o que falta em casa, pedir para o negócio ou guardar o que sobra.</summary>
    private Order? PlanBanking(Person person)
    {
        if (!IsBankOpen || person.Cargo is not null || !IsAdult(person) || person.IsTakingTimeOff
            || (Time.TotalMinutes + (person.Id * 11)) % IdleDecisionMinutes != 0
            || Enum.GetValues<Goal>().Any(IsShort) || HouseOf(person) is not { } house
            || house.Members.Any(m => m != person && m.Order?.Kind == OrderKind.Bank))
        {
            return null;
        }

        return ErrandOf(person, house) is { } errand ? new Order(OrderKind.Bank, TargetId: BankHouse!.Id, Errand: errand) : null;
    }

    private BankErrand? ErrandOf(Person person, House house)
    {
        var (rule, bank) = (Rules.Bank, Bank!);
        var adults = house.Members.Count(IsAdult);
        if (bank.Vault > 0 && SavingsOf(person) is > 0 and var saved
            && (house.Coins < rule.WithdrawBelow * adults || (MissingToOpen(person) is > 0 and var missing && saved >= missing)))
        {
            return BankErrand.Withdraw;
        }

        if (IsBankers(person))
        {
            return null;
        }

        if (LoanOf(person) is null && LoanWantedBy(person) is > 0 and var wanted && IsWorthAsking(person, house, wanted))
        {
            return BankErrand.Borrow;
        }

        return house.Coins >= (rule.DepositAbove * adults) + rule.Step && LoanOf(person) is null && !CouldOpen(person)
            && FindPerson(bank.OwnerId) is { } banker && BondBetween(person, banker)?.Kind != BondKind.Rivals
                ? BankErrand.Deposit : null;
    }

    /// <summary>Depois de um não, só volta quando passou um tempo e o motivo já não é o mesmo.</summary>
    private bool IsWorthAsking(Person person, House house, int amount) =>
        Bank!.Answers.LastOrDefault(a => house.Members.Any(m => m.Id == a.PersonId)) is not { } last || last.Kind == LoanAnswerKind.Granted
        || (Time.Day - last.Day >= Rules.Bank.AskAgainDays && Consider(person, amount).Kind != last.Kind);

    private bool VisitBank(Person person, Order order)
    {
        if (order.Errand is not { } errand || BankHouse is not { } house || house.Id != order.TargetId || !IsBankOpen)
        {
            return false;
        }

        var travel = TravelTo(person, CounterOf(house), 0);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (person.StoringMinutes < Rules.Bank.ServeMinutes)
        {
            person.StoringMinutes++;
            return true;
        }

        person.StoringMinutes = 0;
        var adults = HouseOf(person).Members.Count(IsAdult);
        switch (errand)
        {
            case BankErrand.Deposit:
                var spare = person.IsFounder ? Math.Min(Rules.Bank.Step, PurseOf(person)) : PurseOf(person) - (Rules.Bank.DepositAbove * adults);
                if (spare > 0)
                {
                    Save(person.Id, TakeCoins(person, spare));
                    if (person.IsFounder)
                    {
                        Report(new GameEvent(EventKind.CoinsSaved, Time.TotalMinutes, person.Id, Amount: spare));
                    }
                }

                break;
            case BankErrand.Withdraw:
                Withdraw(person, person.IsFounder ? Rules.Bank.Step : Math.Max(MissingToOpen(person), (((Rules.Bank.WithdrawBelow + Rules.Bank.DepositAbove) / 2) * adults) - PurseOf(person)));
                break;
            default:
                Lend(person);
                break;
        }

        return false;
    }

    private void Withdraw(Person person, int wanted)
    {
        var amount = Math.Min(wanted, SavingsOf(person));
        var paid = 0;
        foreach (var member in HouseOf(person).Members)
        {
            paid += Take(member.Id, amount - paid);
        }

        person.Coins += paid;
        if (paid < amount || person.IsFounder)
        {
            Report(new GameEvent(paid < amount ? EventKind.VaultRanShort : EventKind.CoinsWithdrawn, Time.TotalMinutes, person.Id, Amount: paid));
        }
    }

    private void Lend(Person person)
    {
        var amount = LoanWantedBy(person);
        if (amount == 0)
        {
            return;
        }

        var answer = Consider(person, amount);
        var bank = _bank!;
        _bank = bank with { Answers = [.. bank.Answers.TakeLast(KeptAnswers - 1), answer] };
        if (answer.Kind != LoanAnswerKind.Granted)
        {
            Report(new GameEvent(EventKind.LoanRefused, Time.TotalMinutes, person.Id, OtherId: bank.OwnerId, Amount: amount));
            return;
        }

        var interest = InterestOn(amount);
        _bank = _bank with
        {
            Vault = bank.Vault - amount,
            Loans = [.. bank.Loans, new Loan(bank.Loans.Count + 1, person.Id, amount, interest, Ceiling(amount + interest, Rules.Bank.Installments), Time.Day)],
        };
        if (BusinessOfHouse(person) is { } business)
        {
            // Não é venda: entra no caixa sem contar como ganho.
            Update(business with { Coins = business.Coins + amount });
        }
        else
        {
            person.Coins += amount;
        }

        Report(new GameEvent(EventKind.LoanGranted, Time.TotalMinutes, person.Id, OtherId: bank.OwnerId, Amount: amount));
    }

    /// <summary>A prestação do dia sai do caixa do negócio e, se faltar, da casa. Quem fica dias sem pagar perde o crédito.</summary>
    private void Collect(Loan loan)
    {
        var due = Math.Min(loan.Installment, loan.Left);
        var borrower = FindPerson(loan.BorrowerId);
        var paid = 0;
        if (borrower is { IsAlive: true, DepartedAt: null })
        {
            if (BusinessOfHouse(borrower) is { } business)
            {
                paid = Math.Min(due, business.Coins);
                Update(business with { Coins = business.Coins - paid });
            }

            paid += TakeCoins(borrower, due - paid);
        }

        Receive(loan, paid, isMissed: paid == 0, isGone: borrower is not { IsAlive: true, DepartedAt: null });
    }

    private void Receive(Loan loan, int paid, bool isMissed, bool isGone)
    {
        var bank = _bank!;
        var next = loan with { Paid = loan.Paid + paid, LateDays = isMissed ? loan.LateDays + 1 : 0 };
        next = next with
        {
            State = next.Left == 0 ? LoanState.Paid
                : next.LateDays >= Rules.Bank.LateDays || isGone ? LoanState.Lost : LoanState.Open,
        };
        _bank = bank with
        {
            Vault = bank.Vault + paid,
            Interest = bank.Interest + (Math.Max(0, next.Paid - loan.Amount) - Math.Max(0, loan.Paid - loan.Amount)),
            Loans = [.. bank.Loans.Select(l => l.Id == loan.Id ? next : l)],
        };
        EventKind? news = next.State switch
        {
            LoanState.Paid => EventKind.LoanRepaid,
            LoanState.Lost => EventKind.LoanLost,
            _ => next.LateDays == 1 ? EventKind.LoanLate : null,
        };
        if (next.State == LoanState.Lost && FindPerson(loan.BorrowerId) is { } borrower)
        {
            Resent(borrower, new Grievance(GrievanceKind.LoanLost, Time.TotalMinutes, borrower.Id), p => p.Id == bank.OwnerId);
        }

        if (news is { } kind)
        {
            Report(new GameEvent(kind, Time.TotalMinutes, loan.BorrowerId, OtherId: bank.OwnerId, Amount: next.State == LoanState.Paid ? loan.Amount : next.Left));
        }
    }

    /// <summary>
    /// Fim do dia: quem abriu cobre do próprio bolso o que se perdeu; no fim da estação, os juros são divididos, e o que
    /// passa do dinheiro que a casa pôs no cofre volta para ela.
    /// </summary>
    private void SettleBank()
    {
        var (rule, owner) = (Rules.Bank, FindPerson(_bank!.OwnerId)!);
        if (_bank.Own < 0)
        {
            _bank = _bank with { Vault = _bank.Vault + TakeCoins(owner, -_bank.Own) };
            if (_bank.Own < 0)
            {
                CloseBank(BankEnd.Broke);
                return;
            }
        }

        if (Time.Day % Rules.DaysPerSeason != 0)
        {
            return;
        }

        ShareInterest(Ceiling(_bank.Interest * rule.SaversPercent, 100));
        var gain = Math.Min(_bank.Own - _bank.Capital, CanLend);
        if (gain > 0)
        {
            _bank = _bank with { Vault = _bank.Vault - gain };
            owner.Coins += gain;
        }
    }

    /// <summary>Cada um ganha conforme o que guardou; as moedas que não se dividem vão a quem guardou mais.</summary>
    private void ShareInterest(int share)
    {
        var deposits = _bank!.Deposits.OrderByDescending(d => d.Amount).ToList();
        var parts = deposits.ConvertAll(d => share * d.Amount / _bank.Saved);
        var rest = share - parts.Sum();
        _bank = _bank with
        {
            Interest = 0,
            Deposits = [.. deposits.Select((d, i) => d with { Amount = d.Amount + parts[i] + (i < rest ? 1 : 0) }).OrderBy(d => d.PersonId ?? 0)],
        };
    }

    private void CloseBank(BankEnd reason)
    {
        _bank = _bank! with { End = reason };
        foreach (var person in _people.Where(p => p.Order?.Kind == OrderKind.Bank))
        {
            person.SetOrder(null);
        }

        Report(new GameEvent(EventKind.BankClosing, Time.TotalMinutes, _bank.OwnerId, Amount: (int)reason));
    }

    /// <summary>
    /// Fechando, o cofre é dividido entre quem guardou, na proporção de cada um, a cada dia. Quando nada mais falta
    /// receber, o banco acaba: o que sobrar é da casa que o abriu, e o que faltar está perdido.
    /// </summary>
    private void PayBack()
    {
        var (vault, saved) = (_bank!.Vault, _bank.Saved);
        foreach (var deposit in _bank.Deposits)
        {
            Refund(deposit, vault >= saved ? deposit.Amount : vault * deposit.Amount / saved);
        }

        // As moedas que a divisão não alcança vão a quem tem mais a receber.
        while (_bank.Vault > 0 && _bank.Saved > 0)
        {
            Refund(_bank.Deposits.MaxBy(d => d.Amount)!, 1);
        }

        if (_bank.Loans.Any(l => l.State == LoanState.Open))
        {
            return;
        }

        var lost = _bank.Saved;
        if (FindPerson(_bank.OwnerId) is { IsAlive: true, DepartedAt: null } owner)
        {
            owner.Coins += _bank.Vault;
        }
        else
        {
            Chest += _bank.Vault;
        }

        _bank = _bank with { Vault = 0, Deposits = [], ClosedDay = Time.Day };
        if (_buildings.Find(b => b.Id == _bank.BuildingId) is { } house)
        {
            house.OwnerId = null;
        }

        Report(new GameEvent(EventKind.BankClosed, Time.TotalMinutes, _bank.OwnerId, Amount: lost));

        void Refund(Deposit deposit, int amount)
        {
            var paid = Take(deposit.PersonId, amount);
            if (deposit.PersonId is { } id && FindPerson(id) is { IsAlive: true, DepartedAt: null } person)
            {
                person.Coins += paid;
            }
            else
            {
                Chest += paid;
            }
        }
    }

    /// <summary>
    /// Quando alguém morre ou vai embora: o que tinha guardado passa ao herdeiro ou à caixa comum, e quem parte leva o que o
    /// cofre alcança. A dívida fica com quem assume o negócio. Sem ninguém para cuidar dele, o banco começa a fechar.
    /// </summary>
    private void PassOnBank(Person person, bool isDeath)
    {
        if (Bank is not { } bank)
        {
            return;
        }

        var heir = HeirsOf(person).Find(p => IsAdult(p) || p.IsFounder);
        if (!isDeath)
        {
            person.Coins += Take(person.Id, int.MaxValue);
        }

        bank = _bank!;
        if (bank.Deposits.FirstOrDefault(d => d.PersonId == person.Id) is { } left)
        {
            bank = bank with { Deposits = WithDeposit(bank, person.Id, 0) };
            var before = bank.Deposits.FirstOrDefault(d => d.PersonId == heir?.Id)?.Amount ?? 0;
            bank = bank with { Deposits = WithDeposit(bank, heir?.Id, before + left.Amount) };
        }

        if (heir is not null)
        {
            bank = bank with { Loans = [.. bank.Loans.Select(l => l.State == LoanState.Open && l.BorrowerId == person.Id ? l with { BorrowerId = heir.Id } : l)] };
        }

        _bank = bank;
        if (bank.OwnerId != person.Id)
        {
            return;
        }

        if (bank.End is null && heir is not null)
        {
            _bank = bank with { OwnerId = heir.Id };
            _buildings.Find(b => b.Id == bank.BuildingId)!.OwnerId = heir.Id;
            Report(new GameEvent(EventKind.BankInherited, Time.TotalMinutes, heir.Id, OtherId: person.Id));
        }
        else if (bank.End is null)
        {
            CloseBank(isDeath ? BankEnd.NoHeir : BankEnd.OwnerLeft);
        }
    }

    /// <summary>Quem parte, ou morre, sem ninguém para assumir a dívida paga antes o que puder.</summary>
    private void PayDebts(Person person)
    {
        if (Bank is null || HeirsOf(person).Exists(p => IsAdult(p) || p.IsFounder))
        {
            return;
        }

        foreach (var loan in Bank.Loans.Where(l => l.State == LoanState.Open && l.BorrowerId == person.Id).ToList())
        {
            var paid = Math.Min(loan.Left, person.Coins);
            person.Coins -= paid;
            Receive(loan, paid, isMissed: false, isGone: true);
        }
    }

    private void OpenBankHouse(Building site)
    {
        if (Bank is { } bank && bank.BuildingId == site.Id)
        {
            Report(new GameEvent(EventKind.BankOpened, Time.TotalMinutes, bank.OwnerId));
        }
    }
}
