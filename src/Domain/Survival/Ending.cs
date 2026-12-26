namespace NovosHorizontes.Domain.Survival;

/// <summary>O que a última página da Crônica conta, tirado só do que aconteceu na partida.</summary>
/// <param name="Founders">Quem desembarcou no primeiro dia.</param>
/// <param name="Joined">Quem chegou depois e ficou.</param>
/// <param name="Left">Quem foi embora por vontade própria.</param>
/// <param name="Lost">Quem morreu antes do último, na ordem.</param>
/// <param name="Last">A morte de quem ficou por último; nula só em uma partida sem esse registro.</param>
/// <param name="Rescued">As crianças que o barco levou no fim.</param>
/// <param name="Built">Tudo o que ficou pronto, inclusive o que já não existe.</param>
/// <param name="Standing">O que continua de pé.</param>
/// <param name="Winters">Invernos atravessados até o fim.</param>
public sealed record Ending(
    int Days, int Winters, IReadOnlyList<int> Founders, IReadOnlyList<int> Joined, IReadOnlyList<int> Born, IReadOnlyList<int> Left,
    IReadOnlyList<int> Lost, ChronicleEntry? Last, IReadOnlyList<int> Rescued, IReadOnlyList<BuildingKind> Built, IReadOnlyList<BuildingKind> Standing)
{
    public static Ending Of(Colony colony)
    {
        var facts = colony.Chronicle;
        var joined = People(ChronicleKind.Joined);
        var born = People(ChronicleKind.Born);
        var gone = facts.Where(e => e is { Kind: ChronicleKind.Left, PersonId: not null }).ToList();
        var rescued = gone.Where(e => IsRescue(colony, e)).Select(e => e.PersonId!.Value).ToList();
        var left = gone.Select(e => e.PersonId!.Value).Distinct()
            .Where(id => !rescued.Contains(id) && colony.FindPerson(id)?.DepartedAt is not null).ToList();
        var deaths = facts.Where(e => e is { Kind: ChronicleKind.Died, PersonId: not null }).ToList();

        // Quem só veio de visita e partiu não morou aqui.
        var founders = colony.People.Concat(colony.Departed.Where(p => left.Contains(p.Id) || rescued.Contains(p.Id)))
            .Select(p => p.Id).Where(id => !joined.Contains(id) && !born.Contains(id)).Order().ToList();
        return new Ending(
            colony.Time.Day, Story.WholeYears(colony), founders, joined, born, left,
            [.. deaths.SkipLast(1).Select(e => e.PersonId!.Value)], deaths.LastOrDefault(), rescued,
            [.. colony.BuildingRecords.Select(r => r.Kind)],
            [.. colony.Buildings.Where(b => b.IsComplete && b.Kind != BuildingKind.Torch).Select(b => b.Kind)]);

        List<int> People(ChronicleKind kind) =>
            [.. facts.Where(e => e.Kind == kind && e.PersonId is not null).Select(e => e.PersonId!.Value).Distinct()];
    }

    /// <summary>Se esta partida de barco é a das crianças que restaram, no instante do fim.</summary>
    public static bool IsRescue(Colony colony, ChronicleEntry entry) =>
        entry.Kind == ChronicleKind.Left && colony.IsOver && entry.Minute == colony.Time.TotalMinutes;
}
