using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Plantas e bichos de enfeite da costa, da mata e da lagoa. Nada aqui responde ao clique nem muda a partida.</summary>
public partial class ColonyView
{
    /// <summary>Pixels de altura por metro, a mesma medida do 3D.</summary>
    private const float PixelsPerMeter = 39.2f / 1.75f;

    /// <summary>Vulto de peixe debaixo da água.</summary>
    private static readonly Color Underwater = new(0.30f, 0.38f, 0.40f, 0.5f);

    private readonly Wildlife _wildlife = new();
    private ScenarioArrival _route = null!;

    /// <summary>As plantas e a morada dos bichos, montadas a partir do mapa da partida.</summary>
    public Landscape Landscape { get; private set; } = null!;

    /// <summary>Os bichos de enfeite à vista neste quadro.</summary>
    public IReadOnlyList<Creature> Creatures => _wildlife.Shown;

    /// <summary>No 3D, o meio da vista e até onde vale mover os bichos, em células.</summary>
    public (Vector2 Center, float Reach) Gaze { get; set; }

    private void ShowLandscape(Colony colony, ScenarioArrival route)
    {
        _route = route;
        Landscape = new Landscape(colony.Map, at => LandAt(PlaneOf(at)));
        Landscape.Update(colony, IsKept);
        _wildlife.Clear();
    }

    /// <summary>Onde o barco para, onde há algo da história e entre as pedras do morro e dos vaus não nasce nada.</summary>
    private bool IsKept(GridPosition cell) =>
        cell.DistanceTo(_route.Shore) <= 1 || cell.DistanceTo(_route.VisitorShore) <= 1 || cell == _colony!.Vow?.Place || _landmarks.Exists(l => l.Cell == cell) || Relics.Any(r => r.Relic.Place == cell);

    private void RefreshLandscape(double delta)
    {
        Landscape.Update(_colony!, IsKept);
        if (!IsClose)
        {
            _wildlife.Clear();
            return;
        }

        _wildlife.Refresh(Landscape, _colony!, Arrival is null ? Present : [], IsSeen, at => SeenAt(new GridPosition(Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y))), (float)_clock, (float)delta);
    }

    private bool IsSeen(Vector2 cell) => Is3D ? cell.DistanceSquaredTo(Gaze.Center) < Gaze.Reach * Gaze.Reach : _screen.HasPoint(PlaneOf(cell));

    private Vector2 PlaneOf(Vector2 cell) => _toWorld(new GridPosition(0, 0)) + new Vector2((cell.X - cell.Y) * 32f, (cell.X + cell.Y) * 16f);

    /// <summary>As plantas altas e os bichos entram na ordem de quem está atrás de quem; as rentes ao chão são de GroundDetails.</summary>
    private void AddLandscape(List<(float Depth, Action Draw)> items)
    {
        foreach (var plant in Landscape.Plants)
        {
            if (!plant.IsLow && PlaneOf(plant.At) is var at && _screen.HasPoint(at) && SeenAt(plant.Cell) > 0f)
            {
                var sway = plant.Model == "fallen_log" ? 0f : WindAt(at) * 1.6f;
                items.Add((at.Y, Veiled(plant.Cell, () =>
                {
                    if (plant.Model == "fallen_log")
                    {
                        DrawLogShade(at, plant.Size);
                    }

                    DrawSprite(plant.Model, at, plant.Size, Colors.White, sway);
                })));
            }
        }

        foreach (var creature in _wildlife.Shown)
        {
            var at = PlaneOf(creature.At);
            items.Add((creature.Kind == CreatureKind.Fish ? float.MinValue : at.Y, () => DrawCreature(creature, at)));
        }
    }

    /// <summary>Deitado no chão, o tronco escurece só a terra em que encosta: a sombra projetada das coisas de pé sairia longe dele.</summary>
    private void DrawLogShade(Vector2 ground, float size)
    {
        var sprite = Sprites.Get("fallen_log");
        var strength = 0.3f * (1f - (0.5f * _night));
        for (var i = 1; i <= 3; i++)
        {
            DrawTextureRect(sprite.Texture, sprite.At(ground + new Vector2(0.5f * i, 0.8f * i), size), false, new Color(0, 0, 0, strength * _veil));
        }
    }

    private void DrawCreature(Creature creature, Vector2 ground)
    {
        var sprite = Sprites.Get(creature.Model);
        var side = creature.Way.X - creature.Way.Y < 0f ? -1f : 1f;
        if (creature.Kind == CreatureKind.Fish)
        {
            // O desenho do peixe olha para a esquerda.
            DrawSetTransform(ground, 0f, new Vector2(-side, 0.7f));
            DrawTextureRect(sprite.Texture, sprite.At(Vector2.Zero, creature.Size), false, Underwater);
            DrawSetTransform(Vector2.Zero);
            return;
        }

        if (creature.Height > 0.05f)
        {
            // No ar, uma mancha de sombra diz sobre que ponto do chão ele está.
            var reach = creature.Kind == CreatureKind.Butterfly ? 2f : 5f;
            DrawTextureRect(
                SoftDot, new Rect2(ground - new Vector2(reach, reach / 2f), new Vector2(reach * 2f, reach)), false,
                new Color(0, 0, 0, 0.35f * creature.Presence * (1f - _night) / (1f + creature.Height)));
        }
        else if (creature.Presence >= 1f && creature.Kind != CreatureKind.Duck)
        {
            _casters.Add((sprite.Texture, sprite.At(Vector2.Zero, creature.Size), null, ground, side));
        }

        DrawSetTransform(ground - new Vector2(0, creature.Height * PixelsPerMeter), 0f, new Vector2(side, creature.Open));
        DrawTextureRect(sprite.Texture, sprite.At(Vector2.Zero, creature.Size), false, Colors.White with { A = creature.Presence });
        DrawSetTransform(Vector2.Zero);
    }
}
