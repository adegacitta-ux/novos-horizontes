namespace NovosHorizontes.Domain.Survival;

/// <summary>O que a partida guarda para a cidade nascer sobre a primeira hora: o começo, as construções e cada ano.</summary>
public sealed partial class Colony
{
    /// <summary>A esta hora, todos os que têm casa já estão nela ou a caminho.</summary>
    private const int DwellingHour = 23;

    private readonly List<BuildingRecord> _records = [];
    private readonly List<YearMark> _yearMarks = [];

    public Beginnings Beginnings { get; private set; } = new();

    /// <summary>As construções que já ficaram prontas, da mais antiga à mais nova, inclusive as que não existem mais.</summary>
    public IReadOnlyList<BuildingRecord> BuildingRecords => _records;

    public IReadOnlyList<YearMark> YearMarks => _yearMarks;

    public BuildingRecord? RecordOf(int buildingId) => _records.Find(r => r.Id == buildingId);

    private void RecordBuilt(Building building)
    {
        if (building.Kind != BuildingKind.Torch)
        {
            _records.Add(new BuildingRecord(building.Id, building.Kind, building.Position, Time.TotalMinutes, [.. building.Builders], [], ProposedBy: building.ProposedBy));
        }
    }

    private void RecordRaised(Building home)
    {
        if (_records.FindIndex(r => r.Id == home.Id) is >= 0 and var index)
        {
            _records[index] = _records[index] with { Steps = [.. _records[index].Steps ?? [], new HomeStep(home.Stage, Time.TotalMinutes, [.. home.Builders])] };
        }
    }

    private void RecordGone(Building building)
    {
        if (_records.FindIndex(r => r.Id == building.Id) is >= 0 and var index)
        {
            _records[index] = _records[index] with { GoneAt = Time.TotalMinutes };
        }
    }

    private void UpdateRemembrance()
    {
        if (Time.Minute != 0)
        {
            return;
        }

        if (Time.Hour == DwellingHour)
        {
            foreach (var person in _people.Where(p => p.IsAlive))
            {
                if (TentOf(person) is { IsComplete: true } home && _records.FindIndex(r => r.Id == home.Id) is >= 0 and var index
                    && !_records[index].Dwellers.Contains(person.Id))
                {
                    _records[index] = _records[index] with { Dwellers = [.. _records[index].Dwellers, person.Id] };
                }
            }
        }

        if (Time.Hour == 0 && Time.Day > 1 && (Time.Day - 1) % Rules.DaysPerYear == 0)
        {
            _yearMarks.Add(new YearMark(Rules.YearOf(Time.Day) - 1, LivingCount, CutForestPercent));
        }
    }

    /// <summary>Partidas anteriores a este registro: o que está de pé entra sem data nem autor, porque ninguém anotou.</summary>
    private void LoadRemembrance(ColonySnapshot snapshot)
    {
        Beginnings = snapshot.Beginnings ?? new Beginnings();
        _yearMarks.AddRange(snapshot.YearMarks);
        _records.AddRange(snapshot.BuildingRecords ?? []);
        _records.AddRange(_buildings
            .Where(b => b.IsComplete && b.Kind != BuildingKind.Torch && RecordOf(b.Id) is null)
            .Select(b => new BuildingRecord(b.Id, b.Kind, b.Position, null, [], []))
            .ToList());
    }
}
