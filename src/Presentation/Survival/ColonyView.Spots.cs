using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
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
    private const float PersonalSpace = 26f;
    private const float GoodsSpace = 19f;

    /// <summary>Faixas de quem anda, para um grupo não virar uma pessoa só.</summary>
    private static readonly Vector2[] Lanes = [new(9, 4), new(-10, 3), new(-3, -7), new(12, -6), new(0, 8), new(-13, -4), new(5, -2)];

    /// <summary>Lugar que a pessoa preferia e o que ela ocupa, no mundo.</summary>
    private readonly Dictionary<int, (Vector2 Wanted, Vector2 Taken)> _standingSpots = [];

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
            _shuffles[person.Id] = way;
            _offsets[person.Id] = current.MoveToward(spot, ShuffleSpeed * (float)delta);
        }
    }

    /// <summary>Deslocamento a partir do centro da célula, já sem ninguém no mesmo lugar.</summary>
    private Vector2 FreeSpotOf(Person person)
    {
        var center = _toWorld(person.Position);
        var wanted = center + SpotOf(person);
        if (Arrival is not null || !person.IsAlive || person.StepTarget is not null || IsInside(person) || IsOnBench(person))
        {
            _standingSpots.Remove(person.Id);
            return wanted - center;
        }

        // Quem já se ajeitou não troca de lugar quando outro chega.
        if (!_standingSpots.TryGetValue(person.Id, out var spot) || !spot.Wanted.IsEqualApprox(wanted))
        {
            _standingSpots.Remove(person.Id);
            spot = (wanted, IsFree(wanted) ? wanted : Around(wanted).Where(p => CanStandAt(p) && IsFree(p)).Append(wanted).First());
            _standingSpots[person.Id] = spot;
        }

        return spot.Taken - center;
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
        var fire = at - _toWorld(_colony!.Camp);
        if (Mathf.Abs(fire.X) < 22f && fire.Y is > -16f and < 46f)
        {
            return false;
        }

        return _standingSpots.Values.All(s => Gap(s.Taken, at) >= PersonalSpace) && GoodsPlaces().All(g => Gap(g, at) >= GoodsSpace);
    }

    /// <summary>Distância que conta mais para os lados: quem está atrás aparece por cima dos ombros de quem está na frente.</summary>
    private static float Gap(Vector2 one, Vector2 other) => new Vector2(one.X - other.X, (one.Y - other.Y) * 1.4f).Length();

    private bool CanStandAt(Vector2 at)
    {
        // Desfaz a projeção para saber em que célula o ponto cai.
        var origin = _toWorld(new GridPosition(0, 0));
        var grid = new Transform2D(_toWorld(new GridPosition(1, 0)) - origin, _toWorld(new GridPosition(0, 1)) - origin, origin).AffineInverse() * at;
        var cell = new GridPosition(Mathf.RoundToInt(grid.X), Mathf.RoundToInt(grid.Y));
        return Pathfinder.IsWalkable(_colony!.Map, cell) && _colony.BuildingAt(cell) is null && _colony.NodeAt(cell) is null;
    }
}
