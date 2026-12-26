using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Quem lidera nunca some atrás de uma construção ou de uma árvore: aparece por cima dela, apagado.</summary>
public partial class ColonyView
{
    private const float SeeThroughOpacity = 0.45f;

    /// <summary>Opacidade de quem está sendo desenhado por cima do que o cobre; nula no desenho comum.</summary>
    private float? _seeThrough;

    private void ShowFounderThrough()
    {
        var founder = _colony!.Founder;
        if (Arrival is not null || !founder.IsAlive || IsInside(founder))
        {
            return;
        }

        var at = PositionOf(founder) + _offsets.GetValueOrDefault(founder.Id);
        if (!IsCovered(at))
        {
            return;
        }

        _seeThrough = SeeThroughOpacity;
        DrawPerson(founder, at);
        _seeThrough = null;
    }

    /// <summary>Se há algo alto diante deste ponto, perto o bastante para tapar uma pessoa.</summary>
    private bool IsCovered(Vector2 at)
    {
        return _colony!.Buildings.Any(b => HeightOf(b) is > 0f and var height && Covers(_toWorld(b.Position), 52f, height))
            || _colony.Nodes.Any(n => n is { Kind: NodeKind.Tree, Stage: TreeStage.Adult } && Covers(_toWorld(n.Position), 24f, 66f));

        bool Covers(Vector2 foot, float side, float height) =>
            foot.Y > at.Y + 1f && foot.Y - at.Y < height && Mathf.Abs(foot.X - at.X) < side;
    }

    private static float HeightOf(Building building) => building.Kind switch
    {
        BuildingKind.Storehouse => 105f,
        BuildingKind.Workshop or BuildingKind.Market or BuildingKind.Bank => 80f,
        BuildingKind.Tent => TopOf(building) + 6f,
        BuildingKind.Board => 56f,
        _ => 0f,
    };
}
