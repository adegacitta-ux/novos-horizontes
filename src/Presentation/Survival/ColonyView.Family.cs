using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O casamento junto da fogueira e a barriga de quem espera um filho.</summary>
public partial class ColonyView
{
    /// <summary>Quanto cada um dos dois anda até o outro: para as mãos se encontrarem e para o abraço.</summary>
    private const float VowReach = 0.26f;
    private const float HugReach = 0.38f;

    /// <summary>Minutos do abraço, dentro da festa, e das palmas.</summary>
    private const int HugMinutes = 14;
    private const int ClapMinutes = 26;

    /// <summary>A partir de quanto da gravidez a barriga aparece no desenho em 2D, que tem um tamanho só.</summary>
    private const float ShowsFrom = 0.34f;

    private static readonly string[] Clap = ["clap_0", "clap_1"];

    /// <summary>De 0 a 1, para o corpo em 3D, que cresce aos poucos.</summary>
    public float BellyOf(Person person) => Mathf.SmoothStep(0.08f, 0.95f, _colony!.ExpectingProgressOf(person));

    private bool ShowsBelly(Person person) => _colony!.ExpectingProgressOf(person) >= ShowsFrom;

    /// <summary>O par da pessoa, quando os dois já estão no lugar do próprio casamento; nulo para os outros.</summary>
    private Person? SpouseBeside(Person person) => Arrival is null && _colony!.CurrentWedding is { } wedding && wedding.Has(person.Id) && _colony.IsAtWedding(person)
        && _colony.FindPerson(person.Id == wedding.FirstId ? wedding.SecondId : wedding.FirstId) is { } spouse && _colony.IsAtWedding(spouse) ? spouse : null;

    /// <summary>Minutos desde que os votos terminaram; negativo antes disso.</summary>
    private long MinutesOfFeast(Wedding wedding) =>
        wedding.VowsAt is { } vows ? _colony!.Time.TotalMinutes - vows - _colony.Rules.Weddings.VowMinutes : -1;

    private bool IsHugging(Wedding wedding) => MinutesOfFeast(wedding) is >= 0 and < HugMinutes;

    /// <summary>O passo que aproxima os dois; nulo para quem não está se casando agora.</summary>
    private Vector2? WeddingSpotOf(Person person) => SpouseBeside(person) is { } spouse && _colony!.CurrentWedding is { VowsAt: not null } wedding
        ? (_toWorld(spouse.Position) - _toWorld(person.Position)) * (IsHugging(wedding) ? HugReach : VowReach)
        : null;

    /// <summary>De frente para o par ou, para quem assiste, para os dois.</summary>
    private Vector2? WeddingFacingOf(Person person, Vector2 at)
    {
        if (Arrival is not null || !_colony!.IsAtWedding(person) || _colony.WeddingPlaces is not { } places)
        {
            return null;
        }

        return SpouseBeside(person) is { } spouse ? _toWorld(spouse.Position) - _toWorld(person.Position)
            : ((_toWorld(places.First) + _toWorld(places.Second)) / 2f) - at;
    }

    /// <summary>De mãos dadas nos votos, abraçados no fim deles, e quem assiste bate palmas; nulo nos outros momentos.</summary>
    private string? WeddingPoseOf(Person person)
    {
        if (Arrival is not null || !_colony!.IsAtWedding(person) || _colony.CurrentWedding is not { VowsAt: not null } wedding)
        {
            return null;
        }

        var feast = MinutesOfFeast(wedding);
        if (SpouseBeside(person) is not null)
        {
            return IsHugging(wedding) ? "hug" : "vow";
        }

        return feast is < 0 or >= ClapMinutes ? null : Clap[(int)((_clock * 5.5) + (person.Id * 0.6)) % 2];
    }
}
