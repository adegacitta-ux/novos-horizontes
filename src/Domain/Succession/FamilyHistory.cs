namespace NovosHorizontes.Domain.Succession;

/// <summary>O que se guarda para sempre de uma pessoa, mesmo depois que ela morre ou parte.</summary>
/// <param name="ParentIds">Vazio para quem chegou de fora.</param>
public sealed record LifeRecord(int PersonId, string Name, int BirthDay, IReadOnlyList<int> ParentIds, int? DeathDay = null);

public sealed record UnionRecord(int FirstId, int SecondId, int Day);

/// <summary>Um período de liderança; <paramref name="ToDay"/> é nulo para quem lidera hoje.</summary>
/// <param name="How">Como assumiu; nulo para o fundador.</param>
public sealed record LeadershipTerm(int PersonId, SuccessionKind? How, int FromDay, int? ToDay = null);

/// <summary>
/// Memória das famílias: nascimentos, uniões, mortes e quem governou. Guarda só fatos, com dia e identificadores, sem
/// texto pronto e sem limite de tamanho; a crônica escreve as frases. O que cada líder fez sai das decisões da partida
/// tomadas no período dele.
/// </summary>
public sealed record FamilyHistory
{
    public IReadOnlyList<LifeRecord> Lives { get; init; } = [];

    public IReadOnlyList<UnionRecord> Unions { get; init; } = [];

    public IReadOnlyList<LeadershipTerm> Terms { get; init; } = [];

    public LeadershipTerm? CurrentTerm => Terms.Count > 0 && Terms[^1].ToDay is null ? Terms[^1] : null;

    public LifeRecord? Find(int personId) => Lives.FirstOrDefault(l => l.PersonId == personId);

    public FamilyHistory WithPerson(int personId, string name, int birthDay, params int[] parentIds) =>
        Find(personId) is not null
            ? throw new InvalidOperationException($"A pessoa {personId} já está na história.")
            : this with { Lives = [.. Lives, new LifeRecord(personId, name, birthDay, parentIds)] };

    public FamilyHistory WithUnion(int firstId, int secondId, int day) =>
        this with { Unions = [.. Unions, new UnionRecord(firstId, secondId, day)] };

    public FamilyHistory WithDeath(int personId, int day) =>
        this with { Lives = [.. Lives.Select(l => l.PersonId == personId ? l with { DeathDay = day } : l)] };

    /// <summary>Encerra o período de quem liderava e abre o do sucessor.</summary>
    public FamilyHistory WithLeader(int personId, SuccessionKind? how, int day) => this with
    {
        Terms = [.. Terms.Select(t => t.ToDay is null ? t with { ToDay = day } : t), new LeadershipTerm(personId, how, day)],
    };

    /// <summary>Os filhos, do mais velho ao mais novo, vivos ou não.</summary>
    public IReadOnlyList<LifeRecord> ChildrenOf(int personId) =>
        [.. Lives.Where(l => l.ParentIds.Contains(personId)).OrderBy(l => l.BirthDay).ThenBy(l => l.PersonId)];

    /// <summary>Se <paramref name="personId"/> é filho, neto ou descendente mais distante.</summary>
    public bool IsDescendant(int personId, int ancestorId)
    {
        var parents = Find(personId)?.ParentIds ?? [];
        return parents.Any(p => p == ancestorId || IsDescendant(p, ancestorId));
    }

    /// <summary>
    /// Parentesco com quem lidera, para o <see cref="SuccessionPlan"/>. O fundador e seus descendentes continuam sendo a
    /// família mesmo quando alguém de fora está no comando.
    /// </summary>
    public Kinship KinshipOf(int personId, int leaderId)
    {
        if (Find(personId)?.ParentIds.Contains(leaderId) == true)
        {
            return Kinship.Child;
        }

        return IsDescendant(personId, leaderId) || (Terms.Count > 0 && IsDescendant(personId, Terms[0].PersonId))
            ? Kinship.Relative
            : Kinship.Unrelated;
    }
}
