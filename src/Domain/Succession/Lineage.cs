namespace NovosHorizontes.Domain.Succession;

/// <summary>Um período de liderança; <paramref name="ToDay"/> é nulo para quem lidera hoje.</summary>
/// <param name="How">Como assumiu; nulo para o fundador.</param>
public sealed record LeadershipTerm(int PersonId, SuccessionKind? How, int FromDay, int? ToDay = null);

/// <summary>Parentesco, a partir dos pais de cada pessoa. Vale também para quem já morreu ou partiu.</summary>
/// <param name="parentsOf">Os pais de alguém; vazio para quem chegou de fora.</param>
public sealed class Lineage(Func<int, IReadOnlyList<int>> parentsOf)
{
    /// <summary>Se <paramref name="personId"/> é filho, neto ou descendente mais distante.</summary>
    public bool IsDescendant(int personId, int ancestorId) =>
        parentsOf(personId).Any(p => p == ancestorId || IsDescendant(p, ancestorId));

    /// <summary>Se os dois são da mesma família: um descende do outro ou têm um antepassado em comum.</summary>
    public bool AreKin(int one, int other) => one == other || Ancestors(one).Intersect(Ancestors(other)).Any();

    /// <summary>
    /// Parentesco com quem lidera, para o <see cref="SuccessionPlan"/>. O fundador e seus descendentes continuam sendo a
    /// família mesmo quando alguém de fora está no comando.
    /// </summary>
    public Kinship KinshipOf(int personId, int leaderId, int founderId) =>
        parentsOf(personId).Contains(leaderId) ? Kinship.Child
        : IsDescendant(personId, leaderId) || IsDescendant(personId, founderId) ? Kinship.Relative
        : Kinship.Unrelated;

    private IEnumerable<int> Ancestors(int personId) => parentsOf(personId).SelectMany(Ancestors).Append(personId);
}
