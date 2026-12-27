using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>Um passo entre duas células vizinhas. Sem <c>To</c>, a pessoa está parada; <c>After</c> é a célula que vem depois, se ela já sabe.</summary>
public readonly record struct Step(GridPosition From, GridPosition? To, GridPosition? After, float Progress);

/// <summary>Por onde se entra em casa e se sai dela, e em que ponto do passo cada pessoa está.</summary>
public sealed partial class Colony
{
    /// <summary>
    /// O passo que a pessoa dá neste instante. Na trilha ele pode acabar no meio do minuto: ela já segue para a célula seguinte,
    /// em vez de esperar parada pelo minuto que vem.
    /// </summary>
    public Step StepAt(Person person, float minuteFraction)
    {
        if (person.StepTarget is not { } target)
        {
            return new Step(person.Position, null, null, 0f);
        }

        var path = person.Path;
        var left = person.StepElapsed + (minuteFraction * StepUnitsPerMinute) - StepLength(person.Position, target);
        return left <= 0f || path.Count == 0 || IsFendingWolf(person)
            ? new Step(person.Position, target, path.Count > 0 ? path[0] : null, StepProgress(person, minuteFraction))
            : new Step(target, path[0], path.Count > 1 ? path[1] : null, Math.Clamp(left / StepLength(target, path[0]), 0f, 1f));
    }

    /// <summary>A célula diante da porta de uma moradia; nulo se algo a tampa, e então se entra por qualquer lado.</summary>
    public GridPosition? DoorstepOf(Building home)
    {
        var step = new GridPosition(home.Position.X + 1, home.Position.Y);
        return home is { Kind: BuildingKind.Tent, IsComplete: true } && Pathfinder.IsWalkable(Map, step) && !IsAvoided(step) ? step : null;
    }

    /// <summary>
    /// Quem é levado pelo teclado para nas construções e na fogueira. Pisa só na roda de conversa e na lavoura, entra em casa
    /// pela porta e sempre pode sair de onde está.
    /// </summary>
    private bool IsBlocked(Person person, GridPosition cell) =>
        IsAvoided(cell) && !(BuildingAt(cell) is { } building
            && (building.Kind is BuildingKind.Benches or BuildingKind.Field || building == BuildingAt(person.Position) || (building == TentOf(person) && (DoorstepOf(building) ?? person.Position) == person.Position)));

    /// <summary>O caminho até um lugar. Quem está em casa sai pela porta, e quem volta entra por ela.</summary>
    private List<GridPosition>? PathTo(GridPosition start, GridPosition target, Func<GridPosition, bool> isGoal, Func<GridPosition, bool> isAvoided)
    {
        if (isGoal(start))
        {
            return [];
        }

        var exit = BuildingAt(start) is { } left ? DoorstepOf(left) : null;
        var from = exit ?? start;
        var entry = isGoal(target) && BuildingAt(target) is { } home && home.Position == target ? DoorstepOf(home) : null;

        // Com a porta cercada, entra-se por qualquer lado.
        var path = entry is { } door ? Find(p => p == door, p => p == target || isAvoided(p)) : null;
        entry = path is null ? null : entry;
        path ??= Find(isGoal, isAvoided);
        if (path is null)
        {
            return null;
        }

        if (exit is { } first)
        {
            path.Insert(0, first);
        }

        if (entry is not null)
        {
            path.Add(target);
        }

        return path;

        List<GridPosition>? Find(Func<GridPosition, bool> isEnd, Func<GridPosition, bool> isClosed) => Pathfinder.Find(Map, from, isEnd, IsTrail, isClosed);
    }
}
