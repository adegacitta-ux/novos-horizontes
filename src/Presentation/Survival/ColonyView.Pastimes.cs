using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>O tempo livre na tela: a barraca que ganha conforto, as lições, os bichos, as pedras da trilha, as mudas e o passeio.</summary>
public partial class ColonyView
{
    /// <summary>O que cada nível de conforto acrescenta à barraca, com a altura em que é desenhado.</summary>
    private static readonly (string Sprite, float Depth)[] Comforts = [("home_rug", 2f), ("home_line", 22f), ("home_garden", 6f)];

    /// <summary>Segundos de cada vez na lição, e de cada gesto de quem calça a trilha.</summary>
    private const double LessonTurnSeconds = 5;
    private const double PaveGestureSeconds = 2.6;

    private static bool IsAt(Person person, PastimeKind pastime) => person.Order is { Kind: OrderKind.Pastime } order && order.Pastime == pastime;

    /// <summary>Onde as mãos trabalham no passatempo; nulo para quem só passeia.</summary>
    private GridPosition? PastimePlaceOf(Person person) => !_colony!.IsEnjoyingPastime(person) ? null : person.Order!.Pastime switch
    {
        PastimeKind.Home => WorkCellOf(person.Order.TargetId),
        PastimeKind.Animals => WorkCellOf(person.Order.TargetId),
        PastimeKind.Pave => person.Order.Cell,
        PastimeKind.Plant => _colony.Nodes.FirstOrDefault(n => n.Id == person.Order.TargetId)?.Position,
        PastimeKind.Teach or PastimeKind.Learn => LessonPlaceOf(person),
        _ => null,
    };

    /// <summary>A bancada, a árvore ou o arbusto que está entre quem ensina e quem aprende.</summary>
    private GridPosition? LessonPlaceOf(Person person)
    {
        if (_colony!.CompanionOf(person) is not { } other || !_colony.IsEnjoyingPastime(other)
            || person.Order!.Cell is not { } mine || other.Order!.Cell is not { } theirs)
        {
            return null;
        }

        if (person.Order.Place is { } place)
        {
            // Diante da água, os dois só conversam e olham; na mata, param junto da árvore.
            return _colony.NodeAt(place)?.Kind == NodeKind.FishSpot ? null : TreeBetween(mine, theirs);
        }

        if (person.Order.Skill == SkillKind.Handcraft)
        {
            return _colony.CraftPosition;
        }

        var kind = person.Order.Skill == SkillKind.Strength ? NodeKind.Tree : NodeKind.BerryBush;
        return _colony.Nodes.FirstOrDefault(n => n.Kind == kind && n.Position.DistanceTo(mine) <= 1 && n.Position.DistanceTo(theirs) <= 1)?.Position;
    }

    private GridPosition? TreeBetween(GridPosition mine, GridPosition theirs) => _colony!.Nodes
        .FirstOrDefault(n => n.Kind == NodeKind.Tree && n.Position.DistanceTo(mine) <= 1 && n.Position.DistanceTo(theirs) <= 1)?.Position;

    /// <summary>Na lição, um mostra ou tenta enquanto o outro acompanha, e depois trocam.</summary>
    private bool IsWatchingLesson(Person person)
    {
        if (!IsAt(person, PastimeKind.Teach) && !IsAt(person, PastimeKind.Learn))
        {
            return false;
        }

        if (person.Order!.Place is { } place && _colony!.NodeAt(place)?.Kind == NodeKind.FishSpot)
        {
            return true;
        }

        var pair = Math.Min(person.Id, person.Order!.TargetId ?? person.Id);
        var isTeachersTurn = (int)((_clock / LessonTurnSeconds) + (pair * 0.4)) % 2 == 0;
        return isTeachersTurn != IsAt(person, PastimeKind.Teach);
    }

    /// <summary>Lugar em volta do que se faz, a partir do centro dele.</summary>
    private Vector2 PastimeSpotOf(Person person, int index) => person.Order!.Pastime switch
    {
        PastimeKind.Pave => new Vector2(index % 2 == 0 ? -17 : 17, -3),
        PastimeKind.Plant => new Vector2(index % 2 == 0 ? -20 : 20, 5),
        PastimeKind.Teach => new Vector2(person.Order.Skill == SkillKind.Handcraft ? -36 : -25, 11),
        PastimeKind.Learn when person.Order.Skill == SkillKind.Handcraft => OpenSpot(PlaceOfWork(person)!.Value, [new(36, 12), new(-8, 27)]),
        PastimeKind.Learn => new Vector2(25, 10),

        _ => OpenSpot(PlaceOfWork(person)!.Value, HomeSpots(ComfortOf(person))),
    };

    /// <summary>Diante do que falta na barraca, e os outros lados dela para quando há algo construído ali.</summary>
    private static IEnumerable<Vector2> HomeSpots(int comfort)
    {
        Vector2[] spots = [new(45, 17), new(-46, 17), new(55, 9)];
        return spots.Skip(comfort).Concat(BuilderSpots);
    }

    private int ComfortOf(Person person) => _colony!.Buildings.FirstOrDefault(b => b.Id == person.Order!.TargetId)?.Comfort ?? 0;

    /// <summary>Quadro do gesto, para o som e as lascas acompanharem.</summary>
    private int PastimeFrameOf(Person person)
    {
        var tool = person.Order!.Pastime switch
        {
            _ when IsWatchingLesson(person) => StandFrame,
            PastimeKind.Home => HammerFrame,
            PastimeKind.Pave => IsLayingStone(person) ? StandFrame : HammerFrame,
            PastimeKind.Teach or PastimeKind.Learn => person.Order.Skill switch
            {
                SkillKind.Handcraft => HammerFrame,
                SkillKind.Strength => AxeFrame,
                _ => ReachFrame,
            },
            _ => StandFrame,
        };
        return tool switch
        {
            StandFrame => StandFrame,
            ReachFrame => StrokeOf(person) < 0.7f ? ReachFrame : StandFrame,
            _ => StrokeOf(person) < 0.55f ? tool : tool + 1,
        };
    }

    /// <summary>Quem calça a trilha ora assenta uma pedra, ora bate nela.</summary>
    private bool IsLayingStone(Person person) => (int)((_clock / PaveGestureSeconds) + (person.Id * 0.37)) % 2 == 0;

    /// <summary>Pose própria do passatempo; nulo quando vale a do trabalho parecido.</summary>
    private string? PastimePoseOf(Person person)
    {
        if (IsWatchingLesson(person))
        {
            // Quem ensina explica; quem aprende olha com atenção.
            return IsAt(person, PastimeKind.Teach) ? Talk[(int)(_clock * 1.7) % 2] : GestureRoll(person, 2.6) < 4 ? "hips" : "stand";
        }

        var stroke = StrokeOf(person);
        return person.Order!.Pastime switch
        {
            PastimeKind.Animals => stroke < 0.55f ? "dip_0" : stroke < 0.65f ? "dip_1" : "carry_stand",
            PastimeKind.Plant => stroke < 0.7f ? "dip_0" : "dip_1",
            PastimeKind.Pave when IsLayingStone(person) => stroke < 0.7f ? "dip_0" : "dip_1",
            _ => null,
        };
    }

    /// <summary>O que se leva a caminho do passatempo.</summary>
    private string? PastimeToolOf(Person person) => person.Order!.Pastime switch
    {
        PastimeKind.Home => "hammer",
        PastimeKind.Animals => "basket_empty",
        PastimeKind.Pave => "stones",
        PastimeKind.Plant => "basket_empty",
        PastimeKind.Teach when person.Order.Skill == SkillKind.Strength => "axe",
        PastimeKind.Teach when person.Order.Skill == SkillKind.Handcraft => "hammer",
        _ => null,
    };

    /// <summary>Lado do mar para quem parou na praia; nulo longe da água.</summary>
    private Vector2? SeaFrom(Person person)
    {
        if (!IsAt(person, PastimeKind.Stroll) || !_colony!.IsEnjoyingPastime(person))
        {
            return null;
        }

        var toSea = Vector2.Zero;
        for (var i = 0; i < 25; i++)
        {
            var cell = new GridPosition(person.Position.X + (i % 5) - 2, person.Position.Y + (i / 5) - 2);
            if (_colony.Map.Contains(cell) && _colony.Map.GetTerrain(cell) == TerrainType.Water)
            {
                toSea += _toWorld(cell) - _toWorld(person.Position);
            }
        }

        return toSea == Vector2.Zero ? null : toSea;
    }

    /// <summary>Quem passeia só se senta na areia, se o mar estiver de frente.</summary>
    private bool IsSittingByTheSea(Person person) => _colony!.CompanionOf(person) is null && SeaFrom(person) is { Y: >= 0 };

    /// <summary>
    /// Quanto o tapete, o varal ou o canteiro se afasta do lugar que tem na barraca, em células (x para a frente da porta, y para o fundo),
    /// porque as paredes da cabana e da casa ocupam mais chão. Nulo se não cabe: o telheiro de trabalho fica onde seria o varal.
    /// </summary>
    public Vector2? PlaceOfComfort(Building home, int comfort)
    {
        if (DwellingOf(home) is not { } house)
        {
            return comfort == 1 && (home.Stage != HomeStage.Tent || home.Rebuild is not null) ? new(0f, -0.12f) : Vector2.Zero;
        }

        return comfort switch
        {
            0 => IsLogNear(home, new(0.82f, 0f)) || IsLogNear(home, new(0.8f, -0.36f)) ? null : new(0.2f, 0f),
            1 => house.Form == "craft" ? null : new(0f, -0.2f),
            _ => IsLogNear(home, new(0.73f, 0.36f)) ? null : new(0.1f, 0f),
        };
    }

    /// <summary>Se um tronco da fogueira ocupa este ponto, em células a partir do centro da casa: ali não cabe mais nada.</summary>
    private bool IsLogNear(Building home, Vector2 place)
    {
        const float Room = 0.3f;
        var spot = new Vector2(home.Position.X + place.X, home.Position.Y - place.Y);
        return SeatLogs.Any(l => new[] { -14f, 0f, 14f }.Any(along => GridOf(_toWorld(_colony!.Camp) + OnGround(LogAngles[l.Index], LogRadius, along)).DistanceTo(spot) < Room));
    }

    /// <summary>Tapete, varal e canteiro de cada barraca, e o material do que está sendo feito.</summary>
    private void AddComforts(Building tent, Vector2 at, List<(float Depth, Action Draw)> items)
    {
        for (var i = 0; i < Comforts.Length && i < tent.Comfort; i++)
        {
            var (sprite, depth) = Comforts[i];
            if (PlaceOfComfort(tent, i) is not { } aside)
            {
                continue;
            }

            var place = at + Flat(aside.X, aside.Y);
            items.Add((at.Y + depth, () => DrawSprite(sprite, place)));
        }

        if (tent.ComfortWork > 0 || tent.Wood > 0)
        {
            var pile = at + (tent.Comfort switch { 0 => new Vector2(24, 14), 1 => new Vector2(-24, 14), _ => new Vector2(33, 7) });
            items.Add((pile.Y, () => DrawSprite("logs", pile, 0.6f)));
        }
    }
}
