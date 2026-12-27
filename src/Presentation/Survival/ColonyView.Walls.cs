using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

public partial class ColonyView
{
    /// <summary>O chão que cada construção tampa, em células, a partir da dela. Medido nos modelos em 3D; nulo para o que se pisa.</summary>
    private static Rect2? SolidOf(Building b) => b.Kind switch
    {
        BuildingKind.Storehouse => new Rect2(-0.7f, -0.7f, 1.4f, 1.4f),
        BuildingKind.Tent when b.Stage != HomeStage.Tent || b.Rebuild is not null => new Rect2(-0.63f, -0.67f, 1.26f, 1.34f),
        BuildingKind.Tent => new Rect2(-0.53f, -0.45f, 1.06f, 0.9f),
        BuildingKind.Workbench => new Rect2(-0.43f, -0.27f, 0.86f, 0.53f),
        BuildingKind.Workshop => new Rect2(-0.43f, -0.5f, 0.8f, 1f),
        BuildingKind.Bank => new Rect2(-0.5f, -0.53f, 1f, 1.07f),
        BuildingKind.Market => new Rect2(0.05f, -0.48f, 0.38f, 0.96f),
        BuildingKind.Board => new Rect2(0f, -0.42f, 0.12f, 0.84f),
        BuildingKind.HenHouse or BuildingKind.PigPen => new Rect2(-0.47f, -0.47f, 1.94f, 1.94f),
        BuildingKind.Torch => new Rect2(-0.08f, -0.08f, 0.16f, 0.16f),
        _ => null,
    };

    /// <summary>Folga entre o corpo e a parede de quem passa, em células.</summary>
    private const float BodyRoom = 0.12f;

    /// <summary>Quanto se desvia do meio da célula de um tronco ou de uma pedra, em células.</summary>
    private const float TrunkRoom = 0.45f;

    /// <summary>Quanto se desvia do estoque e dos troncos da fogueira, e o espaço de cada volume, em células.</summary>
    private const float GoodsRoom = 0.55f;
    private const float LogRoom = 0.3f;

    /// <summary>Quanto cada um se afasta do meio do caminho, e quanto a volta corta a esquina, em células.</summary>
    private const float LaneWidth = 0.2f;
    private const float CornerCut = 0.22f;

    private const float ThingSize = 0.24f;

    /// <summary>Quanto se sai de cima de algo por segundo, em células.</summary>
    private const float StepAsideSpeed = 4f;

    /// <summary>O passo de agora: os desvios, em células, no começo e no fim dele, e a curva no meio.</summary>
    private readonly record struct Way(GridPosition From, GridPosition To, Vector2 Start, Vector2 End, Vector2 Curve);

    private readonly Dictionary<int, Way> _ways = [];

    /// <summary>Quanto o passo se afasta da linha reta, no mundo, para contornar troncos, pedras e quinas de construções.</summary>
    private Vector2 BendOf(Person person, Step step) =>
        _ways.TryGetValue(person.Id, out var way) && way.From == step.From && way.To == step.To
            ? OnWorld(way.Start.Lerp(way.End, step.Progress) + (way.Curve * Mathf.Sin(Mathf.Pi * step.Progress))) : Vector2.Zero;

    /// <summary>A cada passo novo, escolhe por que lado contornar o que está no caminho.</summary>
    private void FollowWay(Person person)
    {
        var hadWay = _ways.TryGetValue(person.Id, out var last);
        var step = _colony!.StepAt(person, _minuteFraction);
        if (step.To is not { } to || Arrival is not null)
        {
            if (hadWay)
            {
                // Quem para continua de onde o passo acabou, e daí se ajeita.
                _ways.Remove(person.Id);
                _offsets[person.Id] = _offsets.GetValueOrDefault(person.Id) + OnWorld(last.End);
            }

            return;
        }

        var from = step.From;
        if (!hadWay || last.From != from || last.To != to)
        {
            var start = hadWay && last.To == from ? last.End : OutOfTheGoods(from);
            if (!hadWay)
            {
                // Quem sai do meio do estoque sai para fora, e do ponto em que estava.
                _offsets[person.Id] = _offsets.GetValueOrDefault(person.Id) - OnWorld(start);
            }

            _ways[person.Id] = new Way(from, to, start, SideOf(person, from, to, step.After), CurveOf(from, to));
        }
    }

    /// <summary>De que lado passar pelo tronco ou pela pedra da próxima célula: por dentro da curva, ou sempre pelo mesmo lado.</summary>
    private Vector2 SideOf(Person person, GridPosition from, GridPosition to, GridPosition? afterwards)
    {
        var isBlocked = _colony!.NodeAt(to) is { Amount: > 0, Kind: NodeKind.Tree or NodeKind.Boulder } node && node.Stage is not (TreeStage.Stump or TreeStage.Seedling);
        if (!isBlocked && !Landscape.IsWindTree(to))
        {
            return OutOfTheGoods(to) is var aside && aside != Vector2.Zero ? aside : LaneOf(person, from, to, afterwards);
        }

        var ahead = new Vector2(to.X - from.X, to.Y - from.Y).Normalized();
        var next = afterwards is { } after ? new Vector2(after.X - to.X, after.Y - to.Y).Normalized() : ahead;
        var inner = next - ahead;
        return (inner.Length() > 0.1f ? inner.Normalized() : ahead.Orthogonal() * (person.Id % 2 == 0 ? 1 : -1)) * TrunkRoom;
    }

    /// <summary>
    /// Em campo aberto ninguém anda em cima de um trilho: cada um segue um pouco para o seu lado, e a volta se faz por dentro da curva.
    /// Junto de paredes, troncos e coisas do chão, vale o meio da célula.
    /// </summary>
    private Vector2 LaneOf(Person person, GridPosition from, GridPosition to, GridPosition? afterwards)
    {
        if (afterwards is not { } after || !IsOpenGround(to))
        {
            return Vector2.Zero;
        }

        var ahead = new Vector2(to.X - from.X, to.Y - from.Y).Normalized();
        var next = new Vector2(after.X - to.X, after.Y - to.Y).Normalized();
        var way = (ahead + next).Normalized();
        return ((next - ahead) * CornerCut) + (way.Orthogonal() * (Chance(person.Id, 0, 5) - 0.5f) * 2f * LaneWidth);
    }

    private bool IsOpenGround(GridPosition cell)
    {
        for (var y = -1; y <= 1; y++)
        {
            for (var x = -1; x <= 1; x++)
            {
                var near = new GridPosition(cell.X + x, cell.Y + y);
                if (near == _colony!.Camp || _colony.BuildingAt(near) is not null || !Pathfinder.IsWalkable(_colony.Map, near)
                    || ((x == 0 || y == 0) && _colony.NodeAt(near) is { Amount: > 0 }))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>De onde se guardam as coisas: os armazéns prontos ou, antes deles, a fogueira.</summary>
    private IEnumerable<GridPosition> GoodsCenters()
    {
        var warehouses = _colony!.Buildings.Where(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true }).Select(b => b.Position).ToList();
        return warehouses.Count > 0 ? warehouses : [_colony.Camp];
    }

    /// <summary>Nas células com coisas no chão, o lado de fora delas: o estoque fica na frente do armazém; os troncos, atrás da fogueira.</summary>
    private Vector2 OutOfTheGoods(GridPosition cell)
    {
        foreach (var center in GoodsCenters())
        {
            if ((cell.X - center.X, cell.Y - center.Y) is (0, 1) or (1, 0) or (1, 1))
            {
                // Na ponta, o estoque deixa mais espaço.
                return new Vector2(cell.X - center.X, cell.Y - center.Y) * (cell.X != center.X && cell.Y != center.Y ? LogRoom : GoodsRoom);
            }
        }

        var fromFire = new Vector2(cell.X - _colony!.Camp.X, cell.Y - _colony.Camp.Y);
        return _colony.IsFireBuilt && (fromFire == new Vector2(0f, -1f) || fromFire == new Vector2(-1f, 0f)) ? fromFire * LogRoom : Vector2.Zero;
    }

    /// <summary>Na diagonal entre dois lados do estoque ou da fogueira, a curva que passa por fora das coisas.</summary>
    private Vector2 CurveAroundGoods(GridPosition from, GridPosition to)
    {
        foreach (var center in GoodsCenters().Append(_colony!.Camp))
        {
            var (one, other) = (new Vector2(from.X - center.X, from.Y - center.Y), new Vector2(to.X - center.X, to.Y - center.Y));
            if (one.LengthSquared() == 1f && other.LengthSquared() == 1f)
            {
                var isStocked = one + other == Vector2.One;
                var isByTheLogs = center == _colony.Camp && _colony.IsFireBuilt && one.X + one.Y + other.X + other.Y <= 0f;
                if ((isStocked && GoodsCenters().Contains(center)) || isByTheLogs)
                {
                    return (one + other) * GoodsRoom;
                }
            }
        }

        return Vector2.Zero;
    }

    /// <summary>Na diagonal, abre a curva para não cortar a quina de uma construção maior que a célula dela.</summary>
    private Vector2 CurveOf(GridPosition from, GridPosition to)
    {
        if (from.X == to.X || from.Y == to.Y)
        {
            return Vector2.Zero;
        }

        var middle = new Vector2(from.X + to.X, from.Y + to.Y) / 2f;
        var curve = CurveAroundGoods(from, to) + (Landscape.AwayFromLog(from, to) * GoodsRoom);
        foreach (var corner in (GridPosition[])[new(from.X, to.Y), new(to.X, from.Y)])
        {
            if (_colony!.BuildingAt(corner) is { } building && WallsOf(building) is { } walls)
            {
                var away = (middle - new Vector2(corner.X, corner.Y)).Sign();
                var room = new Vector2(away.X > 0 ? walls.End.X - middle.X : middle.X - walls.Position.X, away.Y > 0 ? walls.End.Y - middle.Y : middle.Y - walls.Position.Y);
                curve += away * Mathf.Max(0f, Mathf.Min(room.X, room.Y) + BodyRoom);
            }
        }

        return curve;
    }

    /// <summary>Quem ainda assim ficaria dentro de uma parede, ou em cima do que está no chão, é levado para fora.</summary>
    private void StayOutside(Person person, IReadOnlyList<Rect2> things, float delta)
    {
        if (Arrival is not null || !person.IsAlive || person.StepTarget is null || IsInside(person))
        {
            return;
        }

        var place = PositionOf(person);
        var at = GridOf(place + _offsets.GetValueOrDefault(person.Id));

        // Das coisas baixas se sai aos poucos: quem se levanta do tronco não salta para fora dele.
        foreach (var thing in things.Where(t => t.HasPoint(at)))
        {
            at = at.MoveToward(EdgeOf(thing, at), delta * StepAsideSpeed);
            _offsets[person.Id] = OffGrid(at) - place;
        }

        // As paredes por último: ninguém entra em uma ao sair de cima de um cesto.
        foreach (var walls in WallsAround(person).Select(w => w.Grow(BodyRoom)).Where(w => w.HasPoint(at)))
        {
            at = EdgeOf(walls, at);
            _offsets[person.Id] = OffGrid(at) - place;
        }
    }

    /// <summary>O chão que o estoque e os troncos da fogueira tapam, em células.</summary>
    private IEnumerable<Rect2> ThingsOnTheGround()
    {
        var goods = Goods.Select(g => GridOf(g.At));
        var logs = SeatLogs.SelectMany(l => (float[])[-14f, 0f, 14f], (l, along) => GridOf(_toWorld(_colony!.Camp) + OnGround(LogAngles[l.Index], LogRadius, along)));
        return goods.Concat(logs).Select(at => new Rect2(at, Vector2.Zero).Grow(ThingSize / 2f));
    }

    /// <summary>O ponto da borda de quem sai de dentro do retângulo, na direção em que já está.</summary>
    private static Vector2 EdgeOf(Rect2 area, Vector2 at)
    {
        var (middle, half) = (area.GetCenter(), area.Size / 2f);
        var way = at - middle;
        var depth = Mathf.Max(Mathf.Abs(way.X) / half.X, Mathf.Abs(way.Y) / half.Y);
        return middle + (depth < 0.01f ? new Vector2(half.X, 0f) : way / depth);
    }

    /// <summary>O próximo ponto de quem se ajeita: o próprio lugar ou, com paredes no meio, a primeira quina da volta mais curta.</summary>
    private Vector2 WayAround(Person person, Vector2 from, Vector2 to)
    {
        var (start, end) = (GridOf(from), GridOf(to));
        if (_colony!.BuildingAt(person.Position) is { } home && _colony.DoorstepOf(home) is not null && WallsOf(home) is { } inside && inside.HasPoint(start) && !inside.HasPoint(end))
        {
            // De casa se sai pela porta.
            return OffGrid(new Vector2(inside.End.X + BodyRoom, home.Position.Y));
        }

        var near = new Rect2(start, Vector2.Zero).Expand(end).Grow(1.5f);
        var solids = _colony.Buildings.Select(WallsOf).OfType<Rect2>().Concat(ThingsOnTheGround()).Where(w => w.Intersects(near) && !w.HasPoint(start) && !w.HasPoint(end)).ToList();

        // Quem começa ou acaba encostado na parede só não pode passar por dentro dela.
        var walls = solids.Select(w => w.Grow(0.06f) is var wide && (wide.HasPoint(start) || wide.HasPoint(end)) ? w : wide).ToList();
        if (IsOpen(start, end))
        {
            return to;
        }

        // Da chegada para a partida: a distância que falta em cada quina, da menor para a maior.
        var corners = solids.Select(w => w.Grow(BodyRoom))
            .SelectMany(w => (Vector2[])[w.Position, new(w.End.X, w.Position.Y), w.End, new(w.Position.X, w.End.Y)])
            .Where(c => !walls.Exists(w => w.HasPoint(c))).ToList();
        var left = new PriorityQueue<Vector2, float>([(end, 0f)]);
        var known = corners.Distinct().ToDictionary(c => c, _ => float.MaxValue);
        (Vector2 Corner, float Length)? best = null;
        while (left.TryDequeue(out var at, out var length))
        {
            if (best is { } found && length >= found.Length)
            {
                break;
            }

            if (at != end && at.DistanceTo(start) > 0.02f && IsOpen(start, at) && length + at.DistanceTo(start) < (best?.Length ?? float.MaxValue))
            {
                best = (at, length + at.DistanceTo(start));
            }

            foreach (var corner in corners.Where(c => length + at.DistanceTo(c) < known[c] && IsOpen(c, at)))
            {
                known[corner] = length + at.DistanceTo(corner);
                left.Enqueue(corner, known[corner]);
            }
        }

        return best is { } way ? OffGrid(way.Corner) : to;

        bool IsOpen(Vector2 one, Vector2 other) => !walls.Exists(w => Crosses(w, one, other));
    }

    /// <summary>As paredes que valem para a pessoa: todas, menos as da construção em que ela entra ou de que sai.</summary>
    private IEnumerable<Rect2> WallsAround(Person person)
    {
        var step = _colony!.StepAt(person, _minuteFraction);
        var (here, next) = (_colony.BuildingAt(step.From), step.To is { } to ? _colony.BuildingAt(to) : null);
        return _colony.Buildings.Where(b => b.IsComplete && b != here && b != next).Select(WallsOf).OfType<Rect2>();
    }

    private static Rect2? WallsOf(Building building) =>
        building.IsComplete && SolidOf(building) is { } solid ? new Rect2(solid.Position + new Vector2(building.Position.X, building.Position.Y), solid.Size) : null;

    /// <summary>Se a linha entre dois pontos passa por dentro do retângulo.</summary>
    private static bool Crosses(Rect2 walls, Vector2 from, Vector2 to)
    {
        var (enter, leave) = (0f, 1f);
        for (var axis = 0; axis < 2; axis++)
        {
            var way = to[axis] - from[axis];
            if (Mathf.Abs(way) < 0.0001f)
            {
                if (from[axis] <= walls.Position[axis] || from[axis] >= walls.End[axis])
                {
                    return false;
                }

                continue;
            }

            var (one, other) = ((walls.Position[axis] - from[axis]) / way, (walls.End[axis] - from[axis]) / way);
            (enter, leave) = (Mathf.Max(enter, Mathf.Min(one, other)), Mathf.Min(leave, Mathf.Max(one, other)));
        }

        return enter < leave;
    }

    /// <summary>Um deslocamento em células, no mundo.</summary>
    private Vector2 OnWorld(Vector2 cells) => OffGrid(cells) - OffGrid(Vector2.Zero);

    private Vector2 OffGrid(Vector2 at)
    {
        var origin = _toWorld(new GridPosition(0, 0));
        return origin + ((_toWorld(new GridPosition(1, 0)) - origin) * at.X) + ((_toWorld(new GridPosition(0, 1)) - origin) * at.Y);
    }

    /// <summary>Quem aparece dentro de uma parede sem estar entrando nem saindo; para o teste de cena.</summary>
    public string[] InsideWalls() => [.. Present.Where(p => p.IsAlive && !IsInside(p) && Arrival is null)
        .Where(p => WallsAround(p).Any(w => w.HasPoint(GridOf(PositionOf(p) + _offsets.GetValueOrDefault(p.Id)))))
        .Select(p => p.Name)];

    /// <summary>Quem anda pisando no estoque ou nos troncos da fogueira; para o teste de cena.</summary>
    public string[] OnGoods()
    {
        var piles = Goods.Select(g => GridOf(g.At)).ToList();
        return [.. Present.Where(p => p.IsAlive && p.StepTarget is not null && !IsInside(p) && Arrival is null)
            .Where(p => PositionOf(p) + _offsets.GetValueOrDefault(p.Id) is var at
                && (piles.Exists(g => g.DistanceTo(GridOf(at)) < 0.16f) || SeatLogs.Any(l => IsOnLogAt(l, at))))
            .Select(p => p.Name)];
    }

    /// <summary>Se o ponto cai em cima de um dos troncos em volta da fogueira.</summary>
    private bool IsOnLogAt((int Index, Vector2 At, float Turn) log, Vector2 at)
    {
        var way = (at - log.At) * new Vector2(1f, -2f);
        var (sin, cos) = System.MathF.SinCos(Mathf.DegToRad(LogAngles[log.Index]));
        return Mathf.Abs((way.X * cos) + (way.Y * sin)) < 7f && Mathf.Abs((way.Y * cos) - (way.X * sin)) < 22f;
    }
}
