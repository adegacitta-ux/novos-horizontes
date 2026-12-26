using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Domain.Survival;

/// <summary>A roda de conversa ocupa mais do que a mesa: os bancos, e quem se senta, enchem as oito células em volta.</summary>
public sealed partial class Colony
{
    /// <summary>Até onde uma roda encostada no armazém pode ser levada ao abrir uma partida antiga.</summary>
    private const int CircleMoveLimit = 6;

    /// <summary>Os lados da mesa, em relação a ela; cada um tem um banco.</summary>
    public static IReadOnlyList<GridPosition> BenchSides { get; } = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];

    /// <summary>Se o banco deste lado da mesa cabe. Em partidas antigas, outra construção pode estar no lugar dele.</summary>
    public bool HasBench(GridPosition table, GridPosition side)
    {
        var cell = new GridPosition(table.X + side.X, table.Y + side.Y);
        return IsSeatable(cell) && !_buildings.Exists(b => b.Kind == BuildingKind.Storehouse
            && (IsYardOf(b.Position, cell) || (b.Position.DistanceTo(table) <= 1 && b.Position.DistanceTo(cell) <= 1)));
    }

    /// <summary>Se a célula é um lugar de sentar da roda pronta.</summary>
    public bool IsBenchSeat(GridPosition cell)
    {
        if (LeisureCircle is not { } circle || cell.DistanceTo(circle.Position) != 1 || !IsSeatable(cell))
        {
            return false;
        }

        // Quem está no canto se senta na ponta do banco vizinho.
        var (dx, dy) = (cell.X - circle.Position.X, cell.Y - circle.Position.Y);
        var side = (dx, dy) switch
        {
            (1, -1) => new GridPosition(0, -1),
            (1, 1) => new GridPosition(1, 0),
            (-1, 1) => new GridPosition(0, 1),
            (-1, -1) => new GridPosition(-1, 0),
            _ => new GridPosition(dx, dy),
        };
        return HasBench(circle.Position, side);
    }

    /// <summary>Se quem lidera está descansando em um banco da roda. De noite também, que ele só dorme na barraca.</summary>
    public bool IsFounderOnBench =>
        Founder is { IsAlive: true, Order: null, StepTarget: null } && _heading == default && IsBenchSeat(Founder.Position);

    /// <summary>Se a célula é a mesa da roda pronta ou um dos lugares dela.</summary>
    public bool IsCircleAt(GridPosition cell) => LeisureCircle?.Position == cell || IsBenchSeat(cell);

    /// <summary>Se a roda está fazendo efeito na pessoa agora, sentada ou de pé em volta.</summary>
    public bool IsAtCircle(Person person) =>
        LeisureCircle is not null && (person.IsFounder ? IsFounderOnBench : IsAtLeisure(person));

    /// <summary>Quem está na roda e, depois, quem vai a caminho de um lugar dela.</summary>
    public IReadOnlyList<Person> CircleGoers =>
        [.. _people.Concat(_visitors.Where(v => !IsAboard(v)))
            .Where(p => p.IsAlive && (IsAtCircle(p) || (p.Order is { Kind: OrderKind.Move, Cell: { } cell } && IsBenchSeat(cell))))
            .OrderBy(p => IsAtCircle(p) ? 0 : 1)];

    /// <summary>Leva quem lidera ao lugar livre mais perto do que foi clicado: um banco ou a mesa.</summary>
    private CommandResult SitWithFounder(GridPosition near)
    {
        var from = Founder.StepTarget ?? Founder.Position;
        var seats = Around(LeisurePosition)
            .Where(c => IsBenchSeat(c) && !IsTakenByOthers(Founder, c))
            .OrderBy(c => c.DistanceTo(near)).ThenBy(c => Math.Abs(c.X - near.X) + Math.Abs(c.Y - near.Y))
            .ThenBy(c => Math.Abs(c.X - from.X) + Math.Abs(c.Y - from.Y));
        foreach (var seat in seats)
        {
            if (GiveFounderOrder(new Order(OrderKind.Move, seat), seat, p => p == seat) is not CommandResult.Unreachable and var result)
            {
                return result;
            }
        }

        return CommandResult.NoSeat;
    }

    private bool IsSeatable(GridPosition cell) =>
        Pathfinder.IsWalkable(Map, cell) && cell != Camp && BuildingAt(cell) is null && NodeAt(cell) is null;

    private bool IsTakenByOthers(Person person, GridPosition cell) =>
        _people.Concat(_visitors).Any(p => p != person && p.IsAlive && (p.Position == cell || p.Order?.Cell == cell));

    private static IEnumerable<GridPosition> Around(GridPosition cell) =>
        BenchSeats.Select(s => new GridPosition(cell.X + s.X, cell.Y + s.Y));

    /// <summary>Se a roda e o armazém, com as pilhas dele, ficariam um em cima do outro.</summary>
    private static bool IsCircleAgainstStorehouse(GridPosition table, GridPosition storehouse) =>
        Around(table).Append(table).Any(c => c == storehouse || IsYardOf(storehouse, c));

    /// <summary>Antes, a regra só olhava os quatro lados da mesa, e a roda podia ficar dentro do armazém: ela vai para o lugar livre mais perto.</summary>
    private void MoveCircleOffStorehouse()
    {
        if (_buildings.Find(b => b.Kind == BuildingKind.Benches) is not { } circle
            || !_buildings.Exists(b => b.Kind == BuildingKind.Storehouse && IsCircleAgainstStorehouse(circle.Position, b.Position)))
        {
            return;
        }

        var index = _buildings.IndexOf(circle);
        _buildings.RemoveAt(index);
        var place = Map.Positions()
            .Where(c => c.DistanceTo(circle.Position) <= CircleMoveLimit)
            .OrderBy(c => c.DistanceTo(circle.Position))
            .ThenBy(c => Math.Abs(c.X - circle.Position.X) + Math.Abs(c.Y - circle.Position.Y)).ThenBy(c => c.DistanceTo(Camp))
            .Cast<GridPosition?>()
            .FirstOrDefault(c => CheckGround(BuildingKind.Benches, c!.Value) == CommandResult.Ok);
        circle.Position = place ?? circle.Position;
        _buildings.Insert(index, circle);
        if (_records.FindIndex(r => r.Id == circle.Id) is >= 0 and var record)
        {
            _records[record] = _records[record] with { Place = circle.Position };
        }
    }
}
