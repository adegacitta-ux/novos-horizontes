namespace NovosHorizontes.Domain.Survival;

public enum ForestTrend
{
    Unknown,
    Declining,
    Stable,
    Recovering,
}

public sealed record ForestMeasurement(long Minute, int BiomassPermille);

/// <summary>Memória mínima da região; a mata e sua quantidade continuam nos ResourceNode.</summary>
public sealed record ForestRegionMemorySnapshot(
    string RegionId,
    IReadOnlyList<ForestMeasurement> Measurements,
    ForestTrend Trend,
    long? FallowUntilMinute);

/// <summary>Visão derivada dos nós de árvore e da memória temporal da região.</summary>
public sealed record ForestRegionInfo(
    string Id,
    IReadOnlyList<int> NodeIds,
    int AvailableWood,
    int Capacity,
    int? BiomassPermille,
    ForestTrend Trend,
    int SampleCount,
    bool IsFallow,
    long? FallowUntilMinute);
