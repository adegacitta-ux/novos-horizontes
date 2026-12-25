using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>
/// Cena de abertura: o barco chega, o grupo desembarca e caminha até o acampamento. É só apresentação;
/// a simulação fica parada no primeiro minuto.
/// </summary>
public sealed class Arrival
{
    private const float SailSeconds = 7f;
    private const float SecondsBetweenPeople = 0.7f;
    private const float LandingSeconds = 0.8f;
    private const float CellsPerSecond = 3.2f;

    private readonly Vector2 _sea;
    private readonly Vector2 _mooring;
    private readonly List<Vector2> _walk;

    public Arrival(WorldMap map, ScenarioArrival route, GridPosition camp, Func<GridPosition, Vector2> toWorld)
    {
        _sea = toWorld(route.Sea);
        _mooring = toWorld(route.Mooring);
        var path = Pathfinder.Find(map, route.Shore, p => p == camp)
            ?? throw new FormatException("O desembarque precisa ter caminho até o acampamento.");
        _walk = [toWorld(route.Shore), .. path.Select(toWorld)];
    }

    public float Elapsed { get; private set; }

    public bool IsSailing => Elapsed < SailSeconds;

    /// <summary>O barco desacelera ao se aproximar e balança com as ondas.</summary>
    public Vector2 Boat
    {
        get
        {
            var progress = 1f - Mathf.Clamp(Elapsed / SailSeconds, 0f, 1f);
            var swell = new Vector2(0, Mathf.Sin(Elapsed * 2.4f) * 2f * Mathf.Min(1f, progress * 4f));
            return _mooring.Lerp(_sea, progress * progress) + swell;
        }
    }

    public void Advance(double delta) => Elapsed += (float)delta;

    public bool IsFinished(int people) =>
        Elapsed >= DisembarkAt(people - 1) + LandingSeconds + ((_walk.Count - 1) / CellsPerSecond);

    /// <summary>Posição e direção de uma pessoa; direção nula quando ela está parada.</summary>
    public (Vector2 Position, Vector2? Direction) PersonAt(int index)
    {
        // Lugares no convés, do fundador na proa ao último na popa.
        var seat = Boat + new Vector2(26 - (index * 17), -16 + (index * 8.5f));
        var time = Elapsed - DisembarkAt(index);
        if (time <= 0)
        {
            return (seat, null);
        }

        if (time < LandingSeconds)
        {
            var hop = new Vector2(0, -10 * Mathf.Sin(time / LandingSeconds * Mathf.Pi));
            return (seat.Lerp(_walk[0], time / LandingSeconds) + hop, _walk[0] - seat);
        }

        var distance = (time - LandingSeconds) * CellsPerSecond;
        var step = (int)distance;
        return step >= _walk.Count - 1
            ? (_walk[^1], null)
            : (_walk[step].Lerp(_walk[step + 1], distance - step), _walk[step + 1] - _walk[step]);
    }

    /// <summary>Quanto do pulo do barco para a praia já passou: abaixo de 0, ainda a bordo; de 1 em diante, em terra.</summary>
    public float LandingOf(int index) => (Elapsed - DisembarkAt(index)) / LandingSeconds;

    /// <summary>Rumo do barco, do mar para a praia, e onde o grupo pisa.</summary>
    public Vector2 Heading => _mooring - _sea;

    public Vector2 Shore => _walk[0];

    private static float DisembarkAt(int index) => SailSeconds + 0.4f + (index * SecondsBetweenPeople);
}
