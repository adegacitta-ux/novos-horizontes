using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>As paradas que mostram quem cada um é: diante de um toco, de uma barraca ou das ferramentas de todos.</summary>
public partial class ColonyView
{
    /// <summary>Segundos que cada ferramenta passa nas mãos de quem as guarda.</summary>
    private const double SecondsPerTool = 2.6;

    /// <summary>O gesto em andamento, com a pessoa já parada no lugar.</summary>
    private Gesture? GestureShownBy(Person person) =>
        Arrival is null && person is { IsAlive: true, StepTarget: null, Refreshing: null } ? person.Gesture : null;

    private Vector2 GestureSpotOf(Person person, Gesture gesture)
    {
        var fromTarget = _toWorld(gesture.Cell) - _toWorld(person.Position);
        if (gesture.Kind == GestureKind.Greet)
        {
            return GreetingSpotOf(person, gesture);
        }

        return gesture.Kind switch
        {
            GestureKind.Stumps => fromTarget + new Vector2(fromTarget.X > 0 ? -24f : 24f, 7f),
            // O casco fica na água: quem lê o nome continua na praia.
            GestureKind.Found when gesture.Cell == _colony!.Wreck?.Position => Vector2.Zero,
            // Do lado da tábua antiga em que não está a lenha.
            GestureKind.Found when _colony!.Discoveries.Any(d => d.Kind == DiscoveryKind.OldBoard && d.Place == gesture.Cell) => fromTarget + new Vector2(22f, 10f),
            _ => fromTarget + OpenSpot(gesture.Cell, BuilderSpots),
        };
    }

    private string GesturePoseOf(Person person, Gesture gesture)
    {
        if (gesture.Kind == GestureKind.Tools)
        {
            // Olha a ferramenta, abaixa e a deixa no lugar.
            return ToolTurnOf(person) switch { < 0.45f => ToolInTurn(person) is null ? "reach_2" : "haul_stand", < 0.6f => "dip_1", < 0.85f => "dip_0", _ => "reach_1" };
        }

        if (gesture.Kind == GestureKind.Greet)
        {
            return GreetingPoseOf(person, gesture);
        }

        if (gesture.Kind == GestureKind.Scare)
        {
            // Dobra o corpo com a mão no machucado; quem só se assustou logo se endireita.
            return Mathf.PosMod((_clock / 4.5) + (person.Id * 0.3), 1.0) < (person.Wound is null ? 0.35 : 0.8) ? "dip_1" : "reach_1";
        }

        if (gesture.Kind == GestureKind.Found)
        {
            // Repara, abaixa para ver de perto e levanta devagar.
            return Mathf.PosMod((_clock / 5.0) + (person.Id * 0.3), 1.0) switch { < 0.2 => "reach_1", < 0.3 => "dip_1", < 0.75 => "dip_0", < 0.85 => "dip_1", _ => "reach_2" };
        }

        // De cabeça baixa; de vez em quando, a mão vai até o toco ou até a lona.
        var turn = Mathf.PosMod((_clock / 5.5) + (person.Id * 0.3), 1.0);
        return gesture.Kind == GestureKind.Stumps
            ? turn switch { < 0.55 => "reach_2", < 0.62 => "reach_1", < 0.85 => "reach_0", < 0.92 => "reach_1", _ => "stand" }
            : turn switch { < 0.5 => "reach_1", < 0.8 => "reach_2", _ => "stand" };
    }

    private float ToolTurnOf(Person person) => (float)Mathf.PosMod((_clock / SecondsPerTool) + (person.Id * 0.21), 1.0);

    /// <summary>A ferramenta que está sendo guardada agora, com o nome do desenho.</summary>
    private string? ToolInTurn(Person person)
    {
        var tools = _colony!.ToolsOnRack.Select(t => HeldNameOf(t.Kind)).OfType<string>().Distinct().ToList();
        return tools.Count == 0 ? null : tools[(int)Math.Floor((_clock / SecondsPerTool) + (person.Id * 0.21)) % tools.Count];
    }

    private string? HeldInGesture(Person person, Gesture gesture) =>
        gesture.Kind == GestureKind.Tools && ToolTurnOf(person) < 0.85f ? ToolInTurn(person) : null;

    private static string? HeldNameOf(ToolKind kind) => kind switch
    {
        ToolKind.Axe => "axe",
        ToolKind.Hammer => "hammer",
        ToolKind.Bucket => "bucket_empty",
        ToolKind.Spear => "spear",
        ToolKind.FishingRod => "rod",
        ToolKind.Basket or ToolKind.Net => "basket_empty",
        _ => null,
    };
}
