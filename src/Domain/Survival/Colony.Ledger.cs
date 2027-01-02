namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// De onde veio e para onde foi: as mudanças ordinárias no estoque coletivo passam por aqui e ficam anotadas por dia.
/// A distribuição inicial de comida e água para os pertences individuais, antes do início da partida, não é consumo
/// do estoque coletivo e fica fora do ledger. É destas contas que saem as trocas e os negócios. Também cuida do que
/// o jogador manda guardar para uma obra.
/// </summary>
public sealed partial class Colony
{
    private const int LedgerHour = 8;

    private readonly Dictionary<(int Day, ResourceKind Resource, StockFlow Flow), int> _ledger = [];

    /// <summary>O dia da primeira anotação; em saves antigos, aquele em que a partida foi aberta.</summary>
    private int _ledgerSince = 1;
    private bool _areSavingsReported;

    /// <summary>Se o jogador já vê as contas do estoque. Elas são feitas desde o começo.</summary>
    public bool IsLedgerKnown => IsSettlement
        && Time.TotalMinutes >= ((Rules.Ledger.StartDay - 1L) * GameTime.MinutesPerDay) + (LedgerHour * 60);

    /// <summary>A obra para a qual o grupo junta material.</summary>
    public BuildingKind? SavingFor { get; private set; }

    public static bool IsIncome(StockFlow flow) => flow < StockFlow.Consumed;

    /// <summary>Quanto passou por cada caminho nos últimos dias, contando o de hoje, do maior ao menor.</summary>
    public IReadOnlyList<(StockFlow Flow, int Amount)> FlowsOf(ResourceKind resource, int days) =>
    [
        .. _ledger.Where(e => e.Key.Resource == resource && e.Key.Day > Time.Day - days)
            .GroupBy(e => e.Key.Flow)
            .Select(g => (Flow: g.Key, Amount: g.Sum(e => e.Value)))
            .OrderByDescending(f => f.Amount).ThenBy(f => f.Flow),
    ];

    public StockBalance BalanceOn(ResourceKind resource, int day) => Sum(resource, day, day);

    /// <summary>Se o dia foi anotado do começo ao fim.</summary>
    public bool IsWholeDay(int day) => day > _ledgerSince && day < Time.Day;

    /// <summary>Quantos dias completos entram nas médias; zero enquanto não há nenhum.</summary>
    public int AveragedDays => Math.Clamp(Time.Day - 1 - _ledgerSince, 0, Rules.Ledger.AverageDays);

    /// <summary>O que entrou e saiu nos dias completos das médias.</summary>
    public StockBalance RecentBalance(ResourceKind resource) => Sum(resource, Time.Day - AveragedDays, Time.Day - 1);

    /// <summary>Em quantos dias o estoque acaba nesse ritmo; nulo se ele não está diminuindo.</summary>
    public int? DaysUntilEmpty(ResourceKind resource) =>
        AveragedDays > 0 && RecentBalance(resource).Net is < 0 and var net ? _stock[resource] * AveragedDays / -net : null;

    /// <summary>O gasto que mais pesa fora comer e beber, com a parte dele no total, se for grande.</summary>
    public (StockFlow Flow, int Percent)? NotableSpending(ResourceKind resource)
    {
        var spending = FlowsOf(resource, Rules.Ledger.AverageDays).Where(f => !IsIncome(f.Flow)).ToList();
        var total = spending.Sum(f => f.Amount);
        return spending.Where(f => f.Flow != StockFlow.Consumed).Select(f => ((StockFlow, int)?)(f.Flow, 100 * f.Amount / total))
            .FirstOrDefault(f => f!.Value.Item2 >= Rules.Ledger.NotablePercent);
    }

    /// <summary>Quanto do recurso está separado para a obra.</summary>
    public int ReservedOf(ResourceKind resource) => SavingFor is not { } kind ? 0 : resource switch
    {
        ResourceKind.Wood => Rules.Buildings[kind].WoodCost,
        ResourceKind.Stone => Rules.Buildings[kind].StoneCost,
        _ => 0,
    };

    /// <summary>Se o que foi guardado já paga a obra.</summary>
    public bool AreSavingsReady => SavingFor is not null
        && _stock[ResourceKind.Wood] >= ReservedOf(ResourceKind.Wood) && _stock[ResourceKind.Stone] >= ReservedOf(ResourceKind.Stone);

    public CommandResult CanSaveFor(BuildingKind kind) =>
        IsOver ? CommandResult.GameOver
        : !IsLedgerKnown || !IsAvailable(kind) ? CommandResult.NotAvailableYet
        : HasReachedLimit(kind) ? CommandResult.AlreadyBuilt
        : CommandResult.Ok;

    /// <summary>Junta material para uma obra: o grupo busca mais e deixa de gastar com enfeites e calçamento. Nulo cancela.</summary>
    public CommandResult SaveFor(BuildingKind? kind)
    {
        var result = kind is { } wanted ? CanSaveFor(wanted) : CommandResult.Ok;
        if (result == CommandResult.Ok)
        {
            (SavingFor, _areSavingsReported) = (kind, false);
        }

        return result;
    }

    private void UpdateLedger()
    {
        if (Time.TotalMinutes % GameTime.MinutesPerDay == 0)
        {
            foreach (var old in _ledger.Keys.Where(k => k.Day <= Time.Day - Rules.Ledger.KeepDays).ToList())
            {
                _ledger.Remove(old);
            }
        }

        if (IsSettlement && Time.Day == Rules.Ledger.StartDay && Time.Hour == LedgerHour && Time.Minute == 0)
        {
            Report(new GameEvent(EventKind.LedgerLearned, Time.TotalMinutes));
        }

        if (AreSavingsReady && !_areSavingsReported && Proposal is not { State: ProposalState.Underway })
        {
            _areSavingsReported = true;
            Report(new GameEvent(EventKind.SavingsReady, Time.TotalMinutes, Building: SavingFor));
        }
    }

    private StockBalance Sum(ResourceKind resource, int from, int to)
    {
        var entries = _ledger.Where(e => e.Key.Resource == resource && e.Key.Day >= from && e.Key.Day <= to).ToList();
        return new StockBalance(entries.Where(e => IsIncome(e.Key.Flow)).Sum(e => e.Value), entries.Where(e => !IsIncome(e.Key.Flow)).Sum(e => e.Value));
    }

    /// <summary>Guarda o que couber e devolve quanto coube.</summary>
    private int AddToStock(ResourceKind resource, int amount, StockFlow flow)
    {
        var added = Math.Clamp(StorageCapacity - _stock[resource], 0, amount);
        _stock[resource] += added;
        Note(resource, flow, added);
        return added;
    }

    /// <summary>Tira do estoque; quem chama já conferiu que há o bastante.</summary>
    private void TakeFromStock(ResourceKind resource, int amount, StockFlow flow)
    {
        _stock[resource] -= amount;
        Note(resource, flow, amount);
    }

    private void Note(ResourceKind resource, StockFlow flow, int amount)
    {
        if (amount > 0)
        {
            var key = (Time.Day, resource, flow);
            _ledger[key] = _ledger.GetValueOrDefault(key) + amount;
        }
    }

    private static StockFlow FlowFor(FoodSource? source) => source switch
    {
        FoodSource.Fish => StockFlow.Fished,
        FoodSource.Meat => StockFlow.Butchered,
        FoodSource.Eggs => StockFlow.Eggs,
        FoodSource.Crop => StockFlow.Harvested,
        _ => StockFlow.Gathered,
    };
}
