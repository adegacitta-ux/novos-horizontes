using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Um quadrado da lavoura: a terra, o que cresce nela e a cor de quem está bem ou mal cuidado.</summary>
/// <param name="Corn">Desenho do milho; nulo se não há nada de pé.</param>
public readonly record struct FieldCell(GridPosition Cell, string Soil, string? Corn, Color Tint);

/// <summary>A lavoura à vista: terra que se revira quadrado a quadrado, milho que cresce com os dias e quem trabalha nele.</summary>
public partial class ColonyView
{
    private const string FieldSprite = "field";

    /// <summary>Abaixo deste vigor a planta amarela; no menor deles, está quase seca.</summary>
    private const float GreenVigor = 70f;
    private const float DryVigor = 25f;

    /// <summary>Quem trabalha fica entre uma fileira e outra, com o milho à frente.</summary>
    private static readonly Vector2 FarmerSpot = new(-13, 3);

    private static readonly string[] Hoe = ["hoe_0", "hoe_1", "hoe_2", "hoe_3"];

    /// <summary>Os quatro quadrados de um canteiro, como estão agora. Vale para os dois mundos.</summary>
    public IEnumerable<FieldCell> CellsOf(Building field)
    {
        if (field.Crop is not { } crop)
        {
            yield break;
        }

        var done = _colony!.CellsDone(field);
        var growth = _colony.GrowthOf(field);
        var size = growth switch { < 8 => -1, < 34 => 0, < 64 => 1, < 100 => 2, _ => 3 };
        var tint = new Color(1f, 0.83f, 0.5f).Lerp(Colors.White, Mathf.Clamp((crop.Vigor - DryVigor) / (GreenVigor - DryVigor), 0f, 1f));
        for (var i = 0; i < 4; i++)
        {
            var cell = new GridPosition(field.Position.X + (i % 2), field.Position.Y + (i / 2));
            var isDone = i < done;
            var soil = crop.Stage switch
            {
                CropStage.Fallow when !isDone => crop.Notes.Count > 0 ? 2 : 0,
                CropStage.Ripe when isDone => 2,
                _ => 1,
            };
            var hasCorn = size >= 0 && (crop.Stage == CropStage.Growing || (crop.Stage == CropStage.Ripe && !isDone));
            yield return new FieldCell(
                cell, $"field_soil_{soil}", hasCorn ? $"corn_{size}{((i % 2) == (i / 2) ? "" : "b")}" : null, tint);
        }
    }

    /// <summary>O trabalho que a pessoa faz ou vai fazer na lavoura; nulo se a ordem é outra.</summary>
    public FarmTask? FarmTaskOf(Person person) =>
        person is { Order: { Kind: OrderKind.Farm } order, Cargo: null } && _colony!.Buildings.FirstOrDefault(b => b.Id == order.TargetId) is { } field
            ? _colony.FarmTaskOf(field)
            : null;

    private GridPosition? FarmCellOf(Person person) =>
        FarmTaskOf(person) is not null && _colony!.Buildings.FirstOrDefault(b => b.Id == person.Order!.TargetId) is { } field ? _colony.FarmCellOf(person, field) : null;

    /// <summary>Com que a pessoa vai para a lavoura.</summary>
    private string FarmToolOf(FarmTask task) => task switch
    {
        FarmTask.Till or FarmTask.Weed => "hoe",
        FarmTask.Sow => "seeds",
        FarmTask.Water => _colony!.Tools.Any(t => t.Kind == ToolKind.Bucket) ? "bucket_full" : "waterskin",
        _ => "basket_empty",
    };

    private string FarmPoseOf(FarmTask task, float stroke) => task switch
    {
        FarmTask.Till or FarmTask.Weed => Hoe[SwingFrame(stroke)],

        // Inclina o balde junto do pé, espera a terra beber e se ergue.
        FarmTask.Water => stroke switch { < 0.6f => "dip_0", < 0.7f => "dip_1", < 0.92f => "haul_stand", _ => "dip_1" },
        _ => stroke < 0.7f ? Reach[stroke is > 0.08f and < 0.6f ? 0 : 1] : Reach[stroke < 0.94f ? 2 : 1],
    };

    private static string? FarmSoundOf(FarmTask task, int frame) => task switch
    {
        FarmTask.Till or FarmTask.Weed => frame == HammerFrame + 1 ? "strike" : null,
        FarmTask.Water => frame == ReachFrame ? "water" : null,
        _ => frame == ReachFrame ? "rustle" : null,
    };

    /// <summary>A terra por baixo de tudo, a cerca do fundo, o milho por fileira e a cerca da frente.</summary>
    private void AddField(Building field, Vector2 at, List<(float Depth, Action Draw)> items)
    {
        if (!field.IsComplete)
        {
            AddPen(field, FieldSprite, at, items);
            return;
        }

        var center = at + PenCenter;
        var cells = CellsOf(field).ToList();
        items.Add((at.Y - 17f, DrawAs(PickOf(field), () =>
        {
            foreach (var cell in cells)
            {
                DrawSprite(cell.Soil, _toWorld(cell.Cell));
            }

            DrawSprite("field_back", center);
        }
        )));
        foreach (var cell in cells.Where(c => c.Corn is not null))
        {
            var ground = _toWorld(cell.Cell);
            items.Add((ground.Y, DrawAs(PickOf(field), () => DrawSprite(cell.Corn!, ground, 1f, cell.Tint))));
        }

        items.Add((at.Y + PenFrontDepth + 16f, DrawAs(PickOf(field), () => DrawSprite("field_front", center))));
    }

    private void DrawFieldGhost(GridPosition cell, Color tint)
    {
        for (var i = 0; i < 4; i++)
        {
            DrawSprite("field_soil_0", _toWorld(new GridPosition(cell.X + (i % 2), cell.Y + (i / 2))), 1f, tint);
        }

        DrawSprite("field_back", _toWorld(cell) + PenCenter, 1f, tint);
        DrawSprite("field_front", _toWorld(cell) + PenCenter, 1f, tint);
    }
}
