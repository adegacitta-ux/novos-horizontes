using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>O casco que ficou na praia e a promessa para quem vem depois.</summary>
public sealed partial class Colony
{
    private int _vowPostponedUntil;

    /// <summary>O casco; nulo em partidas começadas antes do naufrágio.</summary>
    public ResourceNode? Wreck => _nodes.Find(n => n.Kind == NodeKind.Wreck);

    public WreckRecord WreckRecord { get; private set; } = new();

    public Vow? Vow { get; private set; }

    /// <summary>Se é hora de o grupo escolher o que promete. Só a resposta do jogador encerra a conversa.</summary>
    public bool IsVowDue { get; private set; }

    /// <summary>O que a história desta partida permite prometer.</summary>
    public IReadOnlyList<VowKind> VowOptions
    {
        get
        {
            var options = new List<VowKind>();
            if (_nodes.Exists(n => n.Kind == NodeKind.Tree && n.Amount < CapacityOf(n)) && ForestPolicy != DilemmaChoice.CutForest)
            {
                options.Add(VowKind.Forest);
            }

            if (Wreck is { Amount: > 0 } && !WreckRecord.IsBreaking)
            {
                options.Add(VowKind.Wreck);
            }

            if (_chronicle.Exists(e => e.Kind == ChronicleKind.Joined))
            {
                options.Add(VowKind.OpenDoor);
            }

            if (!_people.Exists(p => p.DeathCause == NeedKind.Food))
            {
                options.Add(VowKind.Table);
            }

            return options;
        }
    }

    public CommandResult CanBreakWreck() =>
        IsOver ? CommandResult.GameOver
        : Wreck is not { Amount: > 0 } ? CommandResult.InvalidTarget
        : Mission == MissionStage.Landing ? CommandResult.ChooseCampFirst
        : WreckRecord.IsBreaking ? CommandResult.AlreadyBuilt
        : CommandResult.Ok;

    /// <summary>Manda tirar as tábuas do casco. Quebra a promessa de deixá-lo na praia, se ela existe.</summary>
    public CommandResult BreakWreck()
    {
        var result = CanBreakWreck();
        if (result == CommandResult.Ok)
        {
            WreckRecord = WreckRecord with { IsBreaking = true };
            if (Vow is not { IsAdapted: true })
            {
                BreakVow(VowKind.Wreck);
            }
        }

        return result;
    }

    /// <summary>Deixa no casco o que ainda sobrou dele.</summary>
    public CommandResult SpareWreck()
    {
        if (Wreck is not { } wreck || !WreckRecord.IsBreaking)
        {
            return CommandResult.NothingToDo;
        }

        WreckRecord = WreckRecord with { IsBreaking = false };
        foreach (var person in _people.Where(p => p.Order is { Kind: OrderKind.Gather } order && order.TargetId == wreck.Id))
        {
            person.SetOrder(person.Cargo is null ? null : new Order(OrderKind.Deposit));
        }

        return CommandResult.Ok;
    }

    /// <summary>Se a pessoa viveu algo que a liga a essa promessa.</summary>
    public bool IsTouchedBy(Person person, VowKind vow) => vow switch
    {
        VowKind.Forest => person.Habit == GestureKind.Stumps || TalentOf(person) == SkillKind.Nature,
        VowKind.Wreck => !_chronicle.Exists(e => e.Kind is ChronicleKind.Joined or ChronicleKind.Born && e.PersonId == person.Id),
        VowKind.OpenDoor => _chronicle.Exists(e => e.Kind == ChronicleKind.Joined && e.PersonId == person.Id),
        _ => person.Habit == GestureKind.Tents,
    };

    /// <summary>Grava a promessa, ou deixa a conversa para outro dia quando <paramref name="kind"/> é nulo.</summary>
    public CommandResult MakeVow(VowKind? kind)
    {
        if (!IsVowDue || (kind is { } wanted && !VowOptions.Contains(wanted)))
        {
            return CommandResult.InvalidTarget;
        }

        IsVowDue = false;
        if (kind is not { } chosen)
        {
            _vowPostponedUntil = Time.Day + Rules.Vow.DaysAfterNo;
            return CommandResult.Ok;
        }

        Vow = new Vow(chosen, Time.TotalMinutes, Founder.Id, PlaceFor(chosen));
        React(chosen, Rules.Vow.Trust, Rules.Vow.TrustOfTouched);
        Report(new GameEvent(EventKind.VowMade, Time.TotalMinutes, Founder.Id));
        return CommandResult.Ok;
    }

    private void UpdateVow()
    {
        if (Vow is { State: VowState.Standing, Kind: VowKind.Table } && _people.Exists(p => p.DeathCause == NeedKind.Food && p.DiedAt >= Vow.Minute && DoesHungerBreakVow(p)))
        {
            BreakVow(VowKind.Table);
        }

        if (Vow is { State: VowState.Standing, Kind: VowKind.Forest, IsAdapted: true } && StandingTrees < VowTreeFloor)
        {
            BreakVow(VowKind.Forest);
        }

        if (IsVowDue && VowOptions.Count == 0)
        {
            IsVowDue = false;
        }

        if (Vow is null && !IsVowDue && Time.Hour == Rules.Vow.Hour && Time.Minute == 0 && Time.Day >= _vowPostponedUntil
            && SettledDay is { } founded && Time.Day - founded >= Rules.Vow.DaysSettled && !DoesVowWaitForBoard(Time.Day - founded)
            && IsFireLit && !IsRaining && EveningShortage is null && PendingDilemma is null && PendingSuccession is null && VowOptions.Count > 1)
        {
            IsVowDue = true;
        }

        UpdateHeirloom();
    }

    /// <summary>A palavra deixou de valer, por uma escolha ou pelo que aconteceu.</summary>
    private void BreakVow(VowKind kind)
    {
        if (Vow is not { State: VowState.Standing } vow || vow.Kind != kind)
        {
            return;
        }

        Vow = vow with { State = VowState.Broken, BrokenAt = Time.TotalMinutes };
        React(kind, -Rules.Vow.BrokenTrust, -Rules.Vow.BrokenTrustOfTouched);
        Report(new GameEvent(EventKind.VowBroken, Time.TotalMinutes, Founder.Id));
    }

    private void React(VowKind kind, int amount, int amountOfTouched)
    {
        foreach (var person in _people.Where(p => p.IsAlive && !p.IsFounder && HasMood(p)))
        {
            ChangeTrust(person, IsTouchedBy(person, kind) ? amountOfTouched : amount);
        }
    }

    /// <summary>Onde a promessa se entende: junto da mata, do casco, da praia ou do fogo.</summary>
    private GridPosition PlaceFor(VowKind kind)
    {
        GridPosition near = kind switch
        {
            VowKind.Forest => _nodes.Where(n => n is { Kind: NodeKind.Tree, Amount: > 0 }).Select(n => n.Position)
                .OrderBy(p => p.DistanceTo(Camp)).ThenBy(p => p.Y).ThenBy(p => p.X).DefaultIfEmpty(Camp).First(),
            VowKind.Wreck => Wreck!.Position,
            VowKind.OpenDoor => _scenario?.Arrival.VisitorShore ?? Camp,
            _ => Camp,
        };
        return FreePlaceNear(near);
    }

    private GridPosition FreePlaceNear(GridPosition near) =>
        Map.Positions()
            .Where(c => IsFree(c) && !HasDiscoveryAt(c) && c.DistanceTo(Camp) >= 2)
            // Encostada em uma construção, a tábua some atrás dela.
            .OrderBy(c => c.DistanceTo(near) + (IsBesideBuilding(c) ? 3 : 0)).ThenBy(c => IsTrail(c)).ThenBy(c => c.DistanceTo(Camp)).ThenBy(c => c.Y).ThenBy(c => c.X)
            .First(c => Pathfinder.Find(Map, Camp, p => p == c) is not null);

    private bool IsBesideBuilding(GridPosition cell) => _buildings.Exists(b => b.Position.DistanceTo(cell) <= 1);

    /// <summary>Uma unidade a menos no casco: anota quem trabalhou e, na última, que ele se foi.</summary>
    private void RecordWreckWork(Person person, ResourceNode node)
    {
        if (!WreckRecord.Workers.Contains(person.Id))
        {
            WreckRecord = WreckRecord with { Workers = [.. WreckRecord.Workers, person.Id] };
        }

        LoosenProw(person, node);
        if (node.Amount == 0)
        {
            WreckRecord = WreckRecord with { IsBreaking = false, GoneAt = Time.TotalMinutes };
            Report(new GameEvent(EventKind.WreckGone, Time.TotalMinutes, person.Id));
        }
    }

    /// <summary>Com a ordem dada, poucas mãos de cada vez tiram as tábuas; os outros seguem na mata.</summary>
    private ResourceNode? WreckToBreak(Person person) =>
        WreckRecord.IsBreaking && Wreck is { Amount: > 0 } wreck && HasRoomFor(person, wreck)
        && _people.Count(p => p != person && p.Order is { Kind: OrderKind.Gather } order && order.TargetId == wreck.Id) < Rules.Vow.WreckHands
            ? wreck : null;
}
