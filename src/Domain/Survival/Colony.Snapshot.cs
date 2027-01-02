using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public sealed partial class Colony
{
    public ColonySnapshot ToSnapshot() => new()
    {
        ScenarioId = ScenarioId,
        Seed = Seed,
        Minute = Time.TotalMinutes,
        Camp = Camp,
        NextBuildingId = _nextBuildingId,
        Stock = new Dictionary<ResourceKind, int>(_stock),
        People = [.. _people.Select(Save)],
        Visitors = [.. _visitors.Select(Save)],
        Departed = [.. _departed.Select(Save)],
        Boat = Boat,
        NextBoatDay = _nextBoatDay,
        Ground = [.. _ground.Values.OrderBy(g => g.Position.Y).ThenBy(g => g.Position.X)],
        IsFirstTrailKnown = _isFirstTrailKnown,
        IsLivestockKnown = IsLivestockKnown,
        IsFieldKnown = IsFieldKnown,
        WinterFoodLow = _winterLow,
        YearFoodLow = _yearLow,
        FieldsToOpen = _fieldsToOpen,
        HearthsDay = _hearthsDay,
        ClothesDay = _clothesDay,
        LearningDay = _learningDay,
        RiskDay = _riskDay,
        Chores = _choresDay is { } choresDay ? new ChoresSnapshot(choresDay, ChoreShare, KeepsWatch, [.. _litter], _choreNewsDay, _watchDay, _watcherId, _shoutDay, _choreNewsId) : null,
        FoodDays = new Dictionary<FoodSource, int>(_foodDays),
        Nodes = [.. _nodes.Select(n => new NodeSnapshot(n.Id, n.Kind, n.Position, n.Amount, n.RegrowProgress, n.IsPlanted,
            n.IsThin, n.Kind == NodeKind.FishSpot ? n.AmountBefore : null, n.Kind == NodeKind.FishSpot ? n.AmountAtMidnight : null, n.Kind == NodeKind.Tree ? n.Stage : null))],
        Buildings =
        [
            .. _buildings.Select(b => new BuildingSnapshot(
                b.Id, b.Kind, b.Position, b.WorkDone, b.IsComplete, b.OwnerId, b.Condition, b.TendedDay, b.Eggs,
                b.CaredDay, b.Comfort, b.ComfortWork, b.Wood, b.WoodToCarry, b.StoneToCarry,
                !b.IsUnderWork || b.Builders.Count == 0 ? null : [.. b.Builders], b.IsComplete ? null : b.ProposedBy,
                b.PartnerId, b.Stage == HomeStage.Tent ? null : b.Stage, b.Rebuild, b.Crop?.ToSnapshot(), b.DarkDay)),
        ],
        Tools = [.. _tools.Select(t => new ToolSnapshot(t.Id, t.Kind, t.UsesLeft, t.HolderId, t.IsOnRack, t.MendWork))],
        CraftJobs = [.. _craftJobs.Select(j => new CraftJobSnapshot(j.Id, j.Kind, j.WorkDone))],
        NextToolId = _nextToolId,
        Animals =
        [
            .. _animals.Select(a => new AnimalSnapshot(
                a.Id, a.Kind, a.Home, a.Position, a.StepTarget, a.StepElapsed, a.FleeTarget, a.IsLeaving, a.PenId, a.LeaderId, a.BornDay, a.IsStalking)),
        ],
        Carcasses = [.. _carcasses],
        IsWolfDenFound = IsWolfDenFound,
        TracksReadDay = _tracksReadDay,
        NextAnimalId = _nextAnimalId,
        HeadStart = _headStart,
        FireFuel = FireFuel,
        Mission = Mission,
        Sights = [.. _sights],
        Revealed = SaveRevealed(),
        IsFireBuilt = IsFireBuilt,
        HasFireWood = _hasFireWood,
        FireWork = FireWork,
        FirstNight = FirstNight,
        PendingDilemma = PendingDilemma,
        Decisions = [.. _decisions],
        IsSettlement = IsSettlement,
        IsMoodKnown = IsMoodKnown,
        EveningDay = _eveningDay,
        Bonds = [.. _bonds],
        Priorities = new Dictionary<Goal, PriorityLevel>(_priorities),
        Chronicle = [.. _chronicle],
        Beginnings = Beginnings,
        BuildingRecords = [.. _records],
        YearMarks = [.. _yearMarks],
        Promises = [.. _promises],
        Followed = [.. _followed],
        ThiefId = _thiefId,
        Terms = [.. _terms],
        HeirId = _heirId,
        HeirNamedDay = _heirNamedDay,
        TradeNeed = new Dictionary<Goal, int>(_tradeNeed),
        LastTradeDay = _lastTradeDay,
        Ledger = [.. _ledger.Select(e => new LedgerEntry(e.Key.Day, e.Key.Resource, e.Key.Flow, e.Value))],
        LedgerSince = _ledgerSince,
        SavingFor = SavingFor,
        AreSavingsReported = _areSavingsReported,
        Proposal = Proposal,
        Wreck = Wreck is null ? null : WreckRecord,
        Vow = Vow,
        IsVowTurnDue = IsVowTurnDue,
        Tale = Tale,
        TurnedAway = [.. _turnedAway],
        IsTaleDue = IsTaleDue,
        TalePostponedUntil = _talePostponedUntil,
        Discoveries = [.. _discoveries],
        Weddings = [.. _weddings],
        AdoptionId = _adoptionId,
        DeclinedAdoptions = [.. _declinedAdoptions.Order()],
        LastOrphanDay = _lastOrphanDay,
        Greeting = Greeting,
        Street = Street,
        IsVowDue = IsVowDue,
        ColdNight = ColdNight,
        IsColdNightDue = IsColdNightDue,
        VowPostponedUntil = _vowPostponedUntil,
        PostponedWorks = [.. _postponed],
        PlaceNotices = [.. _placeNotices.Select(n => new PlaceNotice(n.Key, n.Value))],
        Chest = Chest,
        CoinsIssued = CoinsIssued,
        IsFirstSaleDone = _isFirstSaleDone,
        ForSale = [.. _forSale],
        Businesses = [.. _businesses],
        LastBusinessDay = _lastBusinessDay,
        HasFounderHelped = _hasFounderHelped,
        AreBusinessesAnnounced = _areBusinessesAnnounced,
        Editions = [.. _editions],
        Bank = _bank,
        EditorId = _editorId,
        IsNewspaperAnnounced = _isNewspaperAnnounced,
        Prices = new Dictionary<ResourceKind, int>(_prices),
        MarketDays = [.. _marketDays],
        Events = [.. _events],
        Forests = SaveForests(),
    };

    /// <summary>
    /// Recria a partida. Lança <see cref="FormatException"/> se o estado não servir para o mapa. O cenário completa
    /// saves antigos com as fontes e as ferramentas que ainda não existiam.
    /// </summary>
    public static Colony FromSnapshot(GameRules rules, WorldMap map, ColonySnapshot snapshot, Scenario? scenario = null)
    {
        Validate(map, snapshot);
        var colony = new Colony(rules, map, snapshot.ScenarioId, snapshot.Camp, new GameTime(snapshot.Minute), snapshot.Seed)
        {
            _nextBuildingId = snapshot.NextBuildingId,
            IsSettlement = snapshot.IsSettlement,
            IsMoodKnown = snapshot.IsMoodKnown,
            _eveningDay = snapshot.EveningDay,
            Boat = snapshot.Boat,
            _nextBoatDay = snapshot.NextBoatDay,
            _isFirstTrailKnown = snapshot.IsFirstTrailKnown,
            IsLivestockKnown = snapshot.IsLivestockKnown,
            IsFieldKnown = snapshot.IsFieldKnown,
            _winterLow = snapshot.WinterFoodLow,
            _yearLow = snapshot.YearFoodLow,
            _fieldsToOpen = snapshot.FieldsToOpen,
            _hearthsDay = snapshot.HearthsDay,
            _clothesDay = snapshot.ClothesDay,
            _learningDay = snapshot.LearningDay,
            _riskDay = snapshot.RiskDay,
        };
        foreach (var (food, day) in snapshot.FoodDays)
        {
            colony._foodDays[food] = day;
        }

        foreach (var (resource, amount) in snapshot.Stock)
        {
            colony._stock[resource] = amount;
        }

        if (snapshot.Chores is { } chores)
        {
            (colony._choresDay, colony.ChoreShare, colony.KeepsWatch) = (chores.Day, chores.Share, chores.KeepsWatch);
            (colony._choreNewsDay, colony._choreNewsId, colony._watchDay, colony._watcherId, colony._shoutDay) = (chores.NewsDay, chores.NewsId, chores.WatchDay, chores.WatcherId, chores.ShoutDay);
            colony._litter.AddRange(chores.Litter);
        }

        foreach (var (goal, level) in snapshot.Priorities)
        {
            colony._priorities[goal] = level;
        }

        colony._people.AddRange(snapshot.People.Select(p => colony.Load(p, scenario)));
        colony._visitors.AddRange(snapshot.Visitors.Select(p => colony.Load(p, scenario)));
        colony._departed.AddRange(snapshot.Departed.Select(p => colony.Load(p, scenario)));
        foreach (var cell in snapshot.Ground)
        {
            colony._ground[cell.Position] = cell;
        }

        foreach (var node in snapshot.Nodes.Select(
            n => new ResourceNode(n.Id, n.Kind, n.Position, n.Amount)
            {
                RegrowProgress = n.RegrowProgress,
                IsPlanted = n.IsPlanted,
                // Antes da 0.42, a árvore sem madeira era um toco, ou a muda que alguém plantou nele.
                Stage = n.Kind != NodeKind.Tree || n.Amount > 0 ? n.Stage ?? TreeStage.Adult
                    : n.Stage is null or TreeStage.Adult ? n.IsPlanted ? TreeStage.Seedling : TreeStage.Stump : n.Stage.Value,
                IsThin = n.IsThin,
                AmountBefore = n.AmountBefore ?? n.Amount,
                AmountAtMidnight = n.AmountAtMidnight ?? n.Amount,
            }))
        {
            colony.AddNode(node);
        }

        colony._buildings.AddRange(snapshot.Buildings.Select(
            b => new Building(b.Id, b.Kind, b.Position, b.OwnerId)
            {
                WorkDone = b.WorkDone,
                IsComplete = b.IsComplete,
                Condition = b.Condition,
                TendedDay = b.TendedDay,
                Eggs = b.Eggs,
                CaredDay = b.CaredDay,
                Comfort = b.Comfort,
                ComfortWork = b.ComfortWork,
                Wood = b.Wood,
                WoodToCarry = b.WoodToCarry,
                StoneToCarry = b.StoneToCarry,
                Builders = [.. b.Builders ?? []],
                ProposedBy = b.ProposedBy,
                PartnerId = b.PartnerId,
                Stage = b.Stage ?? HomeStage.Tent,
                Rebuild = b.Rebuild,
                DarkDay = b.DarkDay,
                Crop = b.Crop is { } crop ? Crop.From(crop) : b.Kind == BuildingKind.Field ? new Crop() : null,
            }));
        foreach (var bond in snapshot.Bonds)
        {
            colony._bonds.Add(bond);
        }

        colony._events.AddRange(snapshot.Events);
        colony._nextToolId = snapshot.NextToolId;
        colony._tools.AddRange((snapshot.Tools ?? []).Select(
            t => new Tool(t.Id, t.Kind, t.UsesLeft) { HolderId = t.HolderId, IsOnRack = t.IsOnRack, MendWork = t.MendWork }));
        colony._craftJobs.AddRange(snapshot.CraftJobs.Select(j => new CraftJob(j.Id, j.Kind, j.WorkDone)));
        colony._scenario = scenario;
        colony.PendingDilemma = snapshot.PendingDilemma;
        colony._decisions.AddRange(snapshot.Decisions);
        colony._promises.AddRange(snapshot.Promises);
        colony._followed.UnionWith(snapshot.Followed);
        colony._headStart = snapshot.HeadStart;
        colony._thiefId = snapshot.ThiefId;
        colony._heirId = snapshot.HeirId;
        colony._heirNamedDay = snapshot.HeirNamedDay;
        colony._lastTradeDay = snapshot.LastTradeDay;
        colony._ledgerSince = snapshot.LedgerSince > 0 ? snapshot.LedgerSince : colony.Time.Day;
        colony.SavingFor = snapshot.SavingFor;
        colony._areSavingsReported = snapshot.AreSavingsReported;
        colony.Proposal = snapshot.Proposal;
        colony.WreckRecord = snapshot.Wreck ?? new WreckRecord();
        colony.Vow = snapshot.Vow;
        colony.IsVowTurnDue = snapshot.IsVowTurnDue;
        colony.Tale = snapshot.Tale;
        colony._turnedAway.AddRange(snapshot.TurnedAway);
        colony.IsTaleDue = snapshot.IsTaleDue;
        colony._talePostponedUntil = snapshot.TalePostponedUntil;
        colony._discoveries.AddRange(snapshot.Discoveries);
        colony._weddings.AddRange(snapshot.Weddings);
        colony._adoptionId = snapshot.AdoptionId;
        colony._declinedAdoptions.UnionWith(snapshot.DeclinedAdoptions);
        colony._lastOrphanDay = snapshot.LastOrphanDay;
        colony.Greeting = snapshot.Greeting;
        colony.Street = snapshot.Street;
        colony.IsVowDue = snapshot.IsVowDue;
        colony.ColdNight = snapshot.ColdNight;
        colony.IsColdNightDue = snapshot.IsColdNightDue;
        colony._vowPostponedUntil = snapshot.VowPostponedUntil;
        colony._postponed.AddRange(snapshot.PostponedWorks);
        foreach (var notice in snapshot.PlaceNotices)
        {
            colony._placeNotices[notice.Kind] = notice.Day;
        }

        foreach (var entry in snapshot.Ledger)
        {
            colony._ledger[(entry.Day, entry.Resource, entry.Flow)] = entry.Amount;
        }

        (colony.Chest, colony.CoinsIssued, colony._isFirstSaleDone) = (snapshot.Chest, snapshot.CoinsIssued, snapshot.IsFirstSaleDone);
        colony._forSale.AddRange(snapshot.ForSale);
        colony._businesses.AddRange(snapshot.Businesses);
        colony._lastBusinessDay = snapshot.LastBusinessDay;
        colony._hasFounderHelped = snapshot.HasFounderHelped;
        colony._areBusinessesAnnounced = snapshot.AreBusinessesAnnounced;
        colony._bank = snapshot.Bank;
        colony._editions.AddRange(snapshot.Editions);
        colony._editorId = snapshot.EditorId;
        colony._isNewspaperAnnounced = snapshot.IsNewspaperAnnounced;
        colony._marketDays.AddRange(snapshot.MarketDays);
        foreach (var (good, price) in snapshot.Prices)
        {
            colony._prices[good] = price;
        }

        foreach (var (goal, hours) in snapshot.TradeNeed)
        {
            colony._tradeNeed[goal] = hours;
        }

        colony._terms.AddRange(snapshot.Terms.Count > 0 ? snapshot.Terms : [new LeadershipTerm(colony.Founder.Id, null, 1)]);
        if (snapshot.Chronicle is null)
        {
            colony.RebuildChronicle();
        }
        else
        {
            colony._chronicle.AddRange(snapshot.Chronicle);
        }

        colony.LoadRemembrance(snapshot);
        colony.FireFuel = snapshot.FireFuel;
        (colony.Mission, colony.FirstNight) = (snapshot.Mission, snapshot.FirstNight);
        (colony.IsFireBuilt, colony._hasFireWood, colony.FireWork) = (snapshot.IsFireBuilt, snapshot.HasFireWood, snapshot.FireWork);
        colony._sights.UnionWith(snapshot.Sights);
        colony.LoadRevealed(snapshot.Revealed);
        colony._nextAnimalId = snapshot.NextAnimalId;
        colony._carcasses.AddRange(snapshot.Carcasses);
        colony.IsWolfDenFound = snapshot.IsWolfDenFound;
        colony._tracksReadDay = snapshot.TracksReadDay;
        colony._animals.AddRange((snapshot.Animals ?? []).Select(a => new Animal(a.Id, a.Kind, a.Home, a.Position)
        {
            StepTarget = a.StepTarget,
            StepElapsed = a.StepElapsed,
            FleeTarget = a.FleeTarget,
            IsLeaving = a.IsLeaving,
            PenId = a.PenId,
            LeaderId = a.LeaderId,
            BornDay = a.BornDay,
            IsStalking = a.IsStalking,
        }));
        if (scenario is not null)
        {
            // O casco não entra em partida que começou com o barco inteiro, nem nasce árvore onde uma já saiu do lugar.
            foreach (var node in SourcesOf(map, scenario).Where(n => n.Kind is not (NodeKind.Wreck or NodeKind.Tree) && colony.NodeAt(n.Position) is null).ToList())
            {
                colony.AddNode(node);
            }

            if (snapshot.Tools is null)
            {
                colony.AddTools(scenario);
            }

            if (snapshot.Animals is null)
            {
                colony.AddAnimals(scenario);
            }
        }

        colony.LoadForests(snapshot.Forests);
        colony.MoveCircleOffStorehouse();
        colony.PlanSuccession();
        return colony;
    }

    /// <summary>O de quem fundou o lugar segue a aparência escolhida; o dos outros, o nome.</summary>
    private static bool IsWomanByDefault(Scenario? scenario, int id, string name, int? look) =>
        id == 1 ? look % 2 == 1 : scenario?.IsWomanNamed(name) ?? id % 2 == 0;

    private static PersonSnapshot Save(Person p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        BirthDay = p.BirthDay,
        AgeFromDay = p.AgeFromDay == p.BirthDay ? null : p.AgeFromDay,
        ParentIds = [.. p.ParentIds],
        IsWoman = p.IsWoman,
        AdopterIds = [.. p.AdopterIds],
        NamesakeId = p.NamesakeId,
        Expecting = p.Expecting,
        LeaderView = p.LeaderView,
        IsFounder = p.IsFounder,
        Position = p.Position,
        StepTarget = p.StepTarget,
        StepElapsed = p.StepElapsed,
        Needs = new Dictionary<NeedKind, Need>(p.Needs),
        Health = p.Health,
        Energy = p.Energy,
        Disposition = p.Disposition,
        SleptHundredths = p.SleptHundredths,
        Strain = p.Strain,
        IsTakingBreak = p.IsTakingBreak,
        DeathCause = p.DeathCause,
        FatalWork = p.FatalWork,
        Wound = p.Wound,
        ScaredAt = p.ScaredAt,
        Chores = p.Chores.Count > 0 ? new Dictionary<ChoreKind, int>(p.Chores) : null,
        ChoresToday = p.ChoresToday,
        Resents = p.Resents,
        RewardedDay = p.RewardedDay,
        DiedAt = p.DiedAt,
        Stress = p.Stress,
        Leisure = p.Leisure,
        IsTakingTimeOff = p.IsTakingTimeOff,
        IsVisitor = p.IsVisitor,
        IsAskingToStay = p.IsAskingToStay,
        IsBoarding = p.IsBoarding,
        WantsToLeave = p.WantsToLeave,
        UnhappyMinutes = p.UnhappyMinutes,
        DepartedAt = p.DepartedAt,
        Trust = p.Trust,
        PunishedAt = p.PunishedAt,
        StrolledDay = p.StrolledDay,
        Coins = p.Coins,
        MealDay = p.MealDay,
        ReadEdition = p.ReadEdition,
        Assignment = p.Assignment,
        Choice = p.Choice,
        Aptitudes = p.Aptitudes,
        Practice = new Dictionary<SkillKind, int>(p.Practice),
        Lore = [.. p.Lore.Select(l => new PlaceLore(l.Key, l.Value))],
        Crafts = p.Crafts is null ? null : new Dictionary<Goal, int>(p.Crafts),
        SpoiledAt = p.SpoiledAt,
        Trade = p.Trade,
        GoalMinutes = new Dictionary<Goal, int>(p.GoalMinutes),
        TradeMinutesToday = p.TradeMinutesToday,
        Order = p.Order,
        CuttingHalt = p.CuttingHalt,
        FoughtAt = p.FoughtAt,
        WaitedMinutes = p.WaitedMinutes,
        IsStaying = p.IsStaying,
        Cargo = p.Cargo,
        GatherProgress = p.GatherProgress,
        Refreshing = p.Refreshing,
        Habit = p.Habit,
        Look = p.Look,
        Address = p.Address,
        Feeling = p.Feeling,
        Gesture = p.Gesture,
        GestureDay = p.GestureDay,
        TentsChecked = p.TentsChecked,
        StoringMinutes = p.StoringMinutes,
        LoadsToday = p.LoadsToday,
        Path = [.. p.Path],
        PathTarget = p.PathTarget,
    };

    private Person Load(PersonSnapshot saved, Scenario? scenario)
    {
        // Antes da sucessão, só se guardava a idade no desembarque, e ela já andava com o calendário.
        var birthDay = saved.BirthDay ?? Life.BirthDayFor(saved.StartAge, 1);
        var person = new Person(saved.Id, saved.Name, birthDay, saved.IsFounder, saved.Position, saved.AgeFromDay)
        {
            StepTarget = saved.StepTarget,
            StepElapsed = saved.StepElapsed,
            Health = saved.Health,
            Energy = saved.Energy,
            Disposition = saved.Disposition,
            SleptHundredths = saved.SleptHundredths,
            Strain = saved.Strain,
            IsTakingBreak = saved.IsTakingBreak,
            DeathCause = saved.DeathCause,
            FatalWork = saved.FatalWork,
            Wound = saved.Wound,
            ScaredAt = saved.ScaredAt,
            Chores = saved.Chores is { } chores ? new Dictionary<ChoreKind, int>(chores) : [],
            ChoresToday = saved.ChoresToday,
            Resents = saved.Resents,
            RewardedDay = saved.RewardedDay,
            DiedAt = saved.DiedAt ?? (saved.DeathCause is null ? null : 0),
            ParentIds = [.. saved.ParentIds],
            IsWoman = saved.IsWoman ?? IsWomanByDefault(scenario, saved.Id, saved.Name, saved.Look),
            AdopterIds = [.. saved.AdopterIds],
            NamesakeId = saved.NamesakeId,
            Expecting = saved.Expecting,
            LeaderView = saved.LeaderView,
            Stress = saved.Stress,
            Leisure = saved.Leisure,
            IsTakingTimeOff = saved.IsTakingTimeOff,
            IsVisitor = saved.IsVisitor,
            IsAskingToStay = saved.IsAskingToStay,
            IsBoarding = saved.IsBoarding,
            WantsToLeave = saved.WantsToLeave,
            UnhappyMinutes = saved.UnhappyMinutes,
            DepartedAt = saved.DepartedAt,
            Trust = saved.Trust,
            PunishedAt = saved.PunishedAt,
            StrolledDay = saved.StrolledDay,
            Coins = saved.Coins,
            MealDay = saved.MealDay,
            ReadEdition = saved.ReadEdition,
            Assignment = saved.Assignment,
            Choice = saved.Choice,
            Aptitudes = saved.Aptitudes ?? AptitudesOf(scenario, saved.Name),
            Practice = new Dictionary<SkillKind, int>(saved.Practice),
            Lore = saved.Lore.ToDictionary(l => l.Place, l => l.Lore),
            Crafts = saved.Crafts is null ? null : new Dictionary<Goal, int>(saved.Crafts),
            SpoiledAt = saved.SpoiledAt,
            Trade = saved.Trade,
            GoalMinutes = new Dictionary<Goal, int>(saved.GoalMinutes),
            TradeMinutesToday = saved.TradeMinutesToday,
            Order = saved.Order,
            CuttingHalt = saved.CuttingHalt,
            FoughtAt = saved.FoughtAt,
            WaitedMinutes = saved.WaitedMinutes,
            IsStaying = saved.IsStaying,
            Cargo = saved.Cargo,
            GatherProgress = saved.GatherProgress,
            Refreshing = saved.Refreshing,
            Look = saved.Look,
            Address = saved.Address,
            Habit = saved.Habit ?? (saved.ParentIds.Count > 0 ? null : scenario)?.People.FirstOrDefault(p => p.Name == saved.Name)?.Gesture,
            Feeling = saved.Feeling,
            Gesture = saved.Gesture,
            GestureDay = saved.GestureDay,
            TentsChecked = saved.TentsChecked,
            StoringMinutes = saved.StoringMinutes,
            LoadsToday = saved.LoadsToday,
            Path = [.. saved.Path],
            PathTarget = saved.PathTarget,
        };
        foreach (var (kind, need) in saved.Needs)
        {
            person.Needs[kind] = need;
        }

        return person;
    }

    private static void Validate(WorldMap map, ColonySnapshot snapshot)
    {
        Require(snapshot.Minute >= 0, "tempo negativo");
        Require(snapshot.People.Count(p => p.IsFounder) == 1, "falta quem lidera");
        Require(snapshot.Stock.Values.All(amount => amount >= 0), "estoque negativo");
        Require(
            snapshot.CoinsIssued == snapshot.Chest + snapshot.People.Concat(snapshot.Visitors).Concat(snapshot.Departed).Sum(p => p.Coins)
                    + snapshot.Businesses.Sum(b => b.Coins) + (snapshot.Bank?.Vault ?? 0)
                && snapshot.Businesses.All(b => b.Coins >= 0) && snapshot.Chest >= 0 && snapshot.People.All(p => p.Coins >= 0),
            "as moedas não fecham");
        Require(snapshot.Buildings.All(b => b.WoodToCarry >= 0 && b.StoneToCarry >= 0), "material de obra negativo");
        Require(snapshot.ForSale.All(l => l.Amount > 0), "mercadoria sem quantidade");
        Require(
            snapshot.Businesses.All(b => b.IsClosed
                || (snapshot.People.Any(p => p.Id == b.OwnerId) && snapshot.Buildings.Any(w => w.Id == b.WorkshopId && w.Kind == BuildingKind.Workshop))),
            "negócio sem dono ou sem oficina");
        Require(
            snapshot.Bank is not { } bank || (bank.Vault >= 0 && bank.Deposits.All(d => d.Amount > 0) && bank.Loans.All(l => l.Paid >= 0 && l.Left >= 0)
                && (bank.ClosedDay is not null || snapshot.Buildings.Any(b => b.Id == bank.BuildingId && b.Kind == BuildingKind.Bank))
                && (bank.End is not null || snapshot.People.Any(p => p.Id == bank.OwnerId))),
            "as contas do banco não fecham");
        Require(
            snapshot.Editions.All(e => e.News.Concat(e.Held).All(id => id >= 1 && id <= (snapshot.Chronicle?.Count ?? 0))),
            "o jornal cita um fato que não existe");
        Require(snapshot.Ledger.All(e => e.Amount > 0), "contas do estoque com valor inválido");
        Require(
            snapshot.People.Concat(snapshot.Visitors).Select(p => p.Position).Append(snapshot.Camp)
                .Concat((snapshot.Animals ?? []).Select(a => a.Position)).Concat(snapshot.Carcasses.Select(c => c.Position))
                .All(p => Pathfinder.IsWalkable(map, p)),
            "alguém está fora da terra firme");
        Require(
            snapshot.Nodes.Select(n => n.Position).Concat(snapshot.Buildings.Select(b => b.Position)).Concat(snapshot.Discoveries.Select(d => d.Place))
                .All(map.Contains),
            "há algo fora do mapa");

        static void Require(bool condition, string problem)
        {
            if (!condition)
            {
                throw new FormatException($"Partida salva inválida: {problem}.");
            }
        }
    }

    private static IReadOnlyDictionary<SkillKind, int> AptitudesOf(Scenario? scenario, string name) =>
        scenario?.People.Concat(scenario.Castaways).Concat(scenario.Visitors).FirstOrDefault(p => p.Name == name)?.Aptitudes
        ?? new Dictionary<SkillKind, int>();
}
