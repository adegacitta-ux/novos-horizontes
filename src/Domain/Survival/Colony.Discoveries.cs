using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>
/// A história do barco e da ilha, revelada pelo que acontece na partida. Nada aqui para o tempo nem pede resposta: cada
/// descoberta fica em um objeto, em uma conversa junto do fogo e na crônica.
/// </summary>
public sealed partial class Colony
{
    private readonly List<Discovery> _discoveries = [];

    /// <summary>Na ordem em que apareceram, contando as que ninguém viu ainda.</summary>
    public IReadOnlyList<Discovery> Discoveries => _discoveries;

    /// <summary>A descoberta desse tipo, só depois de alguém a ver ou contar.</summary>
    public Discovery? Known(DiscoveryKind kind) => _discoveries.Find(d => d.Kind == kind && d.FoundAt is not null);

    private Discovery? DiscoveryOf(DiscoveryKind kind) => _discoveries.Find(d => d.Kind == kind);

    /// <summary>O passado só existe em partidas que começaram no naufrágio.</summary>
    public ScenarioPast? Past => Wreck is null ? null : _scenario?.Past;

    private bool HasDiscoveryAt(GridPosition cell) => _discoveries.Exists(d => d.HasObject && d.Place == cell);

    /// <summary>A tábua antiga está fincada, e nada se ergue em cima dela. O resto sai do caminho de uma obra.</summary>
    private bool IsBoardAt(GridPosition cell) => DiscoveryOf(DiscoveryKind.OldBoard)?.Place == cell;

    /// <summary>O que se guarda junto do fogo muda de lugar quando alguém planta ali ou constrói ali e ao lado, onde ficaria escondido.</summary>
    private void ClearTheWay()
    {
        for (var i = 0; i < _discoveries.Count; i++)
        {
            var thing = _discoveries[i];
            if (thing.HasObject && thing.Kind != DiscoveryKind.OldBoard && thing.Place != Wreck?.Position
                && (!IsFree(thing.Place) || IsBesideBuilding(thing.Place))
                && FreePlaceNear(thing.Place) is var better && (!IsFree(thing.Place) || !IsBesideBuilding(better)))
            {
                _discoveries[i] = thing with { Place = better };
            }
        }
    }

    private void UpdateDiscoveries()
    {
        if (Past is not { } past || Mission is MissionStage.Landing or MissionStage.Camping)
        {
            return;
        }

        BringPaper();
        KeepProwBoard();

        // Uma obra já muda as coisas de lugar na hora; aqui é só a muda que nasce em cima. A cada minuto, a busca por um lugar livre pesava.
        if (Time.Minute == 0)
        {
            ClearTheWay();
        }

        // Uma por dia: cada uma merece ser lida e comentada antes da próxima.
        if (!_discoveries.Exists(d => new GameTime(d.Minute).Day == Time.Day || (d.FoundAt is { } at && new GameTime(at).Day == Time.Day)))
        {
            RevealCrates(past);
            RevealOldName();
            UncoverBoard();
        }

        foreach (var found in _discoveries.Where(d => d.FoundAt is null).ToList())
        {
            if (_people.Find(p => p is { IsAlive: true, StepTarget: null } && CanWork(p) && p.Position.DistanceTo(found.Place) <= 1) is { } finder)
            {
                Reveal(found with { PersonId = finder.Id });
            }
        }
    }

    /// <summary>Quem foi acolhido traz o papel até o fogo. Partidas em que isso já tinha acontecido não ganham um.</summary>
    private void BringPaper()
    {
        if (DiscoveryOf(DiscoveryKind.Paper) is null
            && _decisions.Find(d => d.Choice == DilemmaChoice.Welcome) is { } welcome && Time.TotalMinutes - welcome.Minute <= GameTime.MinutesPerDay
            && _people.Find(p => p is { IsAlive: true, StepTarget: null } && IsFromOutside(p) && p.Position.DistanceTo(Camp) <= 2 && _scenario!.Castaways.Any(c => c.Name == p.Name)) is { } bearer)
        {
            Reveal(new Discovery(DiscoveryKind.Paper, Time.TotalMinutes, FreePlaceNear(Camp), PersonId: bearer.Id));
        }
    }

    /// <summary>Quem recebeu só comida deixa o papel em troca; quem foi mandado embora o esquece na areia.</summary>
    private void LeavePaper(DilemmaChoice choice)
    {
        if (Past is null || DiscoveryOf(DiscoveryKind.Paper) is not null)
        {
            return;
        }

        if (choice == DilemmaChoice.GiveFood)
        {
            Reveal(new Discovery(DiscoveryKind.Paper, Time.TotalMinutes, FreePlaceNear(Camp), PersonId: Founder.Id));
        }
        else
        {
            _discoveries.Add(new Discovery(DiscoveryKind.Paper, Time.TotalMinutes, FreePlaceNear(Shore)));
        }
    }

    /// <summary>Com parte do casco desmontada, a tábua da proa se solta, e quem trabalhava nela lê o que há por baixo.</summary>
    private void LoosenProw(Person person, ResourceNode wreck)
    {
        if (Past is not null && DiscoveryOf(DiscoveryKind.OldName) is not { FoundAt: not null } && IsProwLoose(wreck))
        {
            Reveal(new Discovery(DiscoveryKind.OldName, Time.TotalMinutes, FreePlaceNear(Camp), PersonId: person.Id));
        }
    }

    private bool IsProwLoose(ResourceNode wreck) =>
        wreck.Amount * 100 <= Rules.Nodes[NodeKind.Wreck].Capacity * (100 - Rules.Discoveries.ProwLoosePercent);

    /// <summary>O casco pode acabar, mas o nome não: a tábua da proa vai para junto do fogo.</summary>
    private void KeepProwBoard()
    {
        if (Wreck is { } wreck && IsProwLoose(wreck) && _discoveries.FindIndex(d => d.Kind == DiscoveryKind.OldName && d.Place == wreck.Position) is var index and >= 0)
        {
            _discoveries[index] = _discoveries[index] with { Place = FreePlaceNear(Camp) };
        }
    }

    /// <summary>O primeiro inverno gastou a tinta: na primavera o nome antigo está à vista, para quem passar.</summary>
    private void RevealOldName()
    {
        if (DiscoveryOf(DiscoveryKind.OldName) is null && Time.Day > Rules.DaysPerYear && Wreck is { Amount: > 0 } wreck && !IsNight)
        {
            _discoveries.Add(new Discovery(DiscoveryKind.OldName, Time.TotalMinutes, wreck.Position));
        }
    }

    /// <summary>
    /// Depois da noite mais fria, quem carregou os caixotes conta o que calou. Se essa pessoa já não está aqui, um dos
    /// caixotes aparece na praia, com a letra dela.
    /// </summary>
    private void RevealCrates(ScenarioPast past)
    {
        if (DiscoveryOf(DiscoveryKind.Crates) is not null || ColdNight is not { EndedAt: not null })
        {
            return;
        }

        if (_people.Find(p => p.IsAlive && IsFromOutside(p) && p.Name == past.Loader) is not { } loader)
        {
            if (!IsNight)
            {
                _discoveries.Add(new Discovery(DiscoveryKind.Crates, Time.TotalMinutes, FreePlaceNear(Wreck!.Position)));
            }
        }
        else if (IsEvening && !IsStoryTime && IsAtLeisure(loader)
            && _people.Where(p => p != loader && p.IsAlive && CanWork(p) && IsAtLeisure(p))
                .OrderByDescending(p => BondBetween(loader, p)?.Affinity ?? 0).ThenBy(p => p.Id).FirstOrDefault() is { } listener)
        {
            Reveal(new Discovery(DiscoveryKind.Crates, Time.TotalMinutes, loader.Position, PersonId: loader.Id, OtherId: listener.Id, IsTold: true));
        }
    }

    /// <summary>Com a vila assentada, quem colhe longe do fogo afasta as folhas e acha a tábua de quem viveu aqui antes.</summary>
    private void UncoverBoard()
    {
        if (DiscoveryOf(DiscoveryKind.OldBoard) is not null || !IsSettlement || IsNight || SettledDay is not { } founded || Time.Day <= founded)
        {
            return;
        }

        foreach (var person in _people.Where(p => p is { IsAlive: true, StepTarget: null, Order.Kind: OrderKind.Gather } && p.Position.DistanceTo(Camp) >= Rules.Discoveries.BoardFromCamp))
        {
            if (_nodes.Find(n => n.Id == person.Order!.TargetId) is { Kind: NodeKind.Tree or NodeKind.BerryBush } node && node.Position.DistanceTo(person.Position) <= 1
                && FreeCellsAround(person.Position, person)
                    .Where(c => IsFree(c) && !IsTrail(c) && !_buildings.Exists(b => b.Position.DistanceTo(c) <= 1))
                    .OrderByDescending(c => c.DistanceTo(Camp)).ThenBy(c => c.Y).ThenBy(c => c.X)
                    .Cast<GridPosition?>().FirstOrDefault() is { } place)
            {
                Reveal(new Discovery(DiscoveryKind.OldBoard, Time.TotalMinutes, place, PersonId: person.Id));
                return;
            }
        }
    }

    private int? SettledDay => _chronicle.Find(e => e.Kind == ChronicleKind.SettlementFounded) is { } founded ? new GameTime(founded.Minute).Day : null;

    /// <summary>A vila ouve quem veio antes e só depois fala do que deixar. A espera tem limite.</summary>
    private bool DoesVowWaitForBoard(int settledDays) =>
        Past is not null && Known(DiscoveryKind.OldBoard) is null && settledDays < Rules.Vow.DaysSettled + Rules.Discoveries.VowWaitsDays;

    /// <summary>Marca como vista. Quem achou para um instante diante do objeto.</summary>
    private void Reveal(Discovery discovery)
    {
        var found = discovery with { FoundAt = Time.TotalMinutes };
        var index = _discoveries.FindIndex(d => d.Kind == found.Kind);
        if (index < 0)
        {
            _discoveries.Add(found);
        }
        else
        {
            _discoveries[index] = found;
        }

        if (!found.IsTold && FindPerson(found.PersonId!.Value) is { StepTarget: null } finder && finder.Position.DistanceTo(found.Place) == 1)
        {
            Pause(finder, GestureKind.Found, found.Place);
        }

        Report(new GameEvent(EventKind.Discovered, Time.TotalMinutes, found.PersonId, OtherId: found.OtherId, Discovery: found.Kind));
    }

    /// <summary>Manda quem lidera ver de perto algo que ainda não se sabe o que é.</summary>
    public CommandResult LookWithFounder(DiscoveryKind kind)
    {
        if (DiscoveryOf(kind) is not { HasObject: true } thing)
        {
            return CommandResult.InvalidTarget;
        }

        return Founder.Position.DistanceTo(thing.Place) <= 1 ? CommandResult.Ok
            : WayBeside(Founder, thing.Place) is { Cell: { } cell } ? MoveFounder(cell)
            : CommandResult.Unreachable;
    }

    /// <summary>Quem passa perto de algo que ninguém viu vai olhar. Depois de um tempo, alguém sem trabalho vai de propósito.</summary>
    private bool GoLook(Person person)
    {
        if (_discoveries.Count == 0 || !IsOnOwn(person) || !CanWork(person) || IsNight || IsRaining || IsGathering || person.Cargo is not null || ShouldStayHome(person))
        {
            return false;
        }

        if (WantsToSeeBoard(person) is { } board)
        {
            return GoBeside(person, board.Place, () => RecogniseName(person, board.Place));
        }

        if (WantsToSeeProof(person) is { } proof)
        {
            return GoBeside(person, proof.Place, () => UncoverTale(person, proof.Place));
        }

        foreach (var thing in _discoveries.Where(d => d.FoundAt is null))
        {
            var isNear = person.Position.DistanceTo(thing.Place) <= Rules.Discoveries.SeesWithin;
            var isSought = person.Order is null && Time.TotalMinutes - thing.Minute >= Rules.Discoveries.DaysUntilSought * (long)GameTime.MinutesPerDay;
            if ((isNear || isSought) && !_people.Exists(p => p != person && p.Order is { Kind: OrderKind.Move, Cell: { } cell } && cell.DistanceTo(thing.Place) <= 1))
            {
                return GoBeside(person, thing.Place, null);
            }
        }

        return false;
    }

    /// <summary>Manda a pessoa para junto do lugar. Verdadeiro só quando ela já estava lá e parou para olhar.</summary>
    private bool GoBeside(Person person, GridPosition place, Action? onArrival)
    {
        if (person.Position.DistanceTo(place) <= 1)
        {
            onArrival?.Invoke();
            return onArrival is not null;
        }

        if (person.Order is not { Kind: OrderKind.Move } && WayBeside(person, place) is { } way)
        {
            person.SetOrder(way);
        }

        return false;
    }

    /// <summary>Quem procura alguém que embarcou anos antes, de visita ou já morando aqui, vai ler os nomes da tábua.</summary>
    private Discovery? WantsToSeeBoard(Person person) =>
        Past is { } past && person.Name == past.Seeker && IsFromOutside(person) && DiscoveryOf(DiscoveryKind.Brother) is null ? Known(DiscoveryKind.OldBoard) : null;

    private void RecogniseName(Person person, GridPosition place) =>
        Reveal(new Discovery(DiscoveryKind.Brother, Time.TotalMinutes, place, PersonId: person.Id));
}
