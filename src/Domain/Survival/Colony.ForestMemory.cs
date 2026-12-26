using System.Globalization;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public sealed partial class Colony
{
    private const int ForestWindowSamples = 7;
    private const int ForestTrendThresholdPermille = 100;
    private const int ForestFallowThresholdPermille = 500;
    private const int ForestFallowDays = 3;

    private readonly Dictionary<string, ForestRegionMemorySnapshot> _forestMemories = new(StringComparer.Ordinal);
    private IReadOnlyList<ForestRegionMembers>? _forestRegionCache;
    private IReadOnlyDictionary<ResourceNode, string>? _forestRegionIdByNode;

    /// <summary>Regiões calculadas dos ResourceNode; quantidade e capacidade não são armazenadas em paralelo.</summary>
    public IReadOnlyList<ForestRegionInfo> ForestRegions =>
        [.. GetForestRegionMembers().Select(DescribeForestRegion)];

    private IReadOnlyList<ForestRegionMembers> GetForestRegionMembers()
    {
        if (_forestRegionCache is not null)
        {
            return _forestRegionCache;
        }

        var remaining = _nodes.Where(n => n.Kind == NodeKind.Tree)
            .OrderBy(n => n.Position.Y).ThenBy(n => n.Position.X).ThenBy(n => n.Id).ToList();
        var regions = new List<ForestRegionMembers>();
        var regionIdByNode = new Dictionary<ResourceNode, string>();
        while (remaining.Count > 0)
        {
            var group = new List<ResourceNode> { remaining[0] };
            remaining.RemoveAt(0);
            for (var index = 0; index < group.Count; index++)
            {
                var adjacent = remaining.Where(node => node.Position.DistanceTo(group[index].Position) == 1).ToList();
                foreach (var node in adjacent)
                {
                    remaining.Remove(node);
                    group.Add(node);
                }
            }

            var ordered = group.OrderBy(n => n.Position.Y).ThenBy(n => n.Position.X).ThenBy(n => n.Id).ToArray();
            var id = string.Join(
                ';',
                ordered.Select(n => string.Create(
                    CultureInfo.InvariantCulture, $"{n.Position.X},{n.Position.Y}")));
            regions.Add(new ForestRegionMembers(id, ordered));
            foreach (var node in ordered)
            {
                regionIdByNode.Add(node, id);
            }
        }

        _forestRegionIdByNode = regionIdByNode;
        return _forestRegionCache = regions.OrderBy(region => region.Id, StringComparer.Ordinal).ToArray();
    }

    private ForestRegionInfo DescribeForestRegion(ForestRegionMembers region)
    {
        var available = region.Nodes.Sum(node => node.Amount);
        var capacity = region.Nodes.Sum(node => Rules.Nodes[node.Kind].Capacity);
        var biomass = capacity > 0 ? (int?)((available * 1000L + capacity / 2) / capacity) : null;
        var memory = _forestMemories.GetValueOrDefault(region.Id);
        var latest = memory?.Measurements.LastOrDefault();
        var trend = memory is { Measurements.Count: ForestWindowSamples }
            && latest is not null
            && latest.Minute <= Time.TotalMinutes
            && Time.TotalMinutes - latest.Minute <= GameTime.MinutesPerDay
                ? memory.Trend
                : ForestTrend.Unknown;
        long? fallowUntil = memory?.FallowUntilMinute is { } until && until > Time.TotalMinutes ? until : null;
        return new ForestRegionInfo(
            region.Id,
            [.. region.Nodes.Select(node => node.Id)],
            available,
            capacity,
            biomass,
            trend,
            memory?.Measurements.Count ?? 0,
            fallowUntil > Time.TotalMinutes,
            fallowUntil);
    }

    private bool IsForestFallow(ResourceNode node)
    {
        if (node.Kind != NodeKind.Tree)
        {
            return false;
        }

        _ = GetForestRegionMembers();
        return _forestRegionIdByNode!.TryGetValue(node, out var regionId)
            && _forestMemories.TryGetValue(regionId, out var memory)
            && memory.FallowUntilMinute > Time.TotalMinutes;
    }

    private void UpdateForestMemory()
    {
        foreach (var (regionId, memory) in _forestMemories.ToArray())
        {
            if (memory.FallowUntilMinute is { } until && until <= Time.TotalMinutes)
            {
                _forestMemories[regionId] = memory with { FallowUntilMinute = null };
            }
        }

        if (Time.TotalMinutes == 0 || Time.TotalMinutes % GameTime.MinutesPerDay != 0)
        {
            return;
        }

        var regions = GetForestRegionMembers();
        var currentIds = regions.Select(region => region.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var stale in _forestMemories.Keys.Where(id => !currentIds.Contains(id)).ToArray())
        {
            _forestMemories.Remove(stale);
        }

        foreach (var region in regions)
        {
            var info = DescribeForestRegion(region);
            var old = _forestMemories.GetValueOrDefault(region.Id);
            if (info.BiomassPermille is not { } biomass)
            {
                _forestMemories[region.Id] = new ForestRegionMemorySnapshot(
                    region.Id, [], ForestTrend.Unknown, old?.FallowUntilMinute);
                continue;
            }

            var measurements = (old?.Measurements ?? [])
                .Where(sample => sample.Minute >= Time.TotalMinutes - ((ForestWindowSamples - 1L) * GameTime.MinutesPerDay))
                .Append(new ForestMeasurement(Time.TotalMinutes, biomass))
                .TakeLast(ForestWindowSamples)
                .ToArray();
            var trend = TrendOf(measurements);
            var fallowUntil = old?.FallowUntilMinute;
            if (fallowUntil <= Time.TotalMinutes)
            {
                fallowUntil = null;
            }

            if (fallowUntil is null && trend == ForestTrend.Declining
                && info.BiomassPermille is <= ForestFallowThresholdPermille)
            {
                fallowUntil = Time.TotalMinutes + (ForestFallowDays * (long)GameTime.MinutesPerDay);
            }

            _forestMemories[region.Id] = new ForestRegionMemorySnapshot(region.Id, measurements, trend, fallowUntil);
        }
    }

    private static ForestTrend TrendOf(IReadOnlyList<ForestMeasurement> measurements)
    {
        if (measurements.Count != ForestWindowSamples
            || measurements.Zip(measurements.Skip(1)).Any(pair => pair.Second.Minute - pair.First.Minute != GameTime.MinutesPerDay))
        {
            return ForestTrend.Unknown;
        }

        var difference = measurements[^1].BiomassPermille - measurements[0].BiomassPermille;
        return difference <= -ForestTrendThresholdPermille ? ForestTrend.Declining
            : difference >= ForestTrendThresholdPermille ? ForestTrend.Recovering
            : ForestTrend.Stable;
    }

    private sealed record ForestRegionMembers(string Id, IReadOnlyList<ResourceNode> Nodes);
}
