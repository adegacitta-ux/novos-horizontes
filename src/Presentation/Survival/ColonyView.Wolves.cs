using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>As pegadas no caminho dos lobos e o jeito de eles surgirem e sumirem na toca, para os dois mundos.</summary>
public partial class ColonyView
{
    private const float PresenceSeconds = 1.6f;
    private const float PrintsSeconds = 2.5f;

    /// <summary>Medidas em células: distância entre passos, entre os dois rastros e entre as patas de um rastro.</summary>
    private const float PawStep = 0.3f;
    private const float PackGap = 0.17f;
    private const float PawGap = 0.05f;

    /// <summary>No 2D a câmera fica mais longe do chão, e a pata é desenhada maior para se ler.</summary>
    private const float FlatPawScale = 1.3f;

    /// <summary>Almofada e dedos de uma pata: para a frente, para o lado, comprimento e largura.</summary>
    private static readonly (float Ahead, float Aside, float Length, float Width)[] Paw =
    [
        (0f, 0f, 0.085f, 0.1f),
        (0.075f, -0.05f, 0.05f, 0.034f), (0.105f, -0.018f, 0.055f, 0.034f),
        (0.105f, 0.018f, 0.055f, 0.034f), (0.075f, 0.05f, 0.05f, 0.034f),
    ];

    private readonly Dictionary<int, float> _presence = [];

    /// <summary>Quanto cada bicho sai da neblina: surge ao entrar onde já se viu e some ao voltar para a parte coberta.</summary>
    private readonly Dictionary<int, float> _sighted = [];
    private const float SightSeconds = 0.8f;

    private readonly List<PawMark> _pawMarks = [];
    private IReadOnlyList<GridPosition>? _pawTrail;
    private float _pawsShown;

    /// <summary>Uma marca no chão: o centro e os eixos, já do tamanho dela, no plano do 2D.</summary>
    public readonly record struct PawMark(Vector2 At, Vector2 Ahead, Vector2 Aside);

    /// <summary>Marcas das patas no caminho dos lobos. Vazio quando não há pegadas.</summary>
    public IReadOnlyList<PawMark> PawMarks => _pawsShown > 0.01f ? _pawMarks : [];

    /// <summary>Quanto as pegadas aparecem, de 0 a 1: as frescas são mais fundas.</summary>
    public float PawStrength => _pawsShown;

    public bool IsPrintInSnow => _colony!.SnowCover > ClimateRule.FullSnow / 3;

    /// <summary>Quanto o bicho já aparece, de 0 a 1. O lobo sai da sombra da toca e some nela.</summary>
    public float PresenceOf(Animal animal) =>
        (animal.Kind == AnimalKind.Wolf ? _presence.GetValueOrDefault(animal.Id, 1f) : 1f) * _sighted.GetValueOrDefault(animal.Id, SeenAt(animal.Position));

    /// <summary>Se o lobo está parado de olho no acampamento.</summary>
    public bool IsWatching(Animal animal) => animal is { Kind: AnimalKind.Wolf, StepTarget: null, IsLeaving: false };

    private void ForgetWolves()
    {
        _presence.Clear();
        _sighted.Clear();
        _pawMarks.Clear();
        _pawTrail = null;
        _pawsShown = 0f;
    }

    private void UpdateWolves(double delta)
    {
        foreach (var gone in _presence.Keys.Where(id => !_colony!.Animals.Any(a => a.Id == id)).ToList())
        {
            _presence.Remove(gone);
        }

        SightAnimals((float)delta / SightSeconds);
        foreach (var wolf in _colony!.Animals.Where(a => a.Kind == AnimalKind.Wolf))
        {
            var away = PositionOf(wolf).DistanceTo(_toWorld(wolf.Home)) / _toWorld(new(1, 0)).DistanceTo(_toWorld(new(0, 0)));
            var known = _presence.GetValueOrDefault(wolf.Id, away < 1.6f ? 0f : 1f);
            _presence[wolf.Id] = wolf.IsLeaving
                ? Mathf.Min(known, Mathf.Clamp(away, 0f, 1f))
                : Mathf.MoveToward(known, 1f, (float)delta / PresenceSeconds);
        }

        var age = _colony.WolfTracks;
        if (age is not null && !ReferenceEquals(_pawTrail, _colony.WolfTrail))
        {
            _pawTrail = _colony.WolfTrail;
            MarkPaws(_pawTrail);
        }

        var strength = age switch { TrackAge.Fresh => 1f, TrackAge.Old => 0.4f, _ => 0f };
        _pawsShown = Mathf.MoveToward(_pawsShown, strength, (float)delta / PrintsSeconds);
    }

    private void SightAnimals(float step)
    {
        if (_sighted.Count > 0)
        {
            foreach (var gone in _sighted.Keys.Except(_colony!.Animals.Select(a => a.Id)).ToList())
            {
                _sighted.Remove(gone);
            }
        }

        foreach (var animal in _colony!.Animals)
        {
            var goal = _colony.IsRevealed(animal.Position) ? 1f : 0f;
            _sighted[animal.Id] = Mathf.MoveToward(_sighted.GetValueOrDefault(animal.Id, goal), goal, step);
        }
    }

    /// <summary>Dois rastros lado a lado, um de cada lobo, que ondulam um pouco em volta do caminho.</summary>
    private void MarkPaws(IReadOnlyList<GridPosition> trail)
    {
        _pawMarks.Clear();
        var origin = _toWorld(new(0, 0));
        var (east, south) = (_toWorld(new(1, 0)) - origin, _toWorld(new(0, 1)) - origin);
        Vector2 OnPlane(Vector2 cells) => (east * cells.X) + (south * cells.Y);

        var (walked, next, count) = (0f, 0f, 0);
        for (var i = 1; i < trail.Count; i++)
        {
            var from = new Vector2(trail[i - 1].X, trail[i - 1].Y);
            var way = new Vector2(trail[i].X, trail[i].Y) - from;
            var length = way.Length();
            way /= length;
            var side = new Vector2(-way.Y, way.X);
            for (; next < walked + length; next += PawStep, count++)
            {
                foreach (var wolf in (ReadOnlySpan<int>)[-1, 1])
                {
                    var sway = Mathf.Sin((next * 1.3f) + (wolf * 1.9f)) * 0.06f;
                    var foot = (count + wolf) % 4 < 2 ? PawGap : -PawGap;
                    var paw = from + (way * (next - walked + (wolf * 0.05f))) + (side * ((wolf * PackGap) + sway + foot));
                    foreach (var (ahead, aside, size, width) in Paw)
                    {
                        _pawMarks.Add(new PawMark(
                            origin + OnPlane(paw + (way * ahead) + (side * aside)), OnPlane(way * size), OnPlane(side * width)));
                    }
                }
            }

            walked += length;
        }
    }

    private void DrawPaws()
    {
        var marks = PawMarks;
        if (marks.Count == 0 || _zoom < 0.5f)
        {
            return;
        }

        var (hollow, rim) = IsPrintInSnow
            ? (new Color(0.13f, 0.18f, 0.28f), new Color(1f, 1f, 1f, 0.35f))
            : (new Color(0.03f, 0.02f, 0.01f), new Color(0.62f, 0.50f, 0.33f, 0.55f));
        for (var i = 0; i < marks.Count; i++)
        {
            var mark = marks[i];
            if (!_screen.HasPoint(mark.At) || !IsSeenAt(mark.At))
            {
                continue;
            }

            var pad = marks[i - (i % Paw.Length)].At;
            DrawSetTransformMatrix(new Transform2D(mark.Ahead * FlatPawScale, mark.Aside * FlatPawScale, pad + ((mark.At - pad) * FlatPawScale)));
            if (i % Paw.Length == 0)
            {
                // Terra revirada em volta da pata, para a marca se destacar do capim.
                DrawTextureRect(SoftDot, new Rect2(-1.7f, -1.9f, 4.4f, 3.8f), false, rim with { A = rim.A * _pawsShown });
            }

            // O ponto é macio na borda, e por isso é desenhado um pouco maior que a marca.
            var spot = new Rect2(-0.9f, -0.9f, 1.8f, 1.8f);
            DrawTextureRect(SoftDot, spot, false, hollow with { A = _pawsShown });
            DrawTextureRect(SoftDot, spot, false, hollow with { A = _pawsShown });
        }

        DrawSetTransform(Vector2.Zero);
    }
}
