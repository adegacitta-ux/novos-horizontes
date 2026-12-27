using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O que surge da neblina e as marcas da ilha que não dão trabalho a ninguém: as pedras dos vaus e a do lugar alto.</summary>
public partial class ColonyView
{
    /// <summary>Quanto aparece o que está sendo desenhado agora.</summary>
    private float _veil = 1f;

    private readonly List<Landmark> _landmarks = [];

    /// <summary>Uma pedra no chão: onde fica, quanto se ergue do chão, o desenho e o tamanho, os mesmos nos dois mundos.</summary>
    public readonly record struct Landmark(GridPosition Cell, Vector2 At, float Raise, string Model, float Size);

    /// <summary>As que já se veem.</summary>
    public IEnumerable<Landmark> Landmarks => _landmarks.Where(l => SeenAt(l.Cell) > 0f);

    /// <summary>Pedras de passar a vau, atravessadas na água, e um marco de pedras no alto do morro.</summary>
    private void PlaceLandmarks(IReadOnlyList<GridPosition> hills)
    {
        _landmarks.Clear();
        var map = _colony!.Map;
        foreach (var ford in map.Positions().Where(p => map.GetTerrain(p) == TerrainType.Ford))
        {
            // A água corre por dois lados; as pedras vão de uma margem à outra pelos dois que sobram.
            var runsDown = IsWet(ford with { Y = ford.Y - 1 }) && IsWet(ford with { Y = ford.Y + 1 });
            for (var i = 0; i < 4; i++)
            {
                var along = -0.42f + (i * 0.28f);
                var aside = ((Sprites.Vary(ford.X, ford.Y, 70 + i, 100) / 100f) - 0.5f) * 0.3f;
                var size = 0.2f + (Sprites.Vary(ford.X, ford.Y, 80 + i, 100) / 1100f);
                _landmarks.Add(new Landmark(ford, OnPlane(ford, runsDown ? new Vector2(along, aside) : new Vector2(aside, along)), 0f, "rock_small", size));
            }
        }

        foreach (var hill in hills)
        {
            // O marco fica atrás de quem sobe, para não tapar a pessoa.
            var foot = OnPlane(hill, new Vector2(-0.36f, -0.36f));
            foreach (var (raise, size) in (ReadOnlySpan<(float, float)>)[(0f, 0.62f), (8f, 0.46f), (14f, 0.32f), (18.5f, 0.2f)])
            {
                _landmarks.Add(new Landmark(hill, foot, raise, "rock_small", size));
            }

            for (var i = 0; i < 9; i++)
            {
                var way = Vector2.FromAngle((i * Mathf.Tau / 9f) + (Sprites.Vary(hill.X, hill.Y, 90 + i, 60) / 100f)) * (1.5f + (Sprites.Vary(hill.X, hill.Y, 100 + i, 130) / 100f));
                var cell = new GridPosition(hill.X + Mathf.RoundToInt(way.X), hill.Y + Mathf.RoundToInt(way.Y));
                _landmarks.Add(new Landmark(cell, OnPlane(hill, way), 0f, i % 3 == 0 ? "rock_large" : "rock_small", 0.42f + (Sprites.Vary(hill.X, hill.Y, 110 + i, 30) / 100f)));
            }
        }

        bool IsWet(GridPosition cell) => map.Contains(cell) && map.GetTerrain(cell) is TerrainType.Water or TerrainType.Ford;

        Vector2 OnPlane(GridPosition cell, Vector2 offset) =>
            _toWorld(cell) + new Vector2((offset.X - offset.Y) * 32f, (offset.X + offset.Y) * 16f);
    }

    private void AddLandmarks(List<(float Depth, Action Draw)> items)
    {
        foreach (var mark in Landmarks.Where(m => _screen.HasPoint(m.At)))
        {
            items.Add((mark.At.Y + (mark.Raise * 0.01f), Veiled(mark.Cell, () => DrawSprite(mark.Model, mark.At - new Vector2(0, mark.Raise), mark.Size))));
        }
    }

    /// <summary>Se este ponto do plano fica em uma célula que alguém já viu.</summary>
    public bool IsSeenAt(Vector2 at) => _colony!.IsRevealed(CellAt(at));

    /// <summary>Um desenho que surge junto com a célula dele.</summary>
    private Action Veiled(GridPosition cell, Action draw)
    {
        var seen = SeenAt(cell);
        return seen >= 1f ? draw : () =>
        {
            _veil = seen;
            draw();
            _veil = 1f;
        };
    }
}
