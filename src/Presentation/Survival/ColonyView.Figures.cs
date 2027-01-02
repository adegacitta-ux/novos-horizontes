using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Succession;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Como uma pessoa aparece neste quadro. Posições e direções ficam no plano do jogo; quem desenha escolhe o traço, 2D ou 3D.</summary>
/// <param name="Work">Célula em que as mãos trabalham.</param>
/// <param name="Held">O que ela leva, com os nomes de data/sprites/held.json.</param>
/// <param name="Beside">O que ela apoiou no chão.</param>
public readonly record struct Figure(
    Person Person, Vector2 At, Vector2 Facing, string Pose, bool IsMoving, bool IsSitting, GridPosition? Work, string? Held, string? Beside);

/// <summary>O que esta vista decide sobre cada pessoa e serve também ao mundo em 3D.</summary>
public partial class ColonyView
{
    /// <summary>Se quem desenha é o mundo em 3D: esta vista só decide lugares, posturas e sons.</summary>
    public bool Is3D
    {
        get => _is3D;
        set
        {
            _is3D = value;
            _shoreSpots.Clear();
            _standingSpots.Clear();
        }
    }

    private bool _is3D;

    /// <summary>No 3D, leva à tela um ponto do plano, tantos pixels acima do chão.</summary>
    public Func<Vector2, float, Vector2?>? Projection { get; set; }

    /// <summary>Tempo das animações, parado em pausa.</summary>
    public double Clock => _clock;

    public bool IsNearEnough => IsClose;

    /// <summary>Aproximação da câmera do 3D, na mesma medida da do 2D.</summary>
    public void SetZoom(float zoom) => _zoom = zoom;

    /// <summary>Todos os que aparecem, inclusive os mortos, que viram túmulo.</summary>
    public IEnumerable<Figure> Figures => _colony is null ? []
        : Present.Where(p => !IsInside(p))
            .Select(p => FigureOf(p, PositionOf(p) + (Arrival is null ? _offsets.GetValueOrDefault(p.Id) : Vector2.Zero)));

    /// <summary>As posturas que estão à vista agora; os testes de cena perguntam por aqui.</summary>
    public string[] ShownPoses() => [.. Figures.Select(f => f.Pose)];

    public int LookFor(Person person) => LookOf(person);

    /// <summary>Altura em relação à de um adulto, e a fase da vida.</summary>
    public (float Size, LifeStage Stage) BodyOf(Person person) => (Stature * HeightOf(_colony!.AgeOf(person)), _colony.StageOf(person));

    public bool IsBenchSeat(Person person) => IsOnBench(person);

    public float StrokeFor(Person person) => StrokeOf(person);

    /// <summary>Se este é o instante em que o martelo ou o machado acerta.</summary>
    public bool IsStriking(Figure figure) => figure.Work is not null && WorkFrameOf(figure.Person) is HammerFrame + 1 or AxeFrame + 1;

    public bool IsPullingLine(Person person) => IsPulling(person);

    public IEnumerable<(Vector2 At, Vector2 Heading, float Left, bool IsSnow)> Footprints =>
        _footprints.Select(f => (f.At, f.Heading, 1f - (float)((_clock - f.Time) / FootprintSeconds), f.IsSnow));

    /// <summary>Cada volume guardado, com o nome do modelo.</summary>
    public IEnumerable<(string Name, Vector2 At)> Goods
    {
        get
        {
            var warehouses = _colony!.Buildings.Where(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true }).Select(b => _toWorld(b.Position)).ToList();
            var hasWarehouse = warehouses.Count > 0;
            return (hasWarehouse ? warehouses : [_toWorld(_colony.Camp)]).SelectMany(c => PilesAt(c, hasWarehouse));
        }
    }

    /// <summary>
    /// O desenho do barco do grupo: à deriva, depois o casco, que encolhe com as tábuas tiradas. Nulo quando não sobrou nada.
    /// Partidas anteriores ao naufrágio seguem com o barco inteiro.
    /// </summary>
    public string? BoatModel
    {
        get
        {
            if (_colony?.Wreck is not { } wreck)
            {
                return "boat";
            }

            if (Arrival is { IsSailing: true })
            {
                return "boat_adrift";
            }

            var capacity = _colony.Rules.Nodes[wreck.Kind].Capacity;
            var isBare = _colony.Discoveries.Any(d => d.Kind == DiscoveryKind.OldName && d.Place == wreck.Position);
            return wreck.Amount == 0 ? null : wreck.Amount * 2 <= capacity ? "wreck_0" : $"wreck_{(wreck.Amount == capacity ? 2 : 1)}{(isBare ? "_bare" : "")}";
        }
    }

    /// <summary>Onde o barco do grupo está, e o de passagem, se há um.</summary>
    public (Vector2 Own, Vector2? Passing) Boats => (Arrival?.Boat ?? _boat, PassingBoat);

    public Vector2 PassingHeading => _passing.Mooring - _passing.Sea;

    private static bool IsShore(NodeKind? kind) => kind is NodeKind.FreshWater or NodeKind.FishSpot;

    private bool IsAtShore(GridPosition? work) => work is { } cell && IsShore(_colony!.NodeAt(cell)?.Kind);

    private Figure FigureOf(Person person, Vector2 at)
    {
        if (!person.IsAlive)
        {
            return new Figure(person, at, Vector2.Down, "stand", false, false, null, null, null);
        }

        var work = WorkTargetOf(person);
        var direction = WorkshopOf(person) is { } workshop && work is not null ? _toWorld(person.Position) + WorkblockOf(person, workshop) - at
            : work is { } pile && IsSweeping(person) ? _toWorld(pile) + LitterPlace(pile) - at
            : work is { } target ? _toWorld(target) - (IsAtShore(work) ? _toWorld(person.Position) : at) : DirectionOf(person);
        var isSitting = direction is null && IsSeated(person);
        if (direction is { } looking && !_colony!.IsFendingWolf(person))
        {
            _facing[person.Id] = looking;
        }

        var facing = _facing.GetValueOrDefault(person.Id, Vector2.Down);
        if (isSitting && IsSitting(person))
        {
            facing = _toWorld(_colony!.LeisurePosition) - at;
        }
        else if (work is not null && IsScraping(person) == true)
        {
            facing = WayOfHide(at, facing);
        }
        else if (Arrival is null && FendingFrom(person) is { } wolf)
        {
            facing = _facing[person.Id] = wolf - at;
        }
        else if (direction is null && GestureShownBy(person) is { } gesture)
        {
            facing = gesture.Kind == GestureKind.Greet && GreetedBy(person) is { } met ? PositionOf(met) + _offsets.GetValueOrDefault(met.Id) - at : _toWorld(gesture.Cell) - at;
        }
        else if (work is null && direction is null && !isSitting && WeddingFacingOf(person, at) is { } couple)
        {
            facing = _facing[person.Id] = couple;
        }
        else if (work is null && direction is null && !isSitting && BoatFrom(person, at) is { } boat)
        {
            facing = _facing[person.Id] = boat;
        }
        else if (direction is null && IsOnWatch(person))
        {
            facing = _facing[person.Id] = WatchFacing(person, at);
        }
        else if (work is null && direction is null && !isSitting && person.Refreshing is null && Arrival is null && ChatPartnerOf(person) is { } partner)
        {
            facing = partner - at;
        }
        else if (direction is null && !isSitting && StallOf(person) is { } stall)
        {
            // De frente para o balcão.
            facing = _toWorld(stall.Position) - at;
        }
        else if (direction is null && SeaFrom(person) is { } sea)
        {
            facing = sea;
        }

        var held = HeldBy(person, work is not null, direction is null, isSitting);
        var isSettled = Arrival is null && person.StepTarget is null && !_shuffles.ContainsKey(person.Id);
        var beside = isSettled && held is null && !(work is not null && GatheredBy(person) == NodeKind.FreshWater) ? RestingItemOf(person, work is not null) : null;
        return new Figure(
            person, at, facing, PoseOf(person, work is not null, direction is not null, isSitting), direction is not null, isSitting, work, held, beside);
    }
}
