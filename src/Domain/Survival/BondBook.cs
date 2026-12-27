using System.Collections;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// As relações, na ordem em que nasceram, com um índice por par. São tantas quanto os pares que já se cruzaram, e o humor
/// pergunta por elas a cada minuto: procurar na lista inteira pesava mais do que todo o resto da vila.
/// </summary>
public sealed class BondBook : IReadOnlyList<Bond>
{
    private readonly List<Bond> _bonds = [];
    private readonly Dictionary<(int Low, int High), int> _indexes = [];

    /// <summary>Onde estão os casais, em ordem: são poucos, e cada casa pergunta pelos seus.</summary>
    private readonly SortedSet<int> _couples = [];

    /// <summary>Os casais, na ordem em que as relações nasceram.</summary>
    public IEnumerable<Bond> Couples => _couples.Select(index => _bonds[index]);

    public int Count => _bonds.Count;

    /// <summary>Trocar uma relação vale para o mesmo par: quem são os dois nunca muda.</summary>
    public Bond this[int index]
    {
        get => _bonds[index];
        set
        {
            _bonds[index] = value;
            Sort(index);
        }
    }

    /// <summary>O lugar da relação entre os dois, ou -1.</summary>
    public int IndexOf(int oneId, int otherId) => _indexes.GetValueOrDefault(Pair(oneId, otherId), -1);

    public Bond? Between(int oneId, int otherId) => IndexOf(oneId, otherId) is >= 0 and var index ? _bonds[index] : null;

    public void Add(Bond bond)
    {
        _indexes.TryAdd(Pair(bond.FirstId, bond.SecondId), _bonds.Count);
        _bonds.Add(bond);
        Sort(_bonds.Count - 1);
    }

    public bool Exists(Predicate<Bond> match) => _bonds.Exists(match);

    public IEnumerator<Bond> GetEnumerator() => _bonds.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void Sort(int index)
    {
        if (_bonds[index].Kind == BondKind.Couple)
        {
            _couples.Add(index);
        }
        else
        {
            _couples.Remove(index);
        }
    }

    private static (int Low, int High) Pair(int one, int other) => one < other ? (one, other) : (other, one);
}
