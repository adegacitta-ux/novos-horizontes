using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// O casamento à vista de todos: no fim da tarde os dois vão para junto da fogueira, quem gosta deles vai junto, e dali
/// nasce a obra da casa. Não para o tempo nem pede recursos; se a chuva ou o trabalho atrapalham, fica para o outro dia.
/// </summary>
public sealed partial class Colony
{
    /// <summary>Até onde do casal ficam os convidados, em células.</summary>
    private const int GuestReach = 3;

    /// <summary>Minutos de abraço e de palmas depois dos votos.</summary>
    private const int ApplauseMinutes = 30;

    private readonly List<Wedding> _weddings = [];

    /// <summary>Os casamentos combinados, na ordem em que serão feitos.</summary>
    public IReadOnlyList<Wedding> Weddings => _weddings;

    /// <summary>O casamento que acontece agora; nulo se nenhum.</summary>
    public Wedding? CurrentWedding => _weddings.Find(w => w.GathersAt is not null);

    /// <summary>Onde cada um dos dois fica: de frente um para o outro, junto do fogo.</summary>
    public (GridPosition First, GridPosition Second)? WeddingPlaces
    {
        get
        {
            var free = Map.Positions().Where(c => c.DistanceTo(Camp) is 1 or 2 && IsSeatable(c)).ToHashSet();
            return free
                .SelectMany(c => new[] { c with { X = c.X + 1 }, c with { Y = c.Y + 1 } }.Where(free.Contains).Select(o => (First: c, Second: o)))
                .OrderBy(p => p.First.DistanceTo(Camp) + p.Second.DistanceTo(Camp))
                // Do lado de cá do fogo, para a fumaça não cobrir os dois.
                .ThenByDescending(p => p.First.X + p.First.Y + p.Second.X + p.Second.Y).ThenBy(p => p.First.Y).ThenBy(p => p.First.X)
                .Cast<(GridPosition First, GridPosition Second)?>()
                .FirstOrDefault();
        }
    }

    public WeddingStage StageOf(Wedding wedding) =>
        wedding.GathersAt is null ? WeddingStage.Planned
        : wedding.VowsAt is not { } vows ? WeddingStage.Gathering
        : Time.TotalMinutes - vows < Rules.Weddings.VowMinutes ? WeddingStage.Vows
        : WeddingStage.Feast;

    /// <summary>O casamento combinado desta pessoa, se ainda não terminou.</summary>
    public Wedding? WeddingOf(Person person) => _weddings.Find(w => w.Has(person.Id));

    /// <summary>Se a pessoa está agora no casamento de alguém, já parada no lugar. Vale também para o casal.</summary>
    public bool IsAtWedding(Person person) => CurrentWedding is { } wedding && person is { IsAlive: true, StepTarget: null }
        && (person.Order is null || wedding.Has(person.Id)) && !person.IsTakingBreak && WeddingPlaces is { } places
        && (person.Id == wedding.FirstId ? person.Position == places.First
            : person.Id == wedding.SecondId ? person.Position == places.Second
            : IsWeddingGuest(person, wedding) && person.Position.DistanceTo(places.First) <= GuestReach);

    /// <summary>Se anda até o casamento de agora, o próprio ou o de alguém.</summary>
    public bool IsGoingToWedding(Person person) => CurrentWedding is not null && person.Order is { Kind: OrderKind.Move } && IsCalledToWedding(person);

    /// <summary>Ninguém sai para comer ou beber no meio dos votos e das palmas. Quem precisa mesmo não espera.</summary>
    private bool IsAttentiveToVows(Person person) => CurrentWedding is { VowsAt: { } vows }
        && Time.TotalMinutes - vows < Rules.Weddings.VowMinutes + ApplauseMinutes && IsAtWedding(person);

    private void PlanWedding(int firstId, int secondId) => _weddings.Add(new Wedding(firstId, secondId, Time.Day));

    private void UpdateWeddings()
    {
        _weddings.RemoveAll(w => !_bonds.Exists(b => b.Kind == BondKind.Couple && b.Has(w.FirstId) && b.Has(w.SecondId))
            || !LivesHere(w.FirstId) || !LivesHere(w.SecondId));
        if (CurrentWedding is { } wedding)
        {
            Celebrate(wedding);
        }
        else if (_weddings.Count > 0 && Time.Hour == Rules.Weddings.Hour && Time.Minute == 0)
        {
            var next = _weddings[0];
            if (CanGatherForWedding)
            {
                _weddings[0] = next with { GathersAt = Time.TotalMinutes };
                Report(new GameEvent(EventKind.WeddingNear, Time.TotalMinutes, next.FirstId, OtherId: next.SecondId));
            }
            else
            {
                PutOff(next);
            }
        }
    }

    private bool CanGatherForWedding => IsFireLit && !IsRaining && !IsStoryTime && WeddingPlaces is not null;

    private void Celebrate(Wedding wedding)
    {
        var rule = Rules.Weddings;
        switch (StageOf(wedding))
        {
            case WeddingStage.Gathering when IsAtWedding(FindPerson(wedding.FirstId)!) && IsAtWedding(FindPerson(wedding.SecondId)!)
                && (Time.TotalMinutes - wedding.GathersAt >= rule.GatherMinutes / 2 || HaveGuestsArrived(wedding)):
                _weddings[_weddings.IndexOf(wedding)] = wedding with { VowsAt = Time.TotalMinutes };
                break;
            case WeddingStage.Gathering when !CanGatherForWedding || Time.TotalMinutes - wedding.GathersAt >= rule.GatherMinutes:
                PutOff(wedding);
                break;
            case WeddingStage.Feast when Time.TotalMinutes - wedding.VowsAt == rule.VowMinutes:
                Wed(wedding, [.. _people.Where(p => !wedding.Has(p.Id) && IsAtWedding(p))]);
                break;
            case WeddingStage.Feast when Time.TotalMinutes - wedding.VowsAt >= rule.VowMinutes + rule.FeastMinutes:
                _weddings.Remove(wedding);
                break;
        }
    }

    private bool HaveGuestsArrived(Wedding wedding) => _people.TrueForAll(p => wedding.Has(p.Id) || !IsCalledToWedding(p) || IsAtWedding(p));

    /// <summary>Fica para o dia seguinte; depois de alguns dias, os dois se casam assim mesmo, sem festa.</summary>
    private void PutOff(Wedding wedding)
    {
        if (Time.Day - wedding.AskedDay >= Rules.Weddings.TriesDays)
        {
            Wed(wedding, []);
            _weddings.Remove(wedding);
        }
        else
        {
            _weddings[_weddings.IndexOf(wedding)] = wedding with { GathersAt = null };
        }
    }

    private void Wed(Wedding wedding, IReadOnlyList<Person> guests)
    {
        foreach (var guest in guests)
        {
            Endear(guest.Id, wedding.FirstId);
            Endear(guest.Id, wedding.SecondId);
        }

        foreach (var person in guests.Concat(_people.Where(p => guests.Count > 0 && wedding.Has(p.Id))))
        {
            person.Leisure = Math.Min(GameRules.Full, person.Leisure + Rules.Weddings.Leisure);
        }

        Report(new GameEvent(EventKind.WeddingHeld, Time.TotalMinutes, wedding.FirstId, OtherId: wedding.SecondId, Amount: guests.Count));
    }

    /// <summary>Quem foi à festa gosta um pouco mais dos dois. Não vira amizade sozinho: isso segue a convivência.</summary>
    private void Endear(int oneId, int otherId)
    {
        var index = _bonds.FindIndex(b => b.Has(oneId) && b.Has(otherId));
        if (index >= 0)
        {
            _bonds[index] = _bonds[index] with { Affinity = Math.Min(GameRules.Full, _bonds[index].Affinity + Rules.Weddings.GuestAffinity) };
        }
    }

    /// <summary>Vai quem não tem rixa com nenhum dos dois. Bebê fica em casa, e quem tem frio também.</summary>
    private bool IsWeddingGuest(Person person, Wedding wedding) =>
        person.IsAlive && !wedding.Has(person.Id) && !IsBaby(person) && !IsChilled(person)
        && !_bonds.Exists(b => b.Kind == BondKind.Rivals && b.Has(person.Id) && (b.Has(wedding.FirstId) || b.Has(wedding.SecondId)));

    /// <summary>
    /// Se a pessoa larga agora o que faz por causa do casamento. Quem lidera vai ao próprio casamento e ao dos outros
    /// quando está sem ordem: a do jogador vale mais.
    /// </summary>
    private bool IsCalledToWedding(Person person) =>
        CurrentWedding is { } wedding && (wedding.Has(person.Id) || IsWeddingGuest(person, wedding))
        && (!person.IsFounder || (!person.IsStaying && person.Order is null or { IsOwnIdea: true }));

    /// <summary>O caminho até o lugar no casamento; nulo para quem já está nele.</summary>
    private Order? ChooseWeddingPlace(Person person)
    {
        if (person.Cargo is { } cargo && (cargo.Use != CargoUse.Group || _stock[cargo.Resource] < StorageCapacity))
        {
            return new Order(OrderKind.Deposit) { IsOwnIdea = person.IsFounder };
        }

        var wedding = CurrentWedding!;
        if (WeddingPlaces is not { } places || IsAtWedding(person))
        {
            return null;
        }

        var cell = person.Id == wedding.FirstId ? places.First : person.Id == wedding.SecondId ? places.Second : GuestCellFor(person, places);
        return cell is { } place && place != person.Position ? new Order(OrderKind.Move, place) { IsOwnIdea = person.IsFounder } : null;
    }

    /// <summary>Em volta do casal, sem ficar colado nele nem em cima do fogo, um por lugar.</summary>
    private GridPosition? GuestCellFor(Person person, (GridPosition First, GridPosition Second) places) => Map.Positions()
        .Where(c => Math.Min(c.DistanceTo(places.First), c.DistanceTo(places.Second)) is > 1 and <= GuestReach && c.DistanceTo(places.First) <= GuestReach
            && IsSeatable(c) && !IsTakenByOthers(person, c) && CanReach(person, c))
        .OrderBy(c => Math.Min(c.DistanceTo(places.First), c.DistanceTo(places.Second)))
        .ThenBy(c => c.DistanceTo(person.Position)).ThenBy(c => c.Y).ThenBy(c => c.X)
        .Cast<GridPosition?>()
        .FirstOrDefault();
}
