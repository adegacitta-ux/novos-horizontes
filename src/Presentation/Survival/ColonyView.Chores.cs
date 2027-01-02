using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A sujeira no chão, quem varre e quem passa a noite de vigia.</summary>
public partial class ColonyView
{
    /// <summary>Da ponta da tocha à base da chama, em pixels.</summary>
    private const float TorchWick = 2f;

    /// <summary>Cada monte, um pouco fora do meio da célula e menor quanto mais varrido. Vale para os dois mundos.</summary>
    public IEnumerable<(string Model, Vector2 At, float Size, GridPosition Cell)> LitterOnGround => _colony!.Litter
        .Where(l => SeenAt(l.Cell) > 0f)
        .Select(l => (((l.Cell.X * 7) + l.Cell.Y) % 2 == 0 ? "litter_a" : "litter_b", _toWorld(l.Cell) + LitterPlace(l.Cell),
            1f - (0.6f * Mathf.Min(1f, l.Work / (float)_colony.Rules.Chores.LitterMinutes)), l.Cell));

    /// <summary>Quem está de vigia, já no posto ou a caminho.</summary>
    public bool IsOnWatch(Person person) => Arrival is null && _colony!.Watcher == person;

    private static Vector2 LitterPlace(GridPosition cell) => new((((cell.X * 31) + (cell.Y * 17)) % 19) - 9, (((cell.X * 13) + (cell.Y * 29)) % 11) - 5);

    private void AddLitter(List<(float Depth, Action Draw)> items)
    {
        foreach (var (model, at, size, cell) in LitterOnGround)
        {
            if (_screen.HasPoint(at))
            {
                items.Add((at.Y - 4f, Veiled(cell, () => DrawSprite(model, at, size))));
            }
        }
    }

    /// <summary>Ao lado do monte, com a ponta da vassoura nele.</summary>
    private Vector2 SweeperSpot(Person person, GridPosition cell)
    {
        var pile = _toWorld(cell) + LitterPlace(cell) - _toWorld(person.Position);
        return pile + new Vector2(pile.X > 0 ? -13 : 13, 1);
    }

    private static bool IsSweeping(Person person) => person.Order?.Kind == OrderKind.Clean;

    /// <summary>A vassoura vai e volta. No 2D o corpo é o de quem se curva com as duas mãos à frente, e desce no fim de cada passada.</summary>
    private string SweepPoseOf(float stroke) => Is3D ? $"sweep_{SweepStep(stroke)}" : SweepStep(stroke) < 3 ? "reach_2" : "reach_1";

    /// <summary>Onde ficam as mãos de quem varre no 2D, em pixels a partir dos pés: esses desenhos não trazem o ponto da mão.</summary>
    private static Vector2? SweepGripOf(string pose, bool isBack) => (pose, isBack) switch
    {
        ("reach_2", false) => new Vector2(4.1f, -19f),
        ("reach_1", false) => new Vector2(7.8f, -10.7f),
        ("reach_2", true) => new Vector2(4.3f, -24.7f),
        ("reach_1", true) => new Vector2(8f, -21.3f),
        _ => null,
    };

    private static int SweepStep(float stroke) => stroke switch { < 0.14f => 0, < 0.28f => 1, < 0.42f => 2, < 0.62f => 3, < 0.76f => 2, < 0.9f => 1, _ => 0 };

    private string? BroomOf(Person person) => Is3D ? null : $"broom_{Math.Min(SweepStep(StrokeOf(person)), 2)}";

    /// <summary>O vigia olha para fora do fogo, e muda de lado de tempos em tempos.</summary>
    private Vector2 WatchFacing(Person person, Vector2 at)
    {
        var turn = (int)((_clock / 7.0) + person.Id);
        var outward = at - _toWorld(_colony!.Camp);
        return outward.Rotated((Chance(person.Id, turn, 9) - 0.5f) * 2.4f);
    }

    /// <summary>A chama na ponta da tocha, para o lado em que a pessoa está virada.</summary>
    private void DrawTorchFlame(Vector2 at, Vector2 grip, float side, bool isBack)
    {
        var torch = Sprites.HeldFrame("torch", isBack).At;
        var tip = torch.Position + grip + new Vector2(torch.Size.X * 0.72f, TorchWick);
        DrawSprite($"flame_{(int)(_clock * 7) % 3}", at + new Vector2(tip.X * side, tip.Y), 0.34f);
    }
}
