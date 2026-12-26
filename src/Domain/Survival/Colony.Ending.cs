namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O fim da partida: não resta quem possa cuidar do lugar. As crianças pequenas não ficam para trás, e a vila continua ali.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Se a fogueira já queimou o que tinha, sem ninguém para a alimentar.</summary>
    private bool _isFireAbandoned;

    /// <summary>Sem quem cuide dela, a fogueira se apaga.</summary>
    public void LetFireDie() => _isFireAbandoned = IsOver;

    /// <summary>
    /// Um barco recolhe as crianças que ficaram e quem estava de visita. Repetir não muda nada, então a partida guardada
    /// abre como terminou.
    /// </summary>
    private void CloseStory()
    {
        var children = _people.Where(p => p.IsAlive).ToList();
        if (Boat is null && children.Count == 0)
        {
            return;
        }

        foreach (var child in children)
        {
            LeaveForGood(child, followedId: null);
        }

        foreach (var passenger in _visitors)
        {
            passenger.IsBoarding = false;
            passenger.DepartedAt = Time.TotalMinutes;
        }

        _departed.AddRange(_visitors);
        _visitors.Clear();
        Boat = new PassingBoat(Math.Min(Boat?.LandsAt ?? long.MaxValue, Time.TotalMinutes), Boat?.LeftAt ?? Time.TotalMinutes);
    }
}
