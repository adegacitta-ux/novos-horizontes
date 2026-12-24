using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

public sealed partial class Colony
{
    /// <summary>Direção mantida pelo jogador. É entrada, não estado: não vai para o save.</summary>
    private GridPosition _heading;

    private enum Travel
    {
        Arrived,
        OnTheWay,
        Blocked,
    }

    /// <summary>Avança um minuto de jogo.</summary>
    public void Tick()
    {
        if (IsOver)
        {
            return;
        }

        Time = Time.Next();
        ReportChallenges();
        RegrowNodes();
        foreach (var person in _people)
        {
            if (person.IsAlive)
            {
                UpdateNeeds(person);
            }

            if (person.IsAlive)
            {
                Act(person);
            }
        }
    }

    /// <summary>Minutos para andar entre células vizinhas.</summary>
    public int StepMinutes(GridPosition from, GridPosition to) =>
        Math.Max(1, Pathfinder.StepCost(from, to) * Rules.MinutesPerStraightStep / 2);

    private void ReportChallenges()
    {
        foreach (var need in Enum.GetValues<NeedKind>().Where(n => Rules.Needs[n].StartDay > 1))
        {
            if (Time.TotalMinutes == NoticeMinute(need))
            {
                Report(new GameEvent(EventKind.ChallengeAnnounced, Time.TotalMinutes, Need: need));
            }
            else if (Time.TotalMinutes == StartMinute(need))
            {
                Report(new GameEvent(EventKind.ChallengeStarted, Time.TotalMinutes, Need: need));
            }
        }
    }

    private void RegrowNodes()
    {
        foreach (var node in _nodes)
        {
            var rule = Rules.Nodes[node.Kind];
            if (rule.RegrowMinutes == 0 || node.Amount >= rule.Capacity)
            {
                node.RegrowProgress = 0;
            }
            else if (++node.RegrowProgress >= rule.RegrowMinutes)
            {
                node.RegrowProgress = 0;
                node.Amount++;
            }
        }
    }

    private void UpdateNeeds(Person person)
    {
        foreach (var kind in Enum.GetValues<NeedKind>().Where(IsNeedActive))
        {
            var rule = Rules.Needs[kind];
            var change = kind != NeedKind.Shelter || (IsNight && !IsSheltered(person))
                ? -rule.LossPerMinute
                : rule.RecoveryPerMinute;
            var need = person.GetNeed(kind);
            var value = Math.Clamp(need.Value + change, 0, GameRules.Full);
            if (value < rule.ConsumeBelow && kind != NeedKind.Shelter && TryConsume(person, ResourceFor(kind)))
            {
                value = Math.Min(value + rule.RestoredPerUnit, GameRules.Full);
            }

            person.Needs[kind] = new Need(value, value == 0 ? need.MinutesEmpty + 1 : 0);
        }

        UpdateHealth(person);
    }

    private void UpdateHealth(Person person)
    {
        var empty = person.Needs.Where(n => n.Value.Value == 0).ToList();
        if (empty.Count > 0)
        {
            person.Health = Math.Max(0, person.Health - (empty.Count * Rules.Health.LossPerMinute));
            if (person.Health == 0)
            {
                // A causa é a necessidade que ficou zerada por mais tempo.
                person.DeathCause = empty.MaxBy(n => n.Value.MinutesEmpty).Key;
                person.SetOrder(null);
                person.StepTarget = null;
                Report(new GameEvent(EventKind.PersonDied, Time.TotalMinutes, person.Id, person.DeathCause));
            }
        }
        else if (person.Needs.Values.All(n => n.Value > Rules.Health.RecoverAbove))
        {
            person.Health = Math.Min(GameRules.Full, person.Health + Rules.Health.RecoveryPerMinute);
        }
    }

    /// <summary>Usa o estoque comum ou, na falta dele, o que a própria pessoa carrega.</summary>
    private bool TryConsume(Person person, ResourceKind resource)
    {
        if (_stock[resource] > 0)
        {
            _stock[resource]--;
            return true;
        }

        if (person.Cargo is { } cargo && cargo.Resource == resource)
        {
            person.Cargo = cargo.Amount > 1 ? cargo with { Amount = cargo.Amount - 1 } : null;
            return true;
        }

        return false;
    }

    private bool IsSheltered(Person person) =>
        person.Order is { Kind: OrderKind.Rest } order
        && _buildings.Find(b => b.Id == order.TargetId) is { } shelter
        && shelter.Position == person.Position;

    private void Act(Person person)
    {
        if (person.StepTarget is { } target)
        {
            if (++person.StepElapsed < StepMinutes(person.Position, target))
            {
                return;
            }

            person.Position = target;
            person.StepTarget = null;
            person.StepElapsed = 0;
        }

        if (person.IsFounder && _heading != default)
        {
            Steer(person);
            return;
        }

        if (!person.IsFounder && IsNight && person.Order is { Kind: not (OrderKind.Rest or OrderKind.Move) })
        {
            person.SetOrder(null);
        }

        if (person.Order is null)
        {
            person.SetOrder(ChooseOrder(person));
        }

        if (person.Order is { } order && !Execute(person, order))
        {
            person.SetOrder(null);
        }
    }

    private void Steer(Person person)
    {
        // Encostado em um obstáculo na diagonal, desliza ao longo dele.
        var from = person.Position;
        GridPosition[] options =
        [
            new(from.X + _heading.X, from.Y + _heading.Y),
            new(from.X + _heading.X, from.Y),
            new(from.X, from.Y + _heading.Y),
        ];
        foreach (var option in options)
        {
            if (option != from && Pathfinder.CanStep(Map, from, option))
            {
                person.StepTarget = option;
                return;
            }
        }
    }

    private Order? ChooseOrder(Person person)
    {
        if (IsNight && (IsNeedActive(NeedKind.Shelter) || !person.IsFounder))
        {
            var shelter = _buildings
                .Where(b => FreeBeds(b, person) > 0)
                .OrderBy(b => b.Position.DistanceTo(person.Position))
                .FirstOrDefault();
            if (shelter is not null)
            {
                return new Order(OrderKind.Rest, TargetId: shelter.Id);
            }

            return person.IsFounder || person.Position == Camp ? null : new Order(OrderKind.Move, Camp);
        }

        if (person.IsFounder)
        {
            return null;
        }

        return person.Assignment switch
        {
            Assignment.Water => ChooseGathering(person, ResourceKind.Water),
            Assignment.Food => ChooseGathering(person, ResourceKind.Food),
            Assignment.Wood => ChooseGathering(person, ResourceKind.Wood),
            Assignment.Build => Nearest(person, _buildings.Where(b => !b.IsComplete), b => b.Position) is { } site
                ? new Order(OrderKind.Build, TargetId: site.Id)
                : null,
            _ => null,
        };
    }

    private Order? ChooseGathering(Person person, ResourceKind resource)
    {
        if (person.Cargo is { } cargo && (cargo.Resource != resource || cargo.Amount >= Rules.CarryCapacity))
        {
            return _stock[cargo.Resource] < StorageCapacity ? new Order(OrderKind.Deposit) : null;
        }

        if (_stock[resource] >= StorageCapacity)
        {
            return null;
        }

        var sources = _nodes.Where(n => Rules.Nodes[n.Kind].Resource == resource && !IsEmpty(n));
        if (Nearest(person, sources, n => n.Position) is { } node)
        {
            return new Order(OrderKind.Gather, TargetId: node.Id);
        }

        return person.Cargo is null ? null : new Order(OrderKind.Deposit);
    }

    /// <summary>O alvo com o caminho mais curto a partir da pessoa, entre os alcançáveis.</summary>
    private T? Nearest<T>(Person person, IEnumerable<T> targets, Func<T, GridPosition> positionOf)
        where T : class
    {
        var byPosition = targets.ToDictionary(positionOf);
        if (byPosition.Count == 0)
        {
            return null;
        }

        T? found = null;
        Pathfinder.Find(Map, person.Position, cell =>
        {
            for (var y = cell.Y - 1; y <= cell.Y + 1 && found is null; y++)
            {
                for (var x = cell.X - 1; x <= cell.X + 1 && found is null; x++)
                {
                    byPosition.TryGetValue(new GridPosition(x, y), out found);
                }
            }

            return found is not null;
        });
        return found;
    }

    /// <summary>Lugares livres para a pessoa. Os demais deixam um lugar para o fundador, se ele ainda não tem.</summary>
    private int FreeBeds(Building building, Person person)
    {
        if (!building.IsComplete)
        {
            return 0;
        }

        var free = Beds(building) - _people.Count(p => p != person && RestsIn(p, building));
        if (person.IsFounder || Founder.Order?.Kind == OrderKind.Rest)
        {
            return free;
        }

        var totalFree = _buildings.Where(b => b.IsComplete).Sum(Beds)
            - _people.Count(p => p != person && p.Order?.Kind == OrderKind.Rest);
        return totalFree > 1 ? free : 0;

        int Beds(Building b) => Rules.Buildings[b.Kind].ShelterCapacity;
        static bool RestsIn(Person p, Building b) =>
            p.Order is { Kind: OrderKind.Rest } order && order.TargetId == b.Id;
    }

    /// <summary>Executa um minuto da ordem. Devolve falso quando ela terminou ou não pode continuar.</summary>
    private bool Execute(Person person, Order order) => order.Kind switch
    {
        OrderKind.Move => order.Cell is { } cell && TravelTo(person, cell, 0) == Travel.OnTheWay,
        OrderKind.Gather => Gather(person, order),
        OrderKind.Deposit => Deposit(person) == Travel.OnTheWay,
        OrderKind.Build => Build(person, order),
        OrderKind.Rest => Rest(person, order),
        _ => false,
    };

    private bool Gather(Person person, Order order)
    {
        if (_nodes.Find(n => n.Id == order.TargetId) is not { } node)
        {
            return false;
        }

        var rule = Rules.Nodes[node.Kind];
        if (person.Cargo is { } cargo
            && (cargo.Resource != rule.Resource || cargo.Amount >= Rules.CarryCapacity || IsEmpty(node)))
        {
            // Com o estoque cheio, a carga fica com a pessoa e a ordem termina.
            var delivery = Deposit(person);
            return delivery == Travel.OnTheWay || (delivery == Travel.Arrived && person.Cargo is null);
        }

        if (IsEmpty(node))
        {
            return false;
        }

        var travel = TravelTo(person, node.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (++person.GatherProgress >= rule.MinutesPerUnit)
        {
            person.GatherProgress = 0;
            person.Cargo = new Cargo(rule.Resource, (person.Cargo?.Amount ?? 0) + 1);
            if (!IsInfinite(node) && --node.Amount == 0)
            {
                Report(new GameEvent(EventKind.NodeDepleted, Time.TotalMinutes, person.Id, Node: node.Kind));
            }
        }

        return true;
    }

    private Travel Deposit(Person person)
    {
        if (person.Cargo is not { } cargo)
        {
            return Travel.Arrived;
        }

        var storehouse = _buildings
            .Where(b => b.IsComplete && Rules.Buildings[b.Kind].StorageBonus > 0)
            .Select(b => b.Position)
            .Append(Camp)
            .MinBy(p => p.DistanceTo(person.Position));
        var travel = TravelTo(person, storehouse, 1);
        if (travel == Travel.Arrived)
        {
            var left = cargo.Amount - AddToStock(cargo.Resource, cargo.Amount);
            person.Cargo = left > 0 ? cargo with { Amount = left } : null;
        }

        return travel;
    }

    private bool Build(Person person, Order order)
    {
        if (_buildings.Find(b => b.Id == order.TargetId) is not { IsComplete: false } site)
        {
            return false;
        }

        var travel = TravelTo(person, site.Position, 1);
        if (travel != Travel.Arrived)
        {
            return travel == Travel.OnTheWay;
        }

        if (++site.WorkDone < Rules.Buildings[site.Kind].WorkMinutes)
        {
            return true;
        }

        site.IsComplete = true;
        Report(new GameEvent(EventKind.BuildingCompleted, Time.TotalMinutes, Building: site.Kind));
        return false;
    }

    private bool Rest(Person person, Order order)
    {
        if (_buildings.Find(b => b.Id == order.TargetId) is not { } shelter)
        {
            return false;
        }

        // De dia a ordem termina na chegada; à noite, dura até amanhecer.
        var travel = TravelTo(person, shelter.Position, 0);
        return travel == Travel.OnTheWay || (travel == Travel.Arrived && IsNight);
    }

    private Travel TravelTo(Person person, GridPosition target, int reach)
    {
        if (person.Position.DistanceTo(target) <= reach)
        {
            person.ClearPath();
            return Travel.Arrived;
        }

        if (person.PathTarget != target || person.Path.Count == 0)
        {
            if (Pathfinder.Find(Map, person.Position, p => p.DistanceTo(target) <= reach) is not { } path)
            {
                return Travel.Blocked;
            }

            person.Path = path;
            person.PathTarget = target;
        }

        person.StepTarget = person.Path[0];
        person.Path.RemoveAt(0);
        return Travel.OnTheWay;
    }
}
