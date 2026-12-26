namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// Coletores passivos de diagnóstico da auditoria de progressão orgânica (branch diagnostics/decision-trace-60d).
/// Só observam: nenhum sink lê estado para decidir, reexecuta escolha ou altera caminho de execução.
/// Desligados por padrão; com <see cref="Enabled"/> falso, Emit é no-op e BeginScope não grava nada.
/// Não entram em save, snapshot nem serialização.
/// </summary>
public enum DecisionTraceKind
{
    /// <summary>Resultado de uma reavaliação de trabalho: meta escolhida (ou nenhuma) e tarefa resultante.</summary>
    Eligibility,

    /// <summary>Progresso consumido/zerado ao trocar de ordem (GatherProgress/StoringMinutes perdidos).</summary>
    Consumption,

    /// <summary>Ordem sobrescrita por mudança de tarefa, com o custo perdido capturado antes do SetOrder(null).</summary>
    Overwrite,
}

/// <summary>
/// Emissor conhecido do SetOrder que gerou o evento, capturado por escopo ambiente nos ramos de Decide
/// e no escopo de ReconsiderWork. Unknown = SetOrder fora desses escopos (não instrumentado de propósito:
/// espalhar hooks por dezenas de call sites contaminaria a produção por um campo de diagnóstico).
/// </summary>
public enum DecisionTraceOrigin
{
    Unknown,
    ReconsiderWork,
    Night,
    WarmUp,
    StoryTime,
    FreeTimeSwap,
    ChooseOrder,

    /// <summary>Execute retornou falso: inclui conclusão natural (progresso atingiu o limiar) e invalidez.
    /// Progresso zerado aqui NÃO é necessariamente perda — pode ser trabalho terminado sendo limpo.</summary>
    ExecuteEnded,
}

/// <summary>Um evento de diagnóstico. A/B são códigos dos enums do domínio, interpretados pelo harness.</summary>
public sealed record DecisionTraceEvent(
    long CorrelationId,
    DecisionTraceKind Kind,
    DecisionTraceOrigin Origin,
    long Minute,
    int PersonId,
    int A,
    int B,
    int LostGatherProgress,
    int LostStoringMinutes);

public static class DecisionTrace
{
    private static readonly List<DecisionTraceEvent> _events = [];
    private static long _nextCorrelationId;
    private static long _currentCorrelationId;
    private static DecisionTraceOrigin _currentOrigin;

    /// <summary>Interruptor do harness. Falso (padrão) = sinks no-op, comportamento idêntico ao da main.</summary>
    public static bool Enabled { get; set; }

    public static IReadOnlyList<DecisionTraceEvent> Events => _events;

    /// <summary>Minuto corrente da simulação, carimbado pelo Tick só para datar eventos.</summary>
    internal static long CurrentMinute { get; set; }

    /// <summary>Correlação vigente; zero fora de escopo. Limpa no finally do escopo, sem vazar entre iterações.</summary>
    public static long CurrentCorrelationId => _currentCorrelationId;

    /// <summary>Emissor vigente; Unknown fora de escopo. Restaurado no Dispose, sem vazar entre iterações.</summary>
    public static DecisionTraceOrigin CurrentOrigin => _currentOrigin;

    public static void Clear()
    {
        _events.Clear();
        _nextCorrelationId = 0;
        _currentCorrelationId = 0;
        _currentOrigin = DecisionTraceOrigin.Unknown;
    }

    /// <summary>Abre o escopo de uma decisão; eventos emitidos dentro dele compartilham o CorrelationId.</summary>
    public static IDisposable BeginScope() => new Scope();

    /// <summary>Marca o emissor dos SetOrder dentro do escopo, sem decidir nada; restaura o anterior ao sair.</summary>
    public static IDisposable OriginScope(DecisionTraceOrigin origin) => new Origin(origin);

    internal static void Emit(DecisionTraceKind kind, int personId, int a, int b, int lostGatherProgress, int lostStoringMinutes)
    {
        // Filtro dentro do sink: consumo sem perda não é evento. O call site chama sempre, sem if novo na produção.
        if (!Enabled || (kind == DecisionTraceKind.Consumption && lostGatherProgress == 0 && lostStoringMinutes == 0))
        {
            return;
        }

        _events.Add(new DecisionTraceEvent(
            _currentCorrelationId, kind, _currentOrigin, CurrentMinute, personId, a, b, lostGatherProgress, lostStoringMinutes));
    }

    private sealed class Scope : IDisposable
    {
        private readonly long _previous = _currentCorrelationId;
        private readonly DecisionTraceOrigin _previousOrigin = _currentOrigin;

        internal Scope()
        {
            _currentCorrelationId = ++_nextCorrelationId;
            _currentOrigin = DecisionTraceOrigin.ReconsiderWork;
        }

        public void Dispose()
        {
            _currentCorrelationId = _previous;
            _currentOrigin = _previousOrigin;
        }
    }

    private sealed class Origin : IDisposable
    {
        private readonly DecisionTraceOrigin _previous = _currentOrigin;

        internal Origin(DecisionTraceOrigin origin) => _currentOrigin = origin;

        public void Dispose() => _currentOrigin = _previous;
    }
}
