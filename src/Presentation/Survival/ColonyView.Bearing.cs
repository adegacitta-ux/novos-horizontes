using System.Collections.Generic;
using System.Linq;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O que o corpo de uma pessoa mostra do cansaço e do humor dela.</summary>
public enum Bearing
{
    Calm,
    Glad,
    Tense,
    Angry,
    Sad,
    Weary,
}

/// <summary>Lê da partida o cansaço, o humor e a causa dele. Nada é inventado: sem causa, a pessoa está só tensa.</summary>
public partial class ColonyView
{
    /// <summary>De quanto em quanto tempo o humor é lido de novo, em minutos do jogo.</summary>
    private const int BearingMinutes = 15;

    private readonly Dictionary<int, (long Until, Bearing Bearing)> _bearings = [];

    public Bearing BearingOf(Person person)
    {
        if (Arrival is not null || !person.IsAlive)
        {
            return Bearing.Calm;
        }

        if (IsTired(person) || person.Wound is not null)
        {
            return Bearing.Weary;
        }

        var now = _colony!.Time.TotalMinutes;
        if (!_bearings.TryGetValue(person.Id, out var known) || now >= known.Until || now < known.Until - (2 * BearingMinutes))
        {
            // Cada um é lido em um minuto diferente.
            _bearings[person.Id] = known = (now + BearingMinutes + (person.Id % 5), ReadBearing(person));
        }

        return known.Bearing;
    }

    private Bearing ReadBearing(Person person)
    {
        if (!_colony!.ShowsMood(person))
        {
            return Bearing.Calm;
        }

        var level = _colony.MoodOf(person);
        if (level == MoodLevel.Content)
        {
            return Bearing.Glad;
        }

        var worst = _colony.MoodFactorsOf(person).Where(f => f.Amount > 0).OrderByDescending(f => f.Amount).Select(f => (MoodCause?)f.Cause).FirstOrDefault();
        return worst switch
        {
            MoodCause.Grief or MoodCause.Missing => Bearing.Sad,
            MoodCause.Rival or MoodCause.Punished or MoodCause.WordBroken or MoodCause.Unpaid or MoodCause.LeaderHoards when level is MoodLevel.Tense or MoodLevel.Stressed => Bearing.Angry,
            _ => level == MoodLevel.Calm ? Bearing.Calm : Bearing.Tense,
        };
    }

    /// <summary>O que o corpo de cada um mostra agora, "número;humor"; para os testes de cena.</summary>
    public string[] Bearings() => [.. Present.Where(p => p.IsAlive).Select(p => $"{p.Id};{BearingOf(p)}")];
}
