using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O jornal do assentamento: quem escreve escolhe os fatos mais importantes desde a última folha e os põe no mural. Os
/// outros leem no tempo livre, e o que leem mexe com a confiança em quem lidera.
/// </summary>
public sealed partial class Colony
{
    private const int LeakRoll = 3500;
    private const int LeakHour = 10;

    private readonly List<Edition> _editions = [];
    private int? _editorId;
    private bool _isNewspaperAnnounced;

    /// <summary>Todas as edições, da primeira à última.</summary>
    public IReadOnlyList<Edition> Editions => _editions;

    /// <summary>O mural pronto, se houver.</summary>
    public Building? Board => _buildings.Find(b => b is { Kind: BuildingKind.Board, IsComplete: true });

    /// <summary>Quem escreve o jornal; nulo antes da primeira edição.</summary>
    public Person? Editor => _editorId is { } id && _people.Find(p => p.Id == id) is { } editor && CanEdit(editor) ? editor : null;

    /// <summary>O chão diante do mural: o meio é de quem escreve, e os três servem para ler.</summary>
    public static IReadOnlyList<GridPosition> FrontOf(GridPosition board) =>
        [new(board.X + 1, board.Y), new(board.X + 1, board.Y - 1), new(board.X + 1, board.Y + 1)];

    /// <summary>Se a pessoa está diante do mural, escrevendo a próxima edição.</summary>
    public bool IsWriting(Person person) =>
        person is { IsAlive: true, StepTarget: null, IsTakingBreak: false, Order: { Kind: OrderKind.Write, Cell: { } cell } } && person.Position == cell;

    public ChronicleEntry? FindFact(int id) => id >= 1 && id <= _chronicle.Count ? _chronicle[id - 1] : null;

    /// <summary>Quantos moradores já leram a edição e quantos podem ler, sem contar quem a escreveu.</summary>
    public (int Read, int Total) ReadersOf(Edition edition)
    {
        var readers = _people.Where(p => p is { IsAlive: true, IsFounder: false, DepartedAt: null } && CanWork(p) && p.Id != edition.EditorId).ToList();
        return (readers.Count(p => p.ReadEdition >= edition.Number), readers.Count);
    }

    private bool CanEdit(Person person) =>
        person is { IsAlive: true, IsFounder: false, IsVisitor: false, WantsToLeave: false, DepartedAt: null } && CanWork(person);

    /// <summary>
    /// A primeira folha sai assim que há mural e assunto; depois, uma por estação, no primeiro dia em que der.
    /// </summary>
    private bool IsEditionDue
    {
        get
        {
            var rule = Rules.Newspaper;
            if (Board is null || !IsSettlement)
            {
                return false;
            }

            var seasonStart = Time.Day - ((Time.Day - 1) % Rules.DaysPerSeason);
            return (_editions.LastOrDefault() is not { } last || (last.Day < seasonStart && Time.Day - last.Day >= rule.MinDays)) && NewsSince().Any();
        }
    }

    private void UpdateNewspaper()
    {
        if (Time.Minute != 0)
        {
            return;
        }

        if (!_isNewspaperAnnounced && Time.Hour == Rules.Newspaper.Hour && IsSettlement && IsAvailable(BuildingKind.Board))
        {
            _isNewspaperAnnounced = true;
            Report(new GameEvent(EventKind.NewspaperLearned, Time.TotalMinutes));
        }

        if (Time.Hour == LeakHour && _editions.LastOrDefault() is { IsCensored: true, IsLeaked: false } held && Time.Day == held.Day + Rules.Newspaper.LeakDays
            && Roll(held.Number, LeakRoll, 100) < Rules.Newspaper.LeakPercent)
        {
            _editions[^1] = held with { IsLeaked = true };
            ChangeTrustOfAll(-Rules.Newspaper.LeakTrust);
            Report(new GameEvent(EventKind.NewsLeaked, Time.TotalMinutes, held.EditorId));
        }
    }

    /// <summary>Quem escreve vai ao mural de manhã. Se falta algo ao grupo, isso vem antes, mas só até o meio do dia.</summary>
    private Order? PlanWriting(Person person)
    {
        var rule = Rules.Newspaper;
        if (Time.Hour < rule.Hour || Time.Hour > rule.LastHour || !IsEditionDue
            || (Time.Hour < rule.LateHour && Enum.GetValues<Goal>().Any(IsShort)))
        {
            return null;
        }

        // Escreve quem mais gente conhece; e continua escrevendo enquanto estiver aqui.
        _editorId = (Editor ?? _people.Where(CanEdit)
            .MaxBy(p => (BondsOf(p).Count(b => b.Kind is BondKind.Friends or BondKind.Couple), SkillPercent(p, SkillKind.Handcraft), -p.Id)))?.Id;
        if (person.Id != _editorId || person.Cargo is not null)
        {
            return null;
        }

        var spot = FrontOf(Board!.Position)[0];
        return _people.Exists(p => p != person && p.IsAlive && p.Order is { Pastime: PastimeKind.Read } o && o.Cell == spot)
            ? null : new Order(OrderKind.Write, spot, Board.Id);
    }

    private bool WriteNews(Person person, Order order)
    {
        if (order.Cell is not { } cell || Board?.Id != order.TargetId || !IsEditionDue)
        {
            return false;
        }

        var travel = TravelTo(person, cell, 0);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (person.GatherProgress < Rules.Newspaper.WriteMinutes)
        {
            person.GatherProgress++;
            return true;
        }

        if (HasBadNews)
        {
            // Uma escolha de cada vez: com outra na mesa, a folha espera.
            PendingDilemma ??= DilemmaKind.BadNews;
            return true;
        }

        Publish(person.Id, isCensored: false);
        return false;
    }

    /// <summary>Uma palavra quebrada ou moedas demais na casa de quem lidera: o jogador decide se sai.</summary>
    private bool HasBadNews => IsTrustKnown && (IsLeaderHoarding || NewsSince().Any(CanBeHeld));

    /// <summary>As notícias ruins para quem lidera que esperam uma decisão.</summary>
    public IReadOnlyList<ChronicleEntry> BadNews => !IsTrustKnown ? [] : [.. NewsSince().Where(CanBeHeld)];

    /// <summary>O que já se espalhou não dá mais para segurar.</summary>
    private bool CanBeHeld(ChronicleEntry fact) => IsBadNews(fact) && fact.Id > (_editions.LastOrDefault()?.LastFact ?? 0);

    private static bool IsBadNews(ChronicleEntry fact) => fact.Kind == ChronicleKind.PromiseBroken;

    /// <summary>Os fatos que cabem na próxima edição, do mais importante ao menos. O que vazou da última também conta.</summary>
    private IEnumerable<ChronicleEntry> NewsSince()
    {
        var last = _editions.LastOrDefault();
        var from = DawnOf(Math.Max(1, Time.Day - Rules.Newspaper.FirstDays));
        return _chronicle
            .Where(f => (last is null ? f.Minute >= from : f.Id > last.LastFact || (last.IsLeaked && last.Held.Contains(f.Id))) && ImportanceOf(f) > 0)
            .OrderByDescending(ImportanceOf).ThenByDescending(f => f.Id);
    }

    /// <summary>De 0 a 100. Zero fica só na crônica: o que repete outro fato ou é assunto de uma pessoa só.</summary>
    private static int ImportanceOf(ChronicleEntry fact) => fact.Kind switch
    {
        ChronicleKind.LeaderChanged => 100,
        ChronicleKind.Died => 95,
        ChronicleKind.Born => 88,
        ChronicleKind.Adopted => 87,
        ChronicleKind.Wedding => 86,
        ChronicleKind.StreetNamed => 85,
        ChronicleKind.PromiseBroken => 84,
        ChronicleKind.Left => 82,
        ChronicleKind.Theft => 80,
        ChronicleKind.BankClosed => 79,
        ChronicleKind.BankOpened => 78,
        ChronicleKind.BusinessClosed => 76,
        ChronicleKind.LoanLost => 75,
        ChronicleKind.Couple => 74,
        ChronicleKind.BusinessOpened => 73,
        ChronicleKind.BusinessInherited or ChronicleKind.BankInherited => 72,
        ChronicleKind.Joined => 70,
        ChronicleKind.WorkerHurt => 69,
        ChronicleKind.PlaceForgotten => 68,
        ChronicleKind.HeirNamed => 66,
        ChronicleKind.FirstHarvest => 65,
        ChronicleKind.CropLost => 63,
        ChronicleKind.ForestNamed => 62,
        ChronicleKind.Choice => fact.Choice is DilemmaChoice.LetItOut or DilemmaChoice.HoldItBack ? 0 : 64,
        ChronicleKind.WinterEndured => 60,
        ChronicleKind.Milestone => fact.Milestone is MilestoneKind.FullHouse ? 58 : 0,
        ChronicleKind.PromiseKept => 56,
        ChronicleKind.FirstBuilding => fact.Building is BuildingKind.Board or BuildingKind.Bank ? 0 : 54,
        ChronicleKind.FirstSale => 53,
        ChronicleKind.TradeMastered => 52,
        ChronicleKind.FirstTamed => 50,
        ChronicleKind.Feast => 48,
        ChronicleKind.TradeStarted => 45,
        ChronicleKind.Rivals => 40,
        ChronicleKind.PlaceKnown => 35,
        ChronicleKind.TradeLearned => 30,
        ChronicleKind.Friends => 20,
        _ => 0,
    };

    private void Publish(int editorId, bool isCensored)
    {
        var last = _editions.LastOrDefault();
        var fromDay = last?.Day ?? Math.Max(1, Time.Day - Rules.Newspaper.FirstDays);
        var facts = NewsSince().ToList();
        var held = isCensored ? facts.Where(CanBeHeld).Select(f => f.Id).ToList() : [];
        var days = _marketDays.Where(d => d.Day >= fromDay).ToList();
        var edition = new Edition(
            (last?.Number ?? 0) + 1, Time.Day, fromDay, editorId,
            [.. facts.Where(f => !held.Contains(f.Id)).Take(Rules.Newspaper.MaxNews).Select(f => f.Id)],
            _chronicle.Count, LivingCount,
            !AreCoinsKnown ? [] :
            [
                .. Goods.Select(g => new PriceNews(g, days.Find(d => d.Good == g)?.Price ?? PriceOf(g), PriceOf(g), days.Where(d => d.Good == g).Sum(d => d.Sold))),
            ],
            [.. new[] { ResourceKind.Food, ResourceKind.Wood }.Select(r => (r, Sum: Sum(r, fromDay, Time.Day))).Select(s => new StockNews(s.r, s.Sum.In, s.Sum.Out))],
            [
                .. _businesses.Where(IsRunning).Select(b => (b.Id, Days: b.Days.Where(d => d.Day >= fromDay).ToList()))
                    .Select(b => new BusinessNews(b.Id, b.Days.Sum(d => d.Loads), b.Days.Sum(d => d.Income), b.Days.Sum(d => d.Wages))),
            ],
            IsLeaderHoarding && !isCensored ? LeaderSharePercent : null)
        {
            IsCensored = isCensored,
            Held = held,
        };
        _editions.Add(edition);
        if (FindPerson(editorId) is { } editor)
        {
            editor.ReadEdition = edition.Number;
        }

        Report(new GameEvent(EventKind.EditionPublished, Time.TotalMinutes, editorId, Amount: edition.Number));
    }

    /// <summary>Deixar sair custa a confiança de quem lê; segurar custa a de quem escreveu e pode vazar.</summary>
    private void SettleBadNews(DilemmaChoice choice)
    {
        var isCensored = choice == DilemmaChoice.HoldItBack;
        if (_people.Find(p => p.Order?.Kind == OrderKind.Write) is not { } writer)
        {
            return;
        }

        if (HasMood(writer))
        {
            ChangeTrust(writer, isCensored ? -Rules.Newspaper.HeldEditorTrust : Rules.Newspaper.EditorTrust);
        }

        Publish(writer.Id, isCensored);
        writer.SetOrder(null);
    }

    /// <summary>No tempo livre, a folha nova vem antes de qualquer outro gosto.</summary>
    private Order? PlanReading(Person person)
    {
        if (Board is not { } board || _editions.LastOrDefault() is not { } last || person.ReadEdition >= last.Number)
        {
            return null;
        }

        return FrontOf(board.Position).Where(IsOpenGround).Cast<GridPosition?>().FirstOrDefault() is { } spot
            ? new Order(OrderKind.Pastime, spot, board.Id, Pastime: PastimeKind.Read) : null;
    }

    private bool ReadNews(Person person)
    {
        if (_editions.LastOrDefault() is not { } edition || Board is null)
        {
            return false;
        }

        if (++person.GatherProgress < Rules.Newspaper.ReadMinutes)
        {
            return true;
        }

        if (person.ReadEdition < edition.Number)
        {
            person.ReadEdition = edition.Number;
            var facts = edition.News.Select(FindFact).ToList();
            if (HasMood(person) && IsTrustKnown)
            {
                ChangeTrust(person, (facts.Exists(f => f?.Kind == ChronicleKind.PromiseKept) ? Rules.Newspaper.GoodNewsTrust : 0)
                    - (edition.LeaderShare is not null || facts.Exists(f => f is not null && IsBadNews(f)) ? Rules.Newspaper.BadNewsTrust : 0));
            }
        }

        return false;
    }

    /// <summary>Quem lidera também para diante do mural.</summary>
    private CommandResult ReadWithFounder(Building board)
    {
        if (_editions.Count == 0)
        {
            return CommandResult.NothingToRead;
        }

        if (FrontOf(board.Position).Where(c => c == Founder.Position || IsOpenGround(c)).Cast<GridPosition?>().FirstOrDefault() is not { } spot)
        {
            return CommandResult.Unreachable;
        }

        return GiveFounderOrder(new Order(OrderKind.Pastime, spot, board.Id, Pastime: PastimeKind.Read), spot, p => p == spot);
    }
}
