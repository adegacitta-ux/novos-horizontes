namespace NovosHorizontes.Domain.Survival;

/// <summary>Estado explícito de uma cobertura temporária de coleta.</summary>
public enum WorkCoverageStatus
{
    Active,
    Completed,
    Aborted,
    Cancelled,
}

/// <summary>
/// Registra quem teve uma coleta urgente coberta, quem assumiu e qual unidade estava em andamento.
/// Os identificadores são usados em vez de nomes: o modelo não introduz pessoas nem altera o cânone.
/// </summary>
public sealed record WorkCoverage(
    int OriginalPersonId,
    int SubstitutePersonId,
    Assignment Assignment,
    int NodeId,
    NeedKind Cause,
    long StartedAt,
    WorkCoverageStatus Status = WorkCoverageStatus.Active,
    long? EndedAt = null);
