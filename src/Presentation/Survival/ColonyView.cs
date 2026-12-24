using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>
/// Desenha fontes, construções e pessoas em um único Node, com formas provisórias. Não altera o domínio.
/// </summary>
public partial class ColonyView : Node2D
{
    private static readonly Color Trunk = new("6b4a2f");
    private static readonly Color Leaves = new("2f6b3a");
    private static readonly Color Wall = new("a9794a");
    private static readonly Color Roof = new("7a3f2c");
    private static readonly Color Shadow = new(0, 0, 0, 0.25f);

    private static readonly Color[] Shirts =
        [new("e8b13a"), new("4f8fd6"), new("c9574f"), new("8a63c2"), new("4fae8b")];

    private Colony? _colony;
    private Func<GridPosition, Vector2> _toWorld = _ => Vector2.Zero;
    private float _minuteFraction;

    public void Show(Colony colony, Func<GridPosition, Vector2> toWorld)
    {
        _colony = colony;
        _toWorld = toWorld;
    }

    /// <summary>Redesenha; <paramref name="minuteFraction"/> suaviza o movimento entre dois minutos.</summary>
    public void Refresh(float minuteFraction)
    {
        _minuteFraction = minuteFraction;
        QueueRedraw();
    }

    public Vector2 PositionOf(Person person)
    {
        var from = _toWorld(person.Position);
        if (_colony is null || person.StepTarget is not { } target)
        {
            return from;
        }

        var progress = (person.StepElapsed + _minuteFraction) / _colony.StepMinutes(person.Position, target);
        return from.Lerp(_toWorld(target), Mathf.Clamp(progress, 0f, 1f));
    }

    public override void _Draw()
    {
        if (_colony is null)
        {
            return;
        }

        // De trás para a frente, pela altura na tela.
        var items = new List<(float Depth, Action Draw)>();
        var camp = _toWorld(_colony.Camp);
        items.Add((camp.Y, () => DrawCamp(camp)));
        foreach (var node in _colony.Nodes)
        {
            var at = _toWorld(node.Position);
            items.Add((at.Y, () => DrawNode(node, at)));
        }

        foreach (var building in _colony.Buildings)
        {
            var at = _toWorld(building.Position);
            items.Add((at.Y, () => DrawBuilding(building, at)));
        }

        foreach (var (person, index) in _colony.People.Select((p, i) => (p, i)))
        {
            // Quem divide a mesma célula aparece lado a lado.
            var at = PositionOf(person) + new Vector2(((index % 4) - 1.5f) * 9f, index % 2 == 0 ? 2f : -2f);
            items.Add((at.Y + 1f, () => DrawPerson(person, index, at)));
        }

        foreach (var (_, draw) in items.OrderBy(i => i.Depth))
        {
            draw();
        }
    }

    private void DrawNode(ResourceNode node, Vector2 at)
    {
        var fullness = _colony!.IsInfinite(node)
            ? 1f
            : (float)node.Amount / _colony.Rules.Nodes[node.Kind].Capacity;
        switch (node.Kind)
        {
            case NodeKind.FreshWater:
                DrawPolyline([at + new Vector2(-12, -2), at + new Vector2(-4, -5), at + new Vector2(4, -2), at + new Vector2(12, -5)], new Color(0.8f, 0.95f, 1f, 0.8f), 2f);
                break;
            case NodeKind.BerryBush:
                DrawEllipse(at + new Vector2(0, 2), 15f, 6f, Shadow);
                DrawCircle(at + new Vector2(-6, -4), 8f, new Color("4c8a3f"));
                DrawCircle(at + new Vector2(6, -4), 8f, new Color("4c8a3f"));
                DrawCircle(at + new Vector2(0, -10), 8f, new Color("5a9c4a"));
                for (var i = 0; i < node.Amount; i++)
                {
                    var angle = i * 2.4f;
                    DrawCircle(at + new Vector2(Mathf.Cos(angle) * 9f, -7 + (Mathf.Sin(angle) * 6f)), 2f, new Color("d8324f"));
                }

                break;
            case NodeKind.Tree:
                DrawEllipse(at + new Vector2(0, 2), 11f, 5f, Shadow);
                if (fullness == 0f)
                {
                    DrawRect(new Rect2(at + new Vector2(-4, -5), new Vector2(8, 7)), Trunk);
                    break;
                }

                DrawRect(new Rect2(at + new Vector2(-2.5f, -12), new Vector2(5, 14)), Trunk);
                var size = Mathf.Lerp(0.6f, 1f, fullness);
                DrawTriangle(at + new Vector2(0, -8), 15f * size, 20f * size, Leaves);
                DrawTriangle(at + new Vector2(0, -18), 12f * size, 18f * size, Leaves.Lightened(0.12f));
                break;
        }
    }

    private void DrawCamp(Vector2 at)
    {
        DrawEllipse(at, 26f, 12f, new Color(0.45f, 0.35f, 0.22f, 0.55f));
        DrawTriangle(at + new Vector2(-10, 0), 13f, 20f, new Color("d9c7a0"));
        DrawTriangle(at + new Vector2(-10, 0), 4f, 11f, new Color("5b4a33"));
        DrawLine(at + new Vector2(8, 3), at + new Vector2(20, -1), Trunk, 3f);
        DrawLine(at + new Vector2(8, -1), at + new Vector2(20, 3), Trunk, 3f);
        DrawTriangle(at + new Vector2(14, 0), 5f, 13f, new Color("f08a2c"));
        DrawTriangle(at + new Vector2(14, 0), 2.5f, 7f, new Color("ffd75e"));
    }

    private void DrawBuilding(Building building, Vector2 at)
    {
        var rule = _colony!.Rules.Buildings[building.Kind];
        if (!building.IsComplete)
        {
            DrawPolyline(
                [at + new Vector2(0, -13), at + new Vector2(26, 0), at + new Vector2(0, 13), at + new Vector2(-26, 0), at + new Vector2(0, -13)],
                Wall, 2f);
            DrawLine(at + new Vector2(-8, 2), at + new Vector2(-8, -14), Wall, 3f);
            DrawLine(at + new Vector2(8, 2), at + new Vector2(8, -14), Wall, 3f);
            DrawBar(at + new Vector2(-16, -24), 32f, (float)building.WorkDone / rule.WorkMinutes, new Color("f2d15c"));
            return;
        }

        DrawEllipse(at + new Vector2(0, 3), 26f, 11f, Shadow);
        var isShelter = building.Kind == BuildingKind.Shelter;
        var (width, height) = isShelter ? (18f, 12f) : (20f, 18f);
        DrawRect(new Rect2(at + new Vector2(-width, -height), new Vector2(width * 2, height + 4)), Wall);
        DrawRect(new Rect2(at + new Vector2(-4, -8), new Vector2(8, 12)), new Color("4a3220"));
        DrawTriangle(at + new Vector2(0, -height), width + 5f, 14f, isShelter ? Roof : new Color("5c6b7a"));
    }

    private void DrawPerson(Person person, int index, Vector2 at)
    {
        if (!person.IsAlive)
        {
            DrawRect(new Rect2(at + new Vector2(-1.5f, -13), new Vector2(3, 14)), new Color("e6e0d2"));
            DrawRect(new Rect2(at + new Vector2(-5, -10), new Vector2(10, 3)), new Color("e6e0d2"));
            return;
        }

        DrawEllipse(at, 6f, 3f, Shadow);
        if (person.IsFounder)
        {
            DrawArc(at, 9f, 0, Mathf.Tau, 24, new Color("ffe27a"), 2f, true);
        }

        DrawRect(new Rect2(at + new Vector2(-4, -12), new Vector2(8, 11)), Shirts[index % Shirts.Length]);
        DrawCircle(at + new Vector2(0, -16), 4.5f, new Color("e3b48c"));
        if (person.Cargo is { } cargo)
        {
            var color = cargo.Resource switch
            {
                ResourceKind.Water => new Color("6fc3f0"),
                ResourceKind.Food => new Color("d8324f"),
                _ => Trunk,
            };
            DrawRect(new Rect2(at + new Vector2(4, -10), new Vector2(6, 6)), color);
        }

        if (person.Health < GameRules.Full)
        {
            DrawBar(at + new Vector2(-9, -27), 18f, (float)person.Health / GameRules.Full, new Color("e5533d"));
        }
    }

    private void DrawBar(Vector2 at, float width, float fraction, Color color)
    {
        DrawRect(new Rect2(at, new Vector2(width, 4)), new Color(0, 0, 0, 0.6f));
        DrawRect(new Rect2(at, new Vector2(width * Mathf.Clamp(fraction, 0f, 1f), 4)), color);
    }

    private void DrawTriangle(Vector2 baseCenter, float halfWidth, float height, Color color) =>
        DrawColoredPolygon(
            [baseCenter + new Vector2(-halfWidth, 0), baseCenter + new Vector2(0, -height), baseCenter + new Vector2(halfWidth, 0)],
            color);
}
