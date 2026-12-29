using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>A trilha calçada mais usada recebe o nome de quem fundou a vila, quando essa pessoa morre.</summary>
public sealed partial class Colony
{
    /// <summary>De quantos quadrados da fogueira a placa fica, no mínimo: perto dela há lenha, baldes e troncos.</summary>
    private const int SignFromCamp = 3;

    private HashSet<GridPosition> _streetCells = [];
    private int _streetVersion = -1;

    /// <summary>A rua com o nome de quem fundou a vila; nula enquanto a pessoa vive ou não há calçada que baste.</summary>
    public Street? Street { get; private set; }

    /// <summary>Se o quadrado faz parte da rua. Ela cresce com o calçamento.</summary>
    public bool IsOnStreet(GridPosition cell)
    {
        if (Street is not { } street)
        {
            return false;
        }

        if (_streetVersion != TrailVersion)
        {
            (_streetCells, _streetVersion) = (PavedFrom(street.Place), TrailVersion);
        }

        return _streetCells.Contains(cell);
    }

    /// <summary>Uma vez por dia. Se ninguém calçou nada até a morte, o nome vem quando houver uma rua para recebê-lo.</summary>
    private void NameStreet()
    {
        if (Street is not null || Time.Minute != 0 || Time.Hour != Rules.Places.NoticeHour
            || FindPerson(_terms[0].PersonId) is not { IsAlive: false } founder)
        {
            return;
        }

        var left = _ground.Values.Where(g => g.IsPaved).Select(g => g.Position).ToHashSet();
        HashSet<GridPosition> best = [];
        while (left.Count > 0)
        {
            var part = PavedFrom(left.First());
            left.ExceptWith(part);

            // Só trecho com tamanho de rua concorre: um pedaço curto e muito pisado não esconde a rua de verdade.
            // Empate de uso decide pela posição, para o resultado não depender da ordem de enumeração.
            if (part.Count < Rules.Places.StreetFrom)
            {
                continue;
            }

            var wear = part.Sum(c => _ground[c].Wear);
            var bestWear = best.Sum(c => _ground[c].Wear);
            var partKey = part.Min(c => (c.Y, c.X));
            var bestKey = best.Count == 0 ? (int.MaxValue, int.MaxValue) : best.Min(c => (c.Y, c.X));
            if (wear > bestWear || (wear == bestWear && partKey.CompareTo(bestKey) < 0))
            {
                best = part;
            }
        }

        if (best.Count < Rules.Places.StreetFrom)
        {
            return;
        }

        // A placa fica no ponto mais pisado entre os que têm a beira mais livre: longe da fogueira, das árvores e dos telhados, para ser vista.
        var place = best.OrderBy(SignTroubles).ThenByDescending(c => _ground[c].Wear).ThenBy(c => c.DistanceTo(Camp)).ThenBy(c => c.Y).ThenBy(c => c.X).First();
        Street = new Street(founder.Id, place, Time.Day);
        Report(new GameEvent(EventKind.StreetNamed, Time.TotalMinutes, founder.Id, Place: place));
    }

    /// <summary>
    /// Quanto o lugar atrapalha a placa, que fica na quina de trás do quadrado. Construção, árvore ou pedra que encosta nela
    /// pesa mais; na frente, taparia a placa; atrás, só a disputa. Zero é uma beira livre.
    /// </summary>
    private int SignTroubles(GridPosition cell)
    {
        var troubles = cell.DistanceTo(Camp) >= SignFromCamp ? 0 : 12;
        for (var i = 0; i < 16; i++)
        {
            var (x, y) = ((i % 4) - 1, (i / 4) - 1);
            var near = new GridPosition(cell.X + x, cell.Y + y);
            if (BuildingAt(near) is not null || NodeAt(near) is not null)
            {
                troubles += x <= 0 && y <= 0 ? 6 : x >= 0 && y >= 0 ? 3 : 1;
            }
        }

        return troubles;
    }

    /// <summary>Os quadrados calçados que se tocam, a partir deste.</summary>
    private HashSet<GridPosition> PavedFrom(GridPosition start)
    {
        HashSet<GridPosition> found = [start];
        var open = new Queue<GridPosition>(found);
        while (open.TryDequeue(out var cell))
        {
            for (var i = 0; i < 9; i++)
            {
                var next = new GridPosition(cell.X + (i % 3) - 1, cell.Y + (i / 3) - 1);
                if (IsPaved(next) && found.Add(next))
                {
                    open.Enqueue(next);
                }
            }
        }

        return found;
    }
}
