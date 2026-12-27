using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A chegada na praia: quem recebe olha o mar, dá as mãos ou abraça, e os dois conversam um instante.</summary>
public partial class ColonyView
{
    /// <summary>Que parte do cumprimento é o abraço ou o aperto de mãos; o resto é conversa.</summary>
    private const float ClaspShare = 0.5f;

    private static readonly Vector2[] QueueSpots = [new(-13f, -3f), new(-2f, -21f), new(-23f, -19f)];

    /// <summary>Com quem a pessoa fala na praia; nulo fora do cumprimento.</summary>
    private Person? GreetedBy(Person person) => person.Gesture is not { Kind: GestureKind.Greet } gesture || _colony!.Greeting is not { } greeting ? null
        : greeting.PersonId != person.Id ? _colony.FindPerson(greeting.PersonId)
        : _colony.Visitors.FirstOrDefault(v => v.Gesture is { Kind: GestureKind.Greet } && v.Position == gesture.Cell);

    private Vector2 GreetingSpotOf(Person person, Gesture gesture)
    {
        // Lado a lado na mesma célula, cada um dá meio passo para o seu lado.
        var apart = _toWorld(gesture.Cell) - _toWorld(person.Position);
        return apart != Vector2.Zero ? apart * (IsHugging(person) ? HugReach : VowReach)
            : new Vector2(_colony!.Greeting?.PersonId == person.Id ? -8f : 8f, 0f);
    }

    /// <summary>Quem desceu e espera a vez fica do outro lado, para não tapar nem encostar nos dois que conversam; nulo para os outros.</summary>
    private Vector2? QueueSpotOf(Person person)
    {
        if (_colony!.Greeting is not { HasMet: false } greeting || !person.IsVisitor || person.Position != _colony.Shore
            || _colony.FindPerson(greeting.PersonId) is not { } greeter || !_colony.IsWaitingForBoat(greeter))
        {
            return null;
        }

        var turn = greeting.ToMeet.TakeWhile(id => id != person.Id).Count();
        return turn == greeting.ToMeet.Count ? null : QueueSpots[turn % QueueSpots.Length];
    }

    /// <summary>Abraço é de quem já se conhecia de outra visita.</summary>
    private bool IsHugging(Person person) => GreetedBy(person) is { } other && _colony!.Greeting is { Cause: GreetingCause.OldFriend }
        && _colony.BondBetween(person, other)?.Affinity >= _colony.Rules.Visits.NoticesAffinity + _colony.Rules.Visits.GreetingAffinity;

    private string GreetingPoseOf(Person person, Gesture gesture)
    {
        var left = (float)gesture.MinutesLeft / _colony!.Rules.Evening.GestureMinutes[GestureKind.Greet];
        return left > 1f - ClaspShare ? IsHugging(person) ? "hug" : "vow" : Talk[(int)((_clock * 2.2) + person.Id) % 2];
    }

    /// <summary>Quem espera na praia olha para o barco que vem.</summary>
    private Vector2? BoatFrom(Person person, Vector2 at) => Arrival is null && _colony!.IsWaitingForBoat(person) && PassingBoat is { } boat ? boat - at : null;
}
