using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>
/// Cena de abertura: o barco à deriva bate nas pedras, o grupo desembarca com os pertences nas mãos e se espalha pela praia. É só apresentação;
/// a simulação fica parada no primeiro minuto.
/// </summary>
public sealed class Arrival
{
    private const float SailSeconds = 8.2f;
    private const float ImpactHoldSeconds = 0.9f;
    private const float SecondsBetweenPeople = 0.78f;
    private const float LandingSeconds = 1.05f;
    private const float CellsPerSecond = 2.6f;

    /// <summary>Um instante com todos em terra, antes de o jogador assumir.</summary>
    private const float RestSeconds = 1.5f;

    private readonly Vector2 _sea;
    private readonly Vector2 _mooring;
    private readonly Vector2 _shore;

    /// <summary>O caminho de cada um, do ponto em que pisa na praia até onde espera.</summary>
    private readonly List<List<Vector2>> _walks;

    public Arrival(WorldMap map, ScenarioArrival route, IEnumerable<GridPosition> places, Func<GridPosition, Vector2> toWorld)
    {
        _sea = toWorld(route.Sea);
        _mooring = toWorld(route.Mooring);
        _shore = toWorld(route.Shore);
        _walks = [.. places.Select(place => (List<Vector2>)[
            _shore, .. (Pathfinder.Find(map, route.Shore, p => p == place)
                ?? throw new FormatException("O desembarque precisa ter caminho até onde o grupo espera.")).Select(toWorld)])];
    }

    public float Elapsed { get; private set; }

    public bool IsSailing => Elapsed < SailSeconds;

    /// <summary>O barco à deriva, o choque com as pedras e depois o casco parado.</summary>
    public Vector2 Boat
    {
        get
        {
            var progress = 1f - Mathf.Clamp(Elapsed / SailSeconds, 0f, 1f);
            // A deriva perde força perto das pedras; o casco dá um último solavanco e assenta.
            var swell = new Vector2(Mathf.Sin(Elapsed * 1.3f) * 5f, Mathf.Sin(Elapsed * 2.4f) * 4f) * Mathf.Min(1f, progress * 4f);
            var crash = Elapsed - SailSeconds;
            var impact = crash is >= 0f and < 0.72f
                ? new Vector2(Mathf.Sin(crash * 38f) * 6f, Mathf.Sin(crash * 19f) * 2f) * (1f - (crash / 0.72f))
                : Vector2.Zero;
            return _mooring.Lerp(_sea, Mathf.Pow(progress, 1.35f)) + swell + impact;
        }
    }

    /// <summary>Centro do grupo durante a chegada, para a câmera acompanhar a ação sem saltar para o fundador.</summary>
    public Vector2 CameraFocus
    {
        get
        {
            if (_walks.Count == 0)
            {
                return Boat;
            }

            var center = Vector2.Zero;
            for (var i = 0; i < _walks.Count; i++)
            {
                center += PersonAt(i).Position;
            }

            return center / _walks.Count;
        }
    }

    public void Advance(double delta) => Elapsed += (float)delta;

    public bool IsFinished(int people) =>
        Elapsed >= Enumerable.Range(0, people).Max(i => DisembarkAt(i) + LandingSeconds + ((_walks[i].Count - 1) / CellsPerSecond)) + RestSeconds;

    /// <summary>Posição e direção de uma pessoa; direção nula quando ela está parada.</summary>
    public (Vector2 Position, Vector2? Direction) PersonAt(int index)
    {
        // Lugares no convés, do fundador na proa ao último na popa.
        var seat = Boat + new Vector2(26 - (index * 17), -16 + (index * 8.5f));
        var time = Elapsed - DisembarkAt(index);
        var walk = _walks[index];
        if (time <= 0)
        {
            return (seat, null);
        }

        if (time < LandingSeconds)
        {
            // Descem um de cada vez, com o peso do passo; não saltam do convés para a areia.
            var progress = time / LandingSeconds;
            var eased = Mathf.SmoothStep(0f, 1f, progress);
            var settling = new Vector2(0, -2.5f * Mathf.Sin(progress * Mathf.Pi));
            return (seat.Lerp(_shore, eased) + settling, _shore - seat);
        }

        var distance = (time - LandingSeconds) * CellsPerSecond;
        var step = (int)distance;
        return step >= walk.Count - 1
            ? (walk[^1], null)
            : (walk[step].Lerp(walk[step + 1], distance - step), walk[step + 1] - walk[step]);
    }

    /// <summary>Quanto do pulo do barco para a praia já passou: abaixo de 0, ainda a bordo; de 1 em diante, em terra.</summary>
    public float LandingOf(int index) => (Elapsed - DisembarkAt(index)) / LandingSeconds;

    /// <summary>Rumo do barco, do mar para a praia, e onde o grupo pisa.</summary>
    public Vector2 Heading => _mooring - _sea;

    public Vector2 Shore => _shore;

    private static float DisembarkAt(int index) => SailSeconds + ImpactHoldSeconds + 0.35f + (index * SecondsBetweenPeople);
}
