using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Quanto resta de uma mata, em faixas sobre a disponibilidade derivada das árvores.</summary>
public enum ForestSeverity
{
    Normal,
    Attention,
    Severe,
    Critical,
}

/// <summary>Para onde a mata foi na última janela fechada. Antes da primeira, ainda não se sabe.</summary>
public enum ForestTrend
{
    Unknown,
    Falling,
    Stable,
    Recovering,
}

/// <summary>O que o jogador pode fazer diante da pressão sobre uma mata, quando a condição existe.</summary>
public enum ForestAlternative
{
    /// <summary>Deixar esta mata em pousio.</summary>
    Fallow,

    /// <summary>Coletar na outra mata, que tem mais madeira em pé.</summary>
    OtherForest,

    /// <summary>Plantar mudas nos tocos desta mata.</summary>
    PlantSeedlings,

    /// <summary>Baixar a prioridade da madeira.</summary>
    ReduceWoodGoal,

    /// <summary>Aguardar a recuperação das árvores.</summary>
    WaitRecovery,
}

/// <summary>
/// Leitura de uma mata, derivada das árvores que a formam. Não guarda estoque: a madeira continua
/// morando só nos <see cref="ResourceNode"/>.
/// </summary>
public sealed record ForestDiagnosis(
    GridPosition Anchor,
    int TreeCount,
    int AvailabilityPercent,
    ForestSeverity Severity,
    ForestTrend Trend,
    bool IsFallow,
    IReadOnlyList<ForestAlternative> Alternatives);

/// <summary>
/// A mata que lembra: agrupamentos de árvores derivados dos nós, contadores de extração e
/// regeneração por janela, pousio que redireciona a coleta automática e diagnóstico legível.
/// A regeneração das árvores não muda; só a leitura e a escolha da fonte.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Estado de uma mata. Só contadores e pousio: nenhum campo de estoque.</summary>
    private sealed class ForestRegion
    {
        public required GridPosition Anchor { get; init; }

        public required List<ResourceNode> Trees { get; init; }

        public int ExtractedInWindow { get; set; }

        public int RegeneratedInWindow { get; set; }

        public long WindowStartMinute { get; set; }

        public ForestTrend Trend { get; set; } = ForestTrend.Unknown;

        public bool IsFallow { get; set; }

        public int FallowStartPercent { get; set; }

        public bool IsDegraded { get; set; }
    }

    private readonly List<ForestRegion> _forests = [];

    /// <summary>A mata de cada árvore, pelo número do nó: a escolha de trabalho pergunta isso o tempo todo.</summary>
    private readonly Dictionary<int, ForestRegion> _forestByTree = [];

    /// <summary>Diagnóstico de todas as matas, na ordem determinística das âncoras.</summary>
    public IReadOnlyList<ForestDiagnosis> Forests
    {
        get
        {
            EnsureForests();
            return [.. _forests.Select(Diagnose)];
        }
    }

    /// <summary>Diagnóstico da mata a que uma árvore pertence; nulo se o nó não é árvore.</summary>
    public ForestDiagnosis? ForestOf(ResourceNode node) =>
        RegionOf(node) is { } region ? Diagnose(region) : null;

    /// <summary>
    /// Decreta ou encerra o pousio de uma mata, pela âncora. A coleta automática passa a ignorar
    /// as árvores dela; a ordem direta do fundador continua valendo em qualquer árvore.
    /// </summary>
    public CommandResult SetForestFallow(GridPosition anchor, bool fallow)
    {
        EnsureForests();
        if (_forests.Find(f => f.Anchor == anchor) is not { } region)
        {
            return CommandResult.InvalidTarget;
        }

        if (region.IsFallow == fallow)
        {
            return CommandResult.NothingToDo;
        }

        region.IsFallow = fallow;
        if (fallow)
        {
            region.FallowStartPercent = AvailabilityPercent(region);
            WriteForestFact(ChronicleKind.ForestFallow, region);
        }
        else if (AvailabilityPercent(region) > region.FallowStartPercent)
        {
            WriteForestFact(ChronicleKind.ForestRecovered, region);
        }

        return CommandResult.Ok;
    }

    /// <summary>
    /// Deriva os agrupamentos das árvores existentes, uma vez por partida. A âncora é a menor
    /// posição do agrupamento e não muda durante a partida: na v1 nenhum nó nasce ou some do mapa.
    /// Se um dia agrupamentos se conectarem, a reconciliação preserva a identidade da âncora
    /// original e registra a fusão, nunca troca a identidade em silêncio.
    /// </summary>
    private void BuildForests()
    {
        _forests.Clear();
        _forestByTree.Clear();
        var trees = _nodes.Where(n => n.Kind == NodeKind.Tree)
            .OrderBy(n => n.Position.Y).ThenBy(n => n.Position.X).ToList();
        var byPosition = trees.ToDictionary(n => n.Position);
        var seen = new HashSet<GridPosition>();
        foreach (var tree in trees)
        {
            if (!seen.Add(tree.Position))
            {
                continue;
            }

            var group = new List<ResourceNode>();
            var queue = new Queue<ResourceNode>([tree]);
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                group.Add(node);
                foreach (var neighbor in Neighbors(node.Position))
                {
                    if (byPosition.TryGetValue(neighbor, out var next) && seen.Add(neighbor))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            var region = new ForestRegion
            {
                Anchor = group.MinBy(n => (n.Position.Y, n.Position.X))!.Position,
                Trees = group,
                WindowStartMinute = WindowStartOf(Time.TotalMinutes),
            };
            region.IsDegraded = SeverityOf(region) is ForestSeverity.Severe or ForestSeverity.Critical;
            _forests.Add(region);
            group.ForEach(n => _forestByTree[n.Id] = region);
        }

        _forests.Sort((a, b) => (a.Anchor.Y, a.Anchor.X).CompareTo((b.Anchor.Y, b.Anchor.X)));
    }

    private static IEnumerable<GridPosition> Neighbors(GridPosition position) =>
    [
        position with { X = position.X - 1 },
        position with { X = position.X + 1 },
        position with { Y = position.Y - 1 },
        position with { Y = position.Y + 1 },
    ];

    private void EnsureForests()
    {
        if (_forests.Count == 0 && _nodes.Exists(n => n.Kind == NodeKind.Tree))
        {
            BuildForests();
        }
    }

    private ForestRegion? RegionOf(ResourceNode node)
    {
        if (node.Kind != NodeKind.Tree)
        {
            return null;
        }

        EnsureForests();
        return _forestByTree.GetValueOrDefault(node.Id);
    }

    private bool IsInFallow(ResourceNode node) => RegionOf(node)?.IsFallow == true;

    /// <summary>
    /// A regra única do pousio: nenhum caminho automático escolhe nem continua coletando uma
    /// árvore de mata em descanso — coleta do grupo, ordem já em andamento, madeira para a
    /// própria barraca, emprego em negócio e coleta para venda passam todos por aqui. A única
    /// exceção é a ordem direta do fundador (<see cref="CuttingStep.Asked"/>), que não consulta
    /// esta regra.
    /// </summary>
    private bool CanGatherAutomatically(ResourceNode node) => !IsInFallow(node);

    /// <summary>Conta uma unidade retirada da árvore, no ponto em que ela sai do nó.</summary>
    private void CountForestExtraction(ResourceNode node)
    {
        if (RegionOf(node) is { } region)
        {
            region.ExtractedInWindow++;
        }
    }

    /// <summary>Conta uma unidade que a árvore repôs, no ponto em que ela volta ao nó.</summary>
    private void CountForestRegrowth(ResourceNode node)
    {
        if (RegionOf(node) is { } region)
        {
            region.RegeneratedInWindow++;
        }
    }

    private long WindowMinutes => (long)Rules.Forest.WindowDays * GameTime.MinutesPerDay;

    private long WindowStartOf(long minute) => minute / WindowMinutes * WindowMinutes;

    /// <summary>Fecha janelas vencidas e registra degradação e recuperação quando elas acontecem.</summary>
    private void UpdateForest()
    {
        EnsureForests();
        foreach (var region in _forests)
        {
            while (Time.TotalMinutes >= region.WindowStartMinute + WindowMinutes)
            {
                region.Trend = region.ExtractedInWindow > region.RegeneratedInWindow ? ForestTrend.Falling
                    : region.RegeneratedInWindow > region.ExtractedInWindow ? ForestTrend.Recovering
                    : ForestTrend.Stable;
                region.ExtractedInWindow = 0;
                region.RegeneratedInWindow = 0;
                region.WindowStartMinute += WindowMinutes;
            }

            var severity = SeverityOf(region);
            if (!region.IsDegraded && severity is ForestSeverity.Severe or ForestSeverity.Critical)
            {
                region.IsDegraded = true;
                WriteForestFact(ChronicleKind.ForestDegraded, region);
            }
            else if (region.IsDegraded && severity == ForestSeverity.Normal)
            {
                region.IsDegraded = false;
                WriteForestFact(ChronicleKind.ForestRecovered, region);
            }
        }
    }

    /// <summary>Disponibilidade derivada: madeira em pé sobre a capacidade das árvores da mata.</summary>
    private int AvailabilityPercent(ForestRegion region)
    {
        var capacity = region.Trees.Count * Rules.Nodes[NodeKind.Tree].Capacity;
        return capacity == 0 ? 100 : 100 * region.Trees.Sum(n => n.Amount) / capacity;
    }

    /// <summary>
    /// Convenção dos limiares: atenção abaixo de 60%, severa abaixo de 40%, crítica abaixo de
    /// 20%. Nos pontos exatos vale a faixa superior — 60% é Normal, 40% é Atenção, 20% é Severa.
    /// </summary>
    private ForestSeverity SeverityOf(ForestRegion region)
    {
        var percent = AvailabilityPercent(region);
        return percent < Rules.Forest.CriticalBelowPercent ? ForestSeverity.Critical
            : percent < Rules.Forest.SevereBelowPercent ? ForestSeverity.Severe
            : percent < Rules.Forest.AttentionBelowPercent ? ForestSeverity.Attention
            : ForestSeverity.Normal;
    }

    private ForestDiagnosis Diagnose(ForestRegion region)
    {
        var alternatives = new List<ForestAlternative>();
        if (!region.IsFallow)
        {
            alternatives.Add(ForestAlternative.Fallow);
        }

        if (_forests.Exists(other => other != region && !other.IsFallow
            && AvailabilityPercent(other) > AvailabilityPercent(region)))
        {
            alternatives.Add(ForestAlternative.OtherForest);
        }

        if (region.Trees.Exists(n => n is { Amount: 0, IsPlanted: false }))
        {
            alternatives.Add(ForestAlternative.PlantSeedlings);
        }

        if (_priorities.TryGetValue(Goal.Wood, out var level) && level != PriorityLevel.Stopped)
        {
            alternatives.Add(ForestAlternative.ReduceWoodGoal);
        }

        alternatives.Add(ForestAlternative.WaitRecovery);
        return new ForestDiagnosis(
            region.Anchor, region.Trees.Count, AvailabilityPercent(region), SeverityOf(region),
            region.Trend, region.IsFallow, alternatives);
    }

    /// <summary>Avisos da mata: só severa ou crítica e em declínio. Degradada se recuperando não avisa.</summary>
    private IEnumerable<Alert> ForestWarnings()
    {
        EnsureForests();
        return _forests
            .Where(region => SeverityOf(region) is ForestSeverity.Severe or ForestSeverity.Critical
                && region.Trend == ForestTrend.Falling)
            .Select(region => new Alert(
                AlertKind.ForestDegrading, Resource: ResourceKind.Wood,
                Amount: AvailabilityPercent(region), Place: region.Anchor));
    }

    private void WriteForestFact(ChronicleKind kind, ForestRegion region) =>
        _chronicle.Add(new ChronicleEntry(_chronicle.Count + 1, kind, Time.TotalMinutes, Place: region.Anchor));

    /// <summary>Estado das matas para o save: contadores, janela e pousio. Nenhum estoque.</summary>
    private IReadOnlyList<ForestSnapshot> SaveForests()
    {
        EnsureForests();
        return
        [
            .. _forests.Select(region => new ForestSnapshot(
                region.Anchor, region.ExtractedInWindow, region.RegeneratedInWindow,
                region.WindowStartMinute, region.Trend, region.IsFallow,
                region.FallowStartPercent, region.IsDegraded)),
        ];
    }

    /// <summary>
    /// Restaura o estado das matas sobre os agrupamentos derivados dos nós. Save antigo, sem o
    /// campo, entra com tendência desconhecida, sem pousio e sem fato retroativo.
    /// </summary>
    private void LoadForests(IReadOnlyList<ForestSnapshot>? saved)
    {
        BuildForests();
        foreach (var state in saved ?? [])
        {
            if (_forests.Find(f => f.Anchor == state.Anchor) is not { } region)
            {
                continue;
            }

            region.ExtractedInWindow = state.ExtractedInWindow;
            region.RegeneratedInWindow = state.RegeneratedInWindow;
            region.WindowStartMinute = state.WindowStartMinute;
            region.Trend = state.Trend;
            region.IsFallow = state.IsFallow;
            region.FallowStartPercent = state.FallowStartPercent;
            region.IsDegraded = state.IsDegraded;
        }
    }
}
