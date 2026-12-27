using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>
/// O que está sob o cursor no 2D. Cada desenho anota de quem é, e o clique procura do mais próximo ao mais distante, para
/// o telhado do armazém responder pelo armazém e não pela célula atrás dele.
/// </summary>
public partial class ColonyView
{
    public static readonly Color SelectionColor = new("e2b95c");
    private static readonly Color RefusedColor = new("d9614c");

    /// <summary>O que foi desenhado por último, de trás para a frente. Sem desenho, vale a caixa inteira.</summary>
    private readonly List<(Pick Pick, Texture2D? Texture, Rect2 Rect)> _drawn = [];
    private Pick? _drawing;

    /// <summary>O que o jogador escolheu e fica em destaque no chão.</summary>
    public Thing? Selected { get; set; }

    /// <summary>Folga do clique, em pixels do jogo, em volta de bichos, fontes e construções.</summary>
    private const float ClickSlack = 4f;

    private const double OrderSeconds = 0.7;

    /// <summary>Onde o último clique mandou agir, para o sinal no chão; some sozinho.</summary>
    private (GridPosition Place, bool IsAccepted)? _order;
    private double _orderAge;

    /// <summary>Responde ao clique com um anel que se fecha no lugar: dourado se a ordem vale, vermelho se não.</summary>
    public void ShowOrder(GridPosition place, bool isAccepted) => (_order, _orderAge) = ((place, isAccepted), 0);

    /// <summary>O tempo do sinal é o de quem joga, e corre também em pausa.</summary>
    public void AdvanceOrder(double delta)
    {
        _orderAge += delta;
        if (_orderAge >= OrderSeconds)
        {
            _order = null;
        }
    }

    /// <summary>Centro, meia largura em células e cor do sinal da última ordem; nulo quando já sumiu.</summary>
    public (Vector2 At, float Half, Color Color)? OrderMark
    {
        get
        {
            if (_order is not var (place, isAccepted) || Arrival is not null)
            {
                return null;
            }

            var age = (float)(_orderAge / OrderSeconds);
            return (_toWorld(place), Mathf.Lerp(0.95f, 0.4f, Mathf.Sqrt(age)), (isAccepted ? SelectionColor : RefusedColor) with { A = 1f - (age * age) });
        }
    }

    /// <summary>
    /// O que se vê neste ponto do mundo; nulo quando é só o chão. Quem erra um bicho, uma árvore ou uma construção por
    /// pouco, ou clica no vão entre os galhos, também acerta. Pessoas ficam de fora da folga, para não roubar o clique do chão.
    /// </summary>
    public Pick? ThingAt(Vector2 point, Predicate<Thing> isWanted)
    {
        if (DrawnAt(point, isWanted) is { } exact)
        {
            return exact;
        }

        for (var i = 0; IsBare(CellAt(point)) && i < 8; i++)
        {
            if (DrawnAt(point + (Vector2.FromAngle(i * Mathf.Pi / 4f) * ClickSlack), t => HasSlack(t) && isWanted(t)) is { } near)
            {
                return near;
            }
        }

        return null;
    }

    /// <summary>Se a célula não tem dono. A folga do vizinho não toma o clique de quem ocupa o chão apontado.</summary>
    public bool IsBare(GridPosition cell) =>
        _colony is { } colony && cell != colony.Camp && colony.AnimalAt(cell) is null && colony.BuildingAt(cell) is null
        && colony.NodeAt(cell) is null && !colony.IsCircleAt(cell) && !colony.Discoveries.Any(d => d.HasObject && d.Place == cell);

    /// <summary>O que aceita um clique que passou perto, igual no 2D e no 3D.</summary>
    public static bool HasSlack(Thing thing) => thing.Kind is ThingKind.Animal or ThingKind.Node or ThingKind.Building or ThingKind.Discovery;

    private Pick? DrawnAt(Vector2 point, Predicate<Thing> isWanted)
    {
        for (var i = _drawn.Count - 1; i >= 0; i--)
        {
            var (pick, texture, rect) = _drawn[i];
            if (isWanted(pick.Thing!.Value) && rect.HasPoint(point) && (texture is null || Sprites.IsSolid(texture, (point - rect.Position) / rect.Size)))
            {
                return pick;
            }
        }

        return null;
    }

    /// <summary>De quem são as pilhas neste lugar: do armazém mais perto ou, antes dele, do acampamento.</summary>
    public Pick OwnerOfGoods(Vector2 at)
    {
        var store = _colony!.Buildings.Where(b => b is { Kind: BuildingKind.Storehouse, IsComplete: true })
            .MinBy(b => _toWorld(b.Position).DistanceSquaredTo(at));
        return store is null ? CampPick : PickOf(store);
    }

    /// <summary>Centro e meia largura, em células, do destaque da coisa escolhida; nulo se ela não está à vista.</summary>
    public (Vector2 At, float Half)? SelectionMark
    {
        get
        {
            if (_colony is null || Selected is not { } thing || Arrival is not null)
            {
                return null;
            }

            switch (thing.Kind)
            {
                case ThingKind.Building when _colony.Buildings.FirstOrDefault(b => b.Id == thing.Id) is { } building:
                    return PenSpriteOf(building.Kind) is null
                        ? (_toWorld(building.Position), building.Kind switch
                        {
                            BuildingKind.Storehouse or BuildingKind.Workshop or BuildingKind.Bank => 0.95f,
                            BuildingKind.Benches => 1.5f,
                            BuildingKind.Torch => 0.4f,
                            _ => 0.75f,
                        })
                        : (_toWorld(building.Position) + PenCenter, 1.1f);
                case ThingKind.Person when Present.FirstOrDefault(p => p.Id == thing.Id) is { } person:
                    return (PositionOf(person) + _offsets.GetValueOrDefault(person.Id), 0.36f);
                case ThingKind.Animal when _colony.Animals.FirstOrDefault(a => a.Id == thing.Id) is { } animal:
                    return (PositionOf(animal), 0.4f);
                case ThingKind.WolfTrail when DenInSight is { } den:
                    return (_toWorld(den), 0.8f);
                case ThingKind.Node when _colony.Nodes.FirstOrDefault(n => n.Id == thing.Id) is { } node:
                    return (_toWorld(node.Position), node.Kind == NodeKind.Wreck ? 1.2f : 0.5f);
                case ThingKind.Vow when _colony.Vow is { } vow:
                    return (_toWorld(vow.Place), 0.5f);
                case ThingKind.StreetSign when StreetSign is { } sign:
                    return (sign, 0.4f);
                case ThingKind.Discovery when _colony.Discoveries.FirstOrDefault(d => d.HasObject && (int)d.Kind == thing.Id) is { } relic:
                    return (_toWorld(relic.Place), relic.Kind == DiscoveryKind.OldBoard ? 0.7f : 0.45f);
                case ThingKind.Camp:
                    return (_toWorld(_colony.Camp), 0.55f);
                case ThingKind.Boat when BoatAt(thing.Id) is { } boat:
                    return (boat, 1.2f);
                default:
                    return null;
            }
        }
    }

    /// <summary>O lugar de cada barco à vista: o do grupo (0) e o de quem visita (1).</summary>
    public Vector2? BoatAt(int id) => id == 0 ? _boat : PassingBoat;

    public Pick BoatPick(int id) => id == 0 && _colony?.Wreck is { } wreck ? new(wreck.Position, new Thing(ThingKind.Node, wreck.Id)) : new(CellAt(BoatAt(id) ?? _boat), new Thing(ThingKind.Boat, id));

    private GridPosition CellAt(Vector2 at)
    {
        var from = at - _toWorld(default);
        return new GridPosition(Mathf.RoundToInt((from.X / 64f) + (from.Y / 32f)), Mathf.RoundToInt((from.Y / 32f) - (from.X / 64f)));
    }

    /// <summary>A placa da rua, na beira do trecho mais pisado, fora do caminho de quem passa; nula sem rua.</summary>
    public Vector2? StreetSign => _colony?.Street is not { } street ? null
        : _toWorld(street.Place).Lerp(_toWorld(new(street.Place.X - 1, street.Place.Y - 1)), 0.4f);

    public Pick StreetPick => new(_colony!.Street!.Place, new Thing(ThingKind.StreetSign));

    public static Pick VowPick(Vow vow) => new(vow.Place, new Thing(ThingKind.Vow));

    /// <summary>Os objetos que contam algo do barco ou da ilha, com o nome do desenho. O que está no casco vai no desenho dele.</summary>
    public IEnumerable<(Discovery Relic, string Name)> Relics => _colony!.Discoveries
        .Where(d => d.HasObject && d.Place != _colony.Wreck?.Position)
        .Select(d => (d, d.Kind switch
        {
            DiscoveryKind.Paper => _colony.Decisions.Any(c => c.Choice == DilemmaChoice.Refuse) ? "relic_paper_sand" : "relic_paper",
            DiscoveryKind.OldName => "relic_prow",
            DiscoveryKind.Crates => "relic_crate",
            _ => "relic_board",
        }));

    public static Pick RelicPick(Discovery relic) => new(relic.Place, new Thing(ThingKind.Discovery, (int)relic.Kind));

    public Pick CampPick => new(_colony!.Camp, new Thing(ThingKind.Camp));

    public static Pick PickOf(Building building) => new(building.Position, new Thing(ThingKind.Building, building.Id));

    /// <summary>Um desenho que responde ao clique por alguma coisa.</summary>
    private Action DrawAs(Pick pick, Action draw) => () =>
    {
        _drawing = pick;
        draw();
        _drawing = null;
    };

    private void DrawSelection()
    {
        if (SelectionMark is var (at, half))
        {
            DrawRing(at, half, SelectionColor);
        }
    }

    private void DrawRing(Vector2 at, float half, Color color)
    {
        // As construções do 2D passam um pouco da própria célula; a folga deixa o destaque à vista em volta delas.
        var (wide, high) = (43f * half, 21.5f * half);
        Vector2[] ring = [at + new Vector2(0, -high), at + new Vector2(wide, 0), at + new Vector2(0, high), at + new Vector2(-wide, 0), at + new Vector2(0, -high)];
        DrawPolyline(ring, new Color(0, 0, 0, 0.45f * color.A), 4f, true);
        DrawPolyline(ring, color, 2.2f, true);
    }
}
