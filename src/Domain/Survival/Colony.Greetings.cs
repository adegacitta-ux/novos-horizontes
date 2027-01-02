using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Por que alguém foi à praia receber quem chega.</summary>
public enum GreetingCause
{
    /// <summary>Já conhece quem vem.</summary>
    OldFriend,

    /// <summary>Também chegou de fora, e lembra como foi.</summary>
    CameLikeThis,

    /// <summary>Conhece bem algum lugar da ilha e quer mostrá-la.</summary>
    KnowsIsland,
}

/// <summary>A recepção do barco de agora: quem foi, por quê, e quem ainda falta cumprimentar.</summary>
public sealed record Greeting(int PersonId, GreetingCause Cause, IReadOnlyList<int> ToMeet, bool HasMet = false);

/// <summary>
/// Quem chega é recebido por um morador que tem motivo para isso, e não por quem lidera. Ele vai à praia quando o barco
/// aparece, cumprimenta cada um e sobe com todos até a fogueira. Sem ninguém com motivo, ninguém vai.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Quem espera o barco ou recebe os visitantes; nulo se ninguém.</summary>
    public Greeting? Greeting { get; private set; }

    /// <summary>Se a pessoa está na praia, à espera do barco.</summary>
    public bool IsWaitingForBoat(Person person) => Greeting is { HasMet: false } greeting && greeting.PersonId == person.Id
        && person.StepTarget is null && person.Position.DistanceTo(Shore) <= 1;

    /// <summary>Se a pessoa anda até a praia para receber quem chega.</summary>
    public bool IsGoingToGreet(Person person) => IsCalledToGreet(person) && person.Order is { Kind: OrderKind.Move };

    private bool IsCalledToGreet(Person person) => Greeting is { HasMet: false } greeting && greeting.PersonId == person.Id && !IsNight && !IsRaining;

    /// <summary>Quem desceu do barco espera a vez de falar com quem já está ali para recebê-lo.</summary>
    private bool IsBeingGreeted(Person visitor) => Greeting is { HasMet: false } greeting && greeting.ToMeet.Contains(visitor.Id)
        && FindPerson(greeting.PersonId) is { } greeter && IsWaitingForBoat(greeter) && visitor.Position.DistanceTo(greeter.Position) <= 1;

    /// <summary>Quem ainda falta cumprimentar espera na praia, mesmo que quem recebe ainda esteja a caminho.</summary>
    private bool IsAwaitingGreeting(Person visitor) => Greeting is { HasMet: false } greeting && greeting.ToMeet.Contains(visitor.Id)
        && Boat is { LeftAt: null } && visitor.Position == Shore && !IsNight && !IsRaining;

    private void ChooseGreeter(IReadOnlyList<ScenarioPerson> party)
    {
        // Só quem desembarca neste barco pode ser o amigo antigo: conhecido que ficou de fora não conta.
        var coming = party.Select(g => _departed.Find(p => p.Name == g.Name && IsFromOutside(p))).OfType<Person>().ToList();
        var free = _people.Where(p => p is { IsAlive: true, IsFounder: false, WantsToLeave: false } && IsAdult(p) && !ShouldStayHome(p)
            && WeddingOf(p) is null && WayBeside(p, Shore) is not null).ToList();
        Greeting = Pick(GreetingCause.OldFriend, p => coming.Max(c => BondBetween(p, c)?.Affinity) ?? 0, Rules.Visits.NoticesAffinity)
            ?? Pick(GreetingCause.CameLikeThis, p => _scenario!.People.Any(s => s.Name == p.Name) || !IsFromOutside(p) ? 0 : 1 + p.Trust, 1)
            ?? Pick(GreetingCause.KnowsIsland, p => Places.Count(place => GradeOf(p, place) == PlaceGrade.Known), 1);

        Greeting? Pick(GreetingCause cause, Func<Person, int> reason, int from) =>
            free.Where(p => reason(p) >= from).OrderByDescending(reason).ThenBy(p => p.Id).FirstOrDefault() is { } person
                ? new Greeting(person.Id, cause, []) : null;
    }

    /// <summary>O lugar na areia, ao lado de onde o barco encosta; nulo para quem já está lá.</summary>
    private Order? ChooseGreetingPlace(Person person)
    {
        if (person.Cargo is { } cargo && (cargo.Use != CargoUse.Group || _stock[cargo.Resource] < StorageCapacity))
        {
            return new Order(OrderKind.Deposit);
        }

        if (IsWaitingForBoat(person))
        {
            return null;
        }

        // Ao lado de quem desce, como a câmera vê: na frente ou atrás, um taparia o outro.
        var beside = FreeCellsAround(Shore, person).Where(c => c.X + c.Y == Shore.X + Shore.Y && c != Shore && CanReach(person, c)).Take(1).ToList();
        return beside is [var cell] ? new Order(OrderKind.Move, cell) : WayBeside(person, Shore);
    }

    /// <summary>Um de cada vez: os dois param, de frente um para o outro. No fim, todos sobem juntos.</summary>
    private void UpdateGreeting()
    {
        if (Greeting is not { } greeting)
        {
            return;
        }

        if (Boat is null || greeting.HasMet || FindPerson(greeting.PersonId) is not { IsAlive: true, IsVisitor: false } greeter)
        {
            Greeting = null;
            return;
        }

        if (Time.TotalMinutes < Boat.LandsAt || greeter is not { Gesture: null, Refreshing: null })
        {
            return;
        }

        // Cumprimentou todo mundo: registra antes de prazo, chuva ou noite poderem apagar a recepção.
        if (greeting.ToMeet.Count == 0)
        {
            Greeting = greeting with { HasMet = true };
            var guest = _visitors.Find(v => v.Order is { Kind: OrderKind.Move });
            Report(new GameEvent(EventKind.GuestsGreeted, Time.TotalMinutes, greeter.Id, OtherId: guest?.Id, Greeting: greeting.Cause));
            greeter.SetOrder(new Order(OrderKind.Move, FiresideFor(greeter)));
            return;
        }

        // Quem se atrasa ainda encontra os visitantes esperando na praia; o prazo só encerra a recepção
        // quando ninguém mais espera ali. Chuva e noite continuam encerrando, com o motivo à vista.
        var waiting = greeting.ToMeet.Select(FindPerson).OfType<Person>().Any(p => p.Position == Shore);
        if ((Time.TotalMinutes - Boat.LandsAt > Rules.Visits.GreetWithinMinutes && !waiting) || !IsCalledToGreet(greeter))
        {
            Greeting = null;
            return;
        }

        var next = greeting.ToMeet.Select(FindPerson).OfType<Person>().FirstOrDefault(p => p is { IsVisitor: true, Gesture: null }
            && _visitors.Contains(p) && p.StepTarget is null && p.Position.DistanceTo(greeter.Position) <= 1);
        if (next is not null && greeter.StepTarget is null)
        {
            Pause(greeter, GestureKind.Greet, next.Position);
            Pause(next, GestureKind.Greet, greeter.Position);
            BringCloser(greeter, next, Rules.Visits.GreetingAffinity);
            Greeting = greeting with { ToMeet = [.. greeting.ToMeet.Where(id => id != next.Id)] };
            return;
        }
    }
}
