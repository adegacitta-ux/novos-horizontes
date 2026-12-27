using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>
/// Dá a cada pessoa parada um lugar só dela. No domínio várias podem estar na mesma célula; aqui elas se espalham em volta,
/// sem tampar a fogueira nem pisar no que está guardado.
/// </summary>
public partial class ColonyView
{
    /// <summary>Espaço entre duas pessoas paradas, e entre elas e o que está no chão.</summary>
    private const float PersonalSpace = 32f;
    private const float GoodsSpace = 24f;

    /// <summary>Faixas de quem anda, para um grupo não virar uma pessoa só.</summary>
    private static readonly Vector2[] Lanes = [new(9, 4), new(-10, 3), new(-3, -7), new(12, -6), new(0, 8), new(-13, -4), new(5, -2)];

    /// <summary>Atrás do que se faz, para quando a frente e os lados estão ocupados.</summary>
    private static readonly Vector2[] BackSpots = [new(-34, -10), new(34, -10), new(0, -30), new(0, 32)];

    /// <summary>Lugar que a pessoa preferia e o que ela ocupa, no mundo.</summary>
    private readonly Dictionary<int, (Vector2 Wanted, Vector2 Taken)> _standingSpots = [];

    /// <summary>Lugares já medidos na margem, para cada tamanho de pessoa; ela não muda durante a partida.</summary>
    private readonly Dictionary<(GridPosition From, GridPosition Water, float Along, string Group, float Scale), Vector2?> _shoreSpots = [];

    /// <summary>Quem ainda anda até o seu lugar dentro da célula, e para que lado.</summary>
    private readonly Dictionary<int, Vector2> _shuffles = [];

    /// <summary>Pixels por segundo de quem se ajeita no lugar.</summary>
    private const float ShuffleSpeed = 62f;

    /// <summary>Anda até o lugar escolhido, em vez de deslizar até ele.</summary>
    private void ApproachSpot(Person person, Vector2 spot, double delta)
    {
        if (!_offsets.TryGetValue(person.Id, out var current) || IsInside(person))
        {
            _offsets[person.Id] = spot;
            _shuffles.Remove(person.Id);
            return;
        }

        var way = spot - current;
        if (person.StepTarget is not null || Arrival is not null || !person.IsAlive)
        {
            // Já está andando: só acerta a faixa aos poucos.
            _shuffles.Remove(person.Id);
            _offsets[person.Id] = current.Lerp(spot, 1f - Mathf.Exp(-3f * (float)delta));
        }
        else if (way.Length() < (_shuffles.ContainsKey(person.Id) ? 0.5f : 3f))
        {
            _shuffles.Remove(person.Id);
            _offsets[person.Id] = current.Lerp(spot, 1f - Mathf.Exp(-6f * (float)delta));
        }
        else
        {
            // Com uma parede no meio, dá a volta por uma das quinas.
            var center = PositionOf(person);
            var next = WayAround(person, center + current, center + spot) - center;
            _shuffles[person.Id] = next - current;
            _offsets[person.Id] = current.MoveToward(next, ShuffleSpeed * (float)delta);
        }
    }

    /// <summary>Deslocamento a partir do centro da célula, já sem ninguém no mesmo lugar.</summary>
    private Vector2 FreeSpotOf(Person person)
    {
        var center = _toWorld(person.Position);
        var wanted = center + SpotOf(person);
        if (Arrival is not null || !person.IsAlive || person.StepTarget is not null || IsInside(person) || IsOnBench(person) || IsOnLog(person))
        {
            _standingSpots.Remove(person.Id);
            var isEntering = person.StepTarget is null || _colony!.BuildingAt(person.Position) is not null || _colony.BuildingAt(person.StepTarget.Value) is not null;

            // De passagem, a faixa de sempre não pode levar para dentro de uma parede.
            return !isEntering && Arrival is null && IsInWall(PositionOf(person) + wanted - center) ? Vector2.Zero : wanted - center;
        }

        if (WeddingSpotOf(person) is { } vowing)
        {
            _standingSpots.Remove(person.Id);
            return vowing;
        }

        // Quem se cumprimenta chega perto do outro, mesmo com gente em volta.
        if (person.Gesture is { Kind: GestureKind.Greet } gesture)
        {
            _standingSpots.Remove(person.Id);
            return GreetingSpotOf(person, gesture);
        }

        if (QueueSpotOf(person) is { } waiting)
        {
            _standingSpots.Remove(person.Id);
            return waiting;
        }

        // Quem já se ajeitou não troca de lugar quando outro chega.
        if (!_standingSpots.TryGetValue(person.Id, out var spot) || !spot.Wanted.IsEqualApprox(wanted))
        {
            _standingSpots.Remove(person.Id);
            spot = (wanted, IsFree(wanted) ? wanted : OthersFor(person, wanted).Where(IsFree).Concat(Around(wanted).Where(CanStandAt)).Append(wanted).First());
            _standingSpots[person.Id] = spot;
        }

        return spot.Taken - center;
    }

    /// <summary>Onde mais a pessoa pode ficar: ao longo da margem, se ela usa a água, ou em volta.</summary>
    private IEnumerable<Vector2> OthersFor(Person person, Vector2 wanted)
    {
        if (PlaceOfWork(person) is { } place && _colony!.NodeAt(place)?.Kind is NodeKind.FreshWater or NodeKind.FishSpot)
        {
            // Dos mais perto aos mais longe, para os dois lados; a margem é curva, e nem toda distância serve.
            var along = Enumerable.Range(4, 13).SelectMany(i => new[] { i * 8f, i * -8f });
            return along.Select(a => ShoreSpotOf(person, place, a)).OfType<Vector2>().Select(p => p + _toWorld(person.Position)).Concat(Around(wanted).Where(CanStandAt));
        }

        return Around(wanted).Where(CanStandAt);
    }

    /// <summary>
    /// Anda da célula da pessoa em direção à água até a margem desenhada e para com o balde já dentro dela, ou um passo antes, para pescar.
    /// Nulo se por ali não há margem. <paramref name="along"/> desloca o lugar para o lado.
    /// </summary>
    private Vector2? ShoreSpotOf(Person person, GridPosition water, float along)
    {
        var (group, scale) = SheetOf(person);
        var key = (person.Position, water, along, group, scale);
        if (!_shoreSpots.TryGetValue(key, out var spot))
        {
            _shoreSpots[key] = spot = FindShoreSpot(person.Position, water, along, group, scale);
        }

        return spot;
    }

    private Vector2? FindShoreSpot(GridPosition from, GridPosition water, float along, string group, float scale)
    {
        var center = _toWorld(from);
        var way = _toWorld(water) - center;
        var aside = way.Orthogonal().Normalized() * along;
        for (var step = -30f; step <= 76f; step += 2f)
        {
            var at = aside + (way.Normalized() * step);
            if (LandAt(center + at) > 0.44f)
            {
                continue;
            }

            if (Is3D)
            {
                // Quem pega água pisa na beira, para o balde entrar nela; quem pesca fica um passo antes.
                var cells = Mathf.Sqrt(((water.X - from.X) * (water.X - from.X)) + ((water.Y - from.Y) * (water.Y - from.Y)));
                return at + (way / cells * (_colony!.NodeAt(water)?.Kind == NodeKind.FishSpot ? -0.1f : 0.16f));
            }

            if (_colony!.NodeAt(water)?.Kind == NodeKind.FishSpot)
            {
                return at - (way.Normalized() * 12f);
            }

            // Onde o balde fica em relação aos pés na pose de mergulhar.
            var isBack = way.Y < -0.1f;
            var grip = Sprites.PersonFrame(group, "dip_0", hasCoat: false, isBack: isBack).Grip * scale;
            return at - new Vector2(way.X < 0 ? -grip.X : grip.X, grip.Y + VesselDrop - 2f);
        }

        return null;
    }

    /// <summary>Pontos em volta, dos mais próximos aos mais distantes.</summary>
    private static IEnumerable<Vector2> Around(Vector2 center)
    {
        for (var ring = 1; ring <= 8; ring++)
        {
            for (var i = 0; i < 12; i++)
            {
                var angle = (i + (ring % 2 * 0.5f)) * Mathf.Tau / 12f;
                yield return center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * ring * 9f);
            }
        }
    }

    private bool IsFree(Vector2 at)
    {
        if (IsInWall(at))
        {
            return false;
        }

        var fire = at - _toWorld(_colony!.Camp);
        if ((Mathf.Abs(fire.X) < 28f && fire.Y is > -16f and < 46f) || IsOnTheLogs(fire) || (HasRack && (at - RackPlace) is { X: > -24f and < 28f, Y: > -10f and < 10f }))
        {
            return false;
        }

        return _standingSpots.Values.All(s => Gap(s.Taken, at) >= PersonalSpace) && GoodsPlaces().All(g => Gap(g, at) >= GoodsSpace && !IsHiding(g));

        // Logo à frente da pilha, o corpo a taparia.
        bool IsHiding(Vector2 goods) => Mathf.Abs(goods.X - at.X) < 20f && at.Y - goods.Y is > 0f and < 36f;
    }

    /// <summary>Distância que conta mais para os lados: quem está atrás aparece por cima dos ombros de quem está na frente.</summary>
    private static float Gap(Vector2 one, Vector2 other) => new Vector2(one.X - other.X, (one.Y - other.Y) * 1.4f).Length();

    /// <summary>O primeiro dos lugares em volta de uma célula que não cai dentro de outra construção.</summary>
    private Vector2 OpenSpot(GridPosition around, IEnumerable<Vector2> spots)
    {
        var center = _toWorld(around);
        var all = spots.Concat(BackSpots).ToList();
        return all.FindIndex(s => CanStandAt(center + s)) is >= 0 and var open ? all[open] : all[0];
    }

    /// <summary>Desfaz a projeção: onde o ponto cai na grade, em células.</summary>
    private Vector2 GridOf(Vector2 at)
    {
        var origin = _toWorld(new GridPosition(0, 0));
        return new Transform2D(_toWorld(new GridPosition(1, 0)) - origin, _toWorld(new GridPosition(0, 1)) - origin, origin).AffineInverse() * at;
    }

    /// <summary>
    /// Se quem ficasse neste ponto atravessaria uma construção. As grandes passam da célula delas, e o corpo também ocupa espaço.
    /// </summary>
    private bool IsInWall(Vector2 at)
    {
        const float Body = 0.15f;
        var grid = GridOf(at);
        return _colony!.Buildings.Any(b => HalfSizeOf(b) is > 0f and var half
            && Mathf.Abs(grid.X - b.Position.X) < half + Body && Mathf.Abs(grid.Y - b.Position.Y) < half + Body);
    }

    /// <summary>Metade do lado de cada construção fechada, em células; zero para as que têm espaço dentro.</summary>
    private static float HalfSizeOf(Building building) => building.Kind switch
    {
        BuildingKind.Storehouse => 0.74f,
        BuildingKind.Tent when building.Stage != HomeStage.Tent || building.Rebuild is not null => 0.62f,
        BuildingKind.Tent => 0.6f,
        _ => 0f,
    };

    private bool CanStandAt(Vector2 at)
    {
        if (IsInWall(at))
        {
            return false;
        }

        var grid = GridOf(at);
        var cell = new GridPosition(Mathf.RoundToInt(grid.X), Mathf.RoundToInt(grid.Y));
        return Pathfinder.IsWalkable(_colony!.Map, cell) && _colony.BuildingAt(cell) is null && _colony.NodeAt(cell) is null;
    }
}
