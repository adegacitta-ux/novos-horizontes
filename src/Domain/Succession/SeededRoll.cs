namespace NovosHorizontes.Domain.Succession;

/// <summary>Sorteio que só depende da semente da partida, com a mesma conta de <c>Colony.Roll</c>.</summary>
internal static class SeededRoll
{
    /// <summary>Um número de 0 a <paramref name="count"/> - 1.</summary>
    public static int Next(int seed, int subject, int purpose, int count)
    {
        var hash = unchecked((uint)((seed * 486187739) ^ (subject * 73856093) ^ (purpose * 19349663)));
        hash = unchecked((hash ^ (hash >> 15)) * 2246822519u);
        hash = unchecked((hash ^ (hash >> 13)) * 3266489917u);
        return (int)((hash ^ (hash >> 16)) % (uint)count);
    }
}
