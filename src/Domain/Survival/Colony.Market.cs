using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// As moedas e a banca. Cada casa busca por conta própria algo para vender, e o que uma gasta é o que a outra ganha:
/// depois da divisão do primeiro dia, moedas só entram e saem da ilha no bolso de alguém. O estoque comum continua
/// alimentando todos, com ou sem dinheiro.
/// </summary>
public sealed partial class Colony
{
    private readonly List<MarketLot> _forSale = [];
    private readonly Dictionary<ResourceKind, int> _prices = [];
    private readonly List<MarketDay> _marketDays = [];
    private bool _isFirstSaleDone;

    /// <summary>A banca pronta, se houver.</summary>
    public Building? Market => _buildings.Find(b => b is { Kind: BuildingKind.Market, IsComplete: true });

    /// <summary>Se as moedas já foram divididas.</summary>
    public bool AreCoinsKnown => CoinsIssued > 0;

    /// <summary>Todas as moedas que existem, inclusive as que foram embora com alguém.</summary>
    public int CoinsIssued { get; private set; }

    /// <summary>Moedas da caixa comum: compram para o estoque quando ele está no fim.</summary>
    public int Chest { get; private set; }

    /// <summary>O que está na banca, na ordem em que será vendido.</summary>
    public IReadOnlyList<MarketLot> ForSale => _forSale;

    /// <summary>O movimento dos últimos dias, do mais antigo ao mais novo.</summary>
    public IReadOnlyList<MarketDay> MarketDays => _marketDays;

    /// <summary>Chão diante do balcão, onde fica quem compra e quem vende.</summary>
    public static GridPosition CounterOf(Building market) => CounterAt(market.Position);

    private static GridPosition CounterAt(GridPosition market) => new(market.X + 1, market.Y);

    /// <summary>Se a célula é uma das três da frente do armazém, onde fica empilhado o que está guardado.</summary>
    private static bool IsYardOf(GridPosition storehouse, GridPosition cell) =>
        cell != storehouse && cell.X - storehouse.X is 0 or 1 && cell.Y - storehouse.Y is 0 or 1;

    public IEnumerable<ResourceKind> Goods => Rules.Market.Prices.Keys.Order();

    /// <summary>As casas, da que tem mais moedas à que tem menos.</summary>
    public IReadOnlyList<House> Houses =>
    [
        .. _people.Where(p => p.IsAlive).Select(HouseOf).DistinctBy(h => h.Head.Id)
            .OrderByDescending(h => h.Coins).ThenBy(h => h.Head.Id),
    ];

    public int PriceOf(ResourceKind good) => _prices.TryGetValue(good, out var price) ? price : Rules.Market.Prices[good];

    public int OnSale(ResourceKind good) => _forSale.Where(l => l.Good == good).Sum(l => l.Amount);

    /// <summary>Quanto a casa ainda tem na banca, à espera de comprador, sem contar o que é de um negócio.</summary>
    public int OnSaleFrom(House house) => _forSale.Where(l => l.BusinessId is null && house.Members.Any(m => m.Id == l.SellerId)).Sum(l => l.Amount);

    /// <summary>As moedas da casa em que a pessoa mora.</summary>
    public int PurseOf(Person person) => HouseOf(person).Coins;

    /// <summary>A pessoa, o par e os filhos menores. Quem é menor pertence à casa dos pais.</summary>
    public House HouseOf(Person person)
    {
        var head = person;
        if (!IsAdult(person) && !person.IsFounder)
        {
            head = GuardiansOf(person).FirstOrDefault(p => p.IsAlive && _people.Contains(p)) ?? person;
        }

        var partner = PartnerOf(head) is { IsVisitor: false } other && _people.Contains(other) ? other : null;
        var elders = partner is null ? [head] : partner.IsFounder || (partner.Id < head.Id && !head.IsFounder) ? new[] { partner, head } : [head, partner];
        var children = _people.Where(p => p.IsAlive && !p.IsFounder && !elders.Contains(p) && !IsAdult(p) && elders.Any(GuardiansOf(p).Contains))
            .OrderBy(p => p.AgeFromDay).ThenBy(p => p.Id);
        var members = elders.Concat(children).ToList();
        return new House(members, members.Sum(m => m.Coins));
    }

    /// <summary>Na banca, quem lidera vende o que carrega ou, de mãos vazias, compra uma refeição.</summary>
    private CommandResult UseMarketWithFounder(Building market)
    {
        if (Founder.Cargo is { } cargo && Rules.Market.Prices.ContainsKey(cargo.Resource) && cargo.Hides == 0)
        {
            if (OnSale(cargo.Resource) >= Rules.Market.Capacity)
            {
                return CommandResult.MarketFull;
            }

            var result = GiveFounderOrder(new Order(OrderKind.Deposit), CounterOf(market), p => p == CounterOf(market));
            if (result == CommandResult.Ok)
            {
                Founder.Cargo = cargo with { Use = CargoUse.ForSale };
            }

            return result;
        }

        if (Founder.Cargo is not null || OnSale(ResourceKind.Food) == 0 || Founder.GetNeed(NeedKind.Food).Value >= Rules.Market.MealBelow)
        {
            return CommandResult.NothingToTrade;
        }

        return PurseOf(Founder) < PriceOf(ResourceKind.Food)
            ? CommandResult.NotEnoughCoins
            : GiveFounderOrder(
                new Order(OrderKind.Shop, TargetId: market.Id, Good: ResourceKind.Food), CounterOf(market), p => p == CounterOf(market));
    }

    private void UpdateMarket()
    {
        if (Market is null)
        {
            return;
        }

        if (CoinsIssued == 0)
        {
            ShareCoins();
        }

        if (Time.Hour == Rules.Market.ClosesHour && Time.Minute == 0)
        {
            CloseMarketDay();
        }
    }

    /// <summary>Uma vez na partida: as moedas que vieram no barco são divididas por cabeça, com uma parte para a caixa.</summary>
    private void ShareCoins()
    {
        foreach (var person in _people.Where(p => p.IsAlive))
        {
            person.Coins += Rules.Market.CoinsPerPerson;
        }

        Chest = Rules.Market.ChestPerPerson * LivingCount;
        CoinsIssued = Chest + Everyone.Sum(p => p.Coins);
        Report(new GameEvent(EventKind.MarketOpened, Time.TotalMinutes, Amount: Rules.Market.CoinsPerPerson));
    }

    private void CloseMarketDay()
    {
        foreach (var good in Goods)
        {
            var left = OnSale(good);
            var missed = left > 0 ? 0 : Houses.Count(h => WantsButMissed(h, good));
            var today = Today(good) with { Left = left, Missed = missed };
            NoteDay(today);
            _prices[good] = Math.Clamp(
                PriceOf(good) + (missed > 0 ? 1 : left > today.Sold ? -1 : 0), Rules.Market.MinPrice, Rules.Market.MaxPrice);
        }

        _marketDays.RemoveAll(d => d.Day <= Time.Day - Rules.Market.KeepDays);
    }

    private bool WantsButMissed(House house, ResourceKind good) =>
        house.Coins >= PriceOf(good) && (good == ResourceKind.Wood ? WoodWantedBy(house) > 0
            : house.Members.Any(m => m.MealDay < Time.Day && IsAdult(m) && !m.IsFounder));

    private MarketDay Today(ResourceKind good) =>
        _marketDays.Find(d => d.Day == Time.Day && d.Good == good) ?? new MarketDay(Time.Day, good, PriceOf(good));

    private void NoteDay(MarketDay day)
    {
        _marketDays.RemoveAll(d => d.Day == day.Day && d.Good == day.Good);
        _marketDays.Add(day);
    }

    private bool IsMarketOpen => Market is not null && Time.Hour >= Rules.Market.OpensHour && Time.Hour < Rules.Market.ClosesHour;

    /// <summary>Madeira que falta em casa para o próximo conserto e a próxima melhoria da barraca.</summary>
    private int WoodWantedBy(House house)
    {
        if (house.Members.Select(OwnTentOf).FirstOrDefault(t => t is { IsComplete: true }) is not { } home)
        {
            return 0;
        }

        var wanted = RepairOf(home).WoodCost + (home.Comfort < Rules.Pastimes.HomeLevels ? Rules.Pastimes.HomeWoodCost : 0);
        return Math.Max(0, wanted - home.Wood);
    }

    /// <summary>A ida à banca que faz sentido agora: para o grupo, por uma refeição ou por madeira para a casa.</summary>
    private Order? PlanShopping(Person person)
    {
        if (!IsMarketOpen || person.Cargo is not null || _forSale.Count == 0)
        {
            return null;
        }

        var market = Market!;
        if (GoodForGroup(person) is { } needed)
        {
            return new Order(OrderKind.Shop, TargetId: market.Id, Good: needed, ForGroup: true);
        }

        var house = HouseOf(person);
        if (IsAdult(person) && person.MealDay < Time.Day && person.GetNeed(NeedKind.Food).Value < Rules.Market.MealBelow
            && OnSale(ResourceKind.Food) > 0 && house.Coins >= PriceOf(ResourceKind.Food))
        {
            return new Order(OrderKind.Shop, TargetId: market.Id, Good: ResourceKind.Food);
        }

        // A madeira espera o tempo livre, e uma refeição para cada adulto da casa vem antes dela.
        var meals = house.Members.Count(IsAdult) * PriceOf(ResourceKind.Food);
        return person.Choice is null && IsAdult(person) && OnSale(ResourceKind.Wood) > 0 && WoodWantedBy(house) > 0
            && house.Coins >= PriceOf(ResourceKind.Wood) + meals
            && !house.Members.Any(m => m != person && (m.Order is { Kind: OrderKind.Shop, Good: ResourceKind.Wood } || m.Cargo?.Use == CargoUse.ForHouse))
                ? new Order(OrderKind.Shop, TargetId: market.Id, Good: ResourceKind.Wood) : null;
    }

    /// <summary>Quando o estoque não chega ao fim do dia, quem cuida dele usa a caixa comum. Uma pessoa por vez.</summary>
    private ResourceKind? GoodForGroup(Person person)
    {
        if (person.Choice is not { Goal: Goal.Food or Goal.Wood } choice || !IsShort(choice.Goal))
        {
            return null;
        }

        var good = ResourceOf(choice.Goal);
        return OnSale(good) > 0 && Chest >= PriceOf(good) && !_people.Exists(p => p.Order is { ForGroup: true }) ? good : null;
    }

    private bool Shop(Person person, Order order)
    {
        if (_buildings.Find(b => b.Id == order.TargetId) is not { IsComplete: true } market || order.Good is not { } good
            || OnSale(good) == 0 || person.Cargo is not null)
        {
            return false;
        }

        var travel = TravelTo(person, CounterOf(market), 0);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (person.StoringMinutes < Rules.Market.ServeMinutes)
        {
            person.StoringMinutes++;
            return true;
        }

        person.StoringMinutes = 0;
        var isMeal = good == ResourceKind.Food && !order.ForGroup;
        var wanted = order.ForGroup ? Rules.CarryCapacity : isMeal ? 1 : Math.Min(Rules.CarryCapacity, WoodWantedBy(HouseOf(person)));
        var bought = Math.Min(Math.Min(wanted, OnSale(good)), (order.ForGroup ? Chest : PurseOf(person)) / PriceOf(good));
        if (bought == 0)
        {
            return false;
        }

        var source = Buy(person, good, bought, order.ForGroup);
        if (isMeal)
        {
            person.MealDay = Time.Day;
            var hunger = person.GetNeed(NeedKind.Food).Value + Rules.Needs[NeedKind.Food].RestoredPerUnit;
            person.Needs[NeedKind.Food] = new Need(Math.Min(GameRules.Full, hunger), 0);
            person.Refreshing = new Refreshment(NeedKind.Food, Rules.Needs[NeedKind.Food].ConsumeMinutes);
            RememberFood(source);
        }
        else
        {
            person.Cargo = new Cargo(good, bought, Source: source, Use: order.ForGroup ? CargoUse.Bought : CargoUse.ForHouse);
        }

        return false;
    }

    /// <summary>Paga, na ordem em que as mercadorias chegaram (as de oficina antes), e devolve de onde veio a comida.</summary>
    private FoodSource? Buy(Person buyer, ResourceKind good, int amount, bool isForGroup)
    {
        var price = PriceOf(good);
        FoodSource? source = null;
        for (var left = amount; left > 0;)
        {
            // O que passou por uma oficina está mais bem preparado e sai primeiro.
            var index = _forSale.FindIndex(l => l.Good == good && l.BusinessId is not null);
            index = index < 0 ? _forSale.FindIndex(l => l.Good == good) : index;
            var lot = _forSale[index];
            var taken = Math.Min(left, lot.Amount);
            left -= taken;
            source ??= lot.Source;
            Pay(isForGroup ? null : buyer, lot, taken * price);
            if (taken == lot.Amount)
            {
                _forSale.RemoveAt(index);
            }
            else
            {
                _forSale[index] = lot with { Amount = lot.Amount - taken };
            }

            if (!_isFirstSaleDone && !isForGroup && lot.SellerId is { } seller && HouseOf(buyer).Members.All(m => m.Id != seller))
            {
                _isFirstSaleDone = true;
                Report(new GameEvent(EventKind.FirstSale, Time.TotalMinutes, seller, OtherId: buyer.Id, Good: good));
            }
        }

        if (isForGroup)
        {
            Report(new GameEvent(EventKind.ChestSpent, Time.TotalMinutes, buyer.Id, Amount: amount * price, Good: good));
        }

        NoteDay(Today(good) with { Sold = Today(good).Sold + amount });
        return source;
    }

    /// <summary>Passa moedas de um bolso a outro; nulo é a caixa comum. Quem compra gasta primeiro o que é seu.</summary>
    private void Pay(Person? buyer, MarketLot lot, int amount)
    {
        if (buyer is null)
        {
            Chest -= amount;
        }
        else
        {
            var due = amount;
            foreach (var member in HouseOf(buyer).Members.OrderBy(m => m == buyer ? 0 : 1))
            {
                var part = Math.Min(due, member.Coins);
                (member.Coins, due) = (member.Coins - part, due - part);
            }
        }

        if (OpenBusiness(lot.BusinessId) is { } business)
        {
            Earn(business, amount);
        }
        else if (_people.Find(p => p.Id == lot.SellerId && p.IsAlive) is { } seller)
        {
            seller.Coins += amount;
        }
        else
        {
            Chest += amount;
        }
    }

    /// <summary>
    /// O que buscar para vender. Só quando o grupo está abastecido: quem tem ofício, porque vive disso, e quem está com
    /// pouco dinheiro, sem tomar o lugar da próxima carga de uma oficina. A mercadoria do próprio ofício vem antes; depois, a que rende mais e está mais em falta.
    /// </summary>
    private Order? PlanSupply(Person person)
    {
        var house = HouseOf(person);
        var hasTrade = person.Trade?.Goal is Goal.Food or Goal.Wood;
        if (!IsMarketOpen || JobOf(person) is not null || !IsMet(Goal.Food) || !IsMet(Goal.Wood) || HasGoodsOut(house)
            || (!hasTrade && house.Coins >= Rules.Market.ComfortableCoins * house.Members.Count(IsAdult)))
        {
            return null;
        }

        return Goods
            .Where(g => RoomFor(g) - (_businesses.Exists(b => b.Good == g && IsRunning(b)) ? BusinessLoad : 0) >= Rules.CarryCapacity)
            .OrderBy(g => person.Trade is { } trade && trade.Goal is Goal.Food or Goal.Wood && ResourceOf(trade.Goal) == g ? 0 : 1)
            .ThenByDescending(g => PriceOf(g) * RoomFor(g))
            .Select(g => SourceToSell(person, g) is { } node ? new Order(OrderKind.Gather, TargetId: node.Id, ForSale: true, Good: g) : null)
            .FirstOrDefault(o => o is not null);
    }

    /// <summary>Uma carga por casa de cada vez: sem isso, quem vive da venda ocupa a banca inteira e os outros nunca ganham.</summary>
    private bool HasGoodsOut(House house) =>
        OnSaleFrom(house) > 0 || house.Members.Any(m => m.Order is { ForSale: true } || m.Cargo?.Use == CargoUse.ForSale);

    /// <summary>Lugar na banca, descontando o que já está a caminho.</summary>
    private int RoomFor(ResourceKind good) => Rules.Market.Capacity - OnSale(good)
        - _people.Where(p => (p.Order is { ForSale: true } o && o.Good == good)
            || (p.Cargo is { Use: CargoUse.ForSale } c && c.Resource == good))
            .Sum(p => Rules.CarryCapacity + ((p.Order?.BusinessId ?? p.Cargo?.BusinessId) is null ? 0 : Rules.Businesses.ExtraPerLoad));

    private ResourceNode? SourceToSell(Person person, ResourceKind good) => Nearest(
        person,
        _nodes.Where(n => Rules.Nodes[n.Kind].Resource == good && n.Kind != NodeKind.Wreck && IsRevealed(n.Position) && n.Amount >= Rules.CarryCapacity && !n.IsThin && HasRoomFor(person, n)
            && CanGatherAutomatically(n)
            && (!Rules.Nodes[n.Kind].RequiresTool || HasFreeTool(person, n.Kind))),
        n => n.Position);

    /// <summary>Leva à banca o que é para vender e à barraca o que a casa comprou.</summary>
    private Travel DeliverOwn(Person person, Cargo cargo)
    {
        if (cargo is { BusinessId: not null, IsPrepared: false })
        {
            return Prepare(person, cargo);
        }

        var place = cargo.Use == CargoUse.ForSale ? Market : HouseOf(person).Members.Select(OwnTentOf).FirstOrDefault(t => t is { IsComplete: true });
        if (place is null || (cargo.Use == CargoUse.ForSale && OnSale(cargo.Resource) >= Rules.Market.Capacity))
        {
            // Sem banca, sem lugar nela ou sem casa, a carga fica para o grupo.
            person.Cargo = cargo with { Use = CargoUse.Group, BusinessId = null };
            return Travel.OnTheWay;
        }

        var travel = cargo.Use == CargoUse.ForSale ? TravelTo(person, CounterOf(place), 0) : TravelTo(person, place.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel;
        }

        if (person.StoringMinutes < (cargo.Use == CargoUse.ForSale ? Rules.Market.ServeMinutes : Rules.StoreMinutes))
        {
            person.StoringMinutes++;
            return Travel.OnTheWay;
        }

        person.StoringMinutes = 0;
        if (cargo.Use == CargoUse.ForHouse)
        {
            place.Wood += cargo.Amount;
            person.Cargo = null;
            return Travel.Arrived;
        }

        var placed = Math.Min(cargo.Amount, Rules.Market.Capacity - OnSale(cargo.Resource));
        var business = OpenBusiness(cargo.BusinessId);
        _forSale.Add(new MarketLot(business?.OwnerId ?? person.Id, cargo.Resource, placed, cargo.Source, business?.Id));
        if (business is not null)
        {
            CountLoad(business, person);
        }

        NoteDay(Today(cargo.Resource) with { Brought = Today(cargo.Resource).Brought + placed });
        person.Cargo = placed < cargo.Amount ? cargo with { Amount = cargo.Amount - placed, Use = CargoUse.Group, BusinessId = null } : null;
        return Travel.Arrived;
    }

    /// <summary>As moedas e as mercadorias de quem morreu ficam com o par, com o filho mais velho ou com a caixa comum.</summary>
    private void LeaveEstate(Person person)
    {
        PayDebts(person);
        var heir = new[] { PartnerOf(person) }.Concat(ChildrenOf(person))
            .FirstOrDefault(p => p is { IsAlive: true, IsVisitor: false } && p != person && _people.Contains(p));
        if (heir is null)
        {
            Chest += person.Coins;
        }
        else
        {
            heir.Coins += person.Coins;
        }

        person.Coins = 0;
        GiveLots(person, heir?.Id);
        PassOnBusiness(person, isDeath: true);
        PassOnBank(person, isDeath: true);
    }

    /// <summary>Quem parte leva as moedas; o que deixou na banca passa a ser do grupo.</summary>
    private void CloseAccount(Person person)
    {
        PassOnBusiness(person, isDeath: false);
        PayDebts(person);
        PassOnBank(person, isDeath: false);
        GiveLots(person, null);
    }

    private void GiveLots(Person from, int? toId)
    {
        for (var i = 0; i < _forSale.Count; i++)
        {
            _forSale[i] = _forSale[i].SellerId == from.Id ? _forSale[i] with { SellerId = toId } : _forSale[i];
        }
    }

    /// <summary>Quem vem morar aqui traz as suas moedas; quem já tinha partido com algumas volta com elas.</summary>
    private void BringCoins(Person person)
    {
        if (AreCoinsKnown && person.Coins == 0)
        {
            person.Coins = Rules.Market.NewcomerCoins;
            CoinsIssued += person.Coins;
        }
    }

    /// <summary>Ao desmontar a banca, o que estava nela vai para o estoque.</summary>
    private void ClearMarket(Building building)
    {
        if (building.Kind == BuildingKind.Market)
        {
            foreach (var lot in _forSale)
            {
                AddToStock(lot.Good, lot.Amount, StockFlow.Salvaged);
            }

            _forSale.Clear();
        }
    }
}
