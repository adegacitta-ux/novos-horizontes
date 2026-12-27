using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.World;

/// <summary>Uma planta de enfeite. O lugar é em células, e o centro de cada célula é um número inteiro.</summary>
/// <param name="IsLow">Rente ao chão: fica sempre debaixo de quem passa e some com a neve.</param>
public readonly record struct Plant(string Model, Vector2 At, GridPosition Cell, float Yaw, float Size, bool IsLow);

public enum CreatureKind
{
    Crab,
    Wader,
    Songbird,
    Butterfly,
    Duck,
    Frog,
    Fish,
}

/// <summary>Um bicho de enfeite e os pontos por onde ele anda, todos ligados em linha reta por chão, ou água, livre.</summary>
/// <param name="Mate">Lugar no bando, a partir de zero; quem é do mesmo bando tem o mesmo <paramref name="Seed"/>.</param>
/// <param name="Escape">A água para onde a rã pula.</param>
public sealed record Dweller(CreatureKind Kind, int Seed, int Mate, IReadOnlyList<GridPosition> Range, Vector2 Escape = default)
{
    public GridPosition Home => Range[0];
}

/// <summary>
/// Plantas e bichos que dão vida à costa, à mata e à lagoa. É só aparência: nasce do terreno, sempre igual para o mesmo mapa, não
/// entra na partida salva e ninguém colhe nem caça. Sai do lugar onde há construção, recurso ou trilha.
/// </summary>
public sealed class Landscape
{
    /// <summary>Até onde um bicho passeia, em células, e em quantos pontos ele para.</summary>
    private const int Roam = 4;
    private const int MaxStops = 6;

    /// <summary>Em volta da fogueira só há chão batido.</summary>
    private const int CampClearing = 2;

    private readonly WorldMap _map;
    private readonly IReadOnlyList<IReadOnlyList<GridPosition>> _ponds;
    private readonly HashSet<GridPosition> _pondCells;
    private readonly HashSet<GridPosition> _lagoonCells;
    private readonly List<GridPosition> _sand = [];
    private readonly List<GridPosition> _forest = [];
    private readonly List<GridPosition> _forestEdge = [];
    private HashSet<GridPosition> _windTrees = [];
    private HashSet<GridPosition> _logs = [];
    private bool _isUnsettled;
    private readonly bool?[] _bare;
    private readonly bool?[] _open;
    private Colony _colony = null!;
    private Func<GridPosition, bool> _isKept = _ => false;
    private (int, int, GridPosition) _seen = (-1, -1, default);

    public Landscape(WorldMap map)
    {
        _map = map;
        (_bare, _open) = (new bool?[map.Width * map.Height], new bool?[map.Width * map.Height]);
        var lagoons = Lagoons.Of(map);
        _lagoonCells = [.. lagoons.SelectMany(l => l)];
        _ponds = [.. lagoons.SelectMany(Lagoons.StillPartsOf)];
        _pondCells = [.. _ponds.SelectMany(p => p)];
        foreach (var cell in map.Positions())
        {
            switch (map.GetTerrain(cell))
            {
                case TerrainType.Sand when !Touches(cell, _lagoonCells.Contains):
                    _sand.Add(cell);
                    break;
                case TerrainType.Forest:
                    _forest.Add(cell);
                    break;
                case TerrainType.Grass when Touches(cell, c => Is(c, TerrainType.Forest)):
                    _forestEdge.Add(cell);
                    break;
                default:
                    break;
            }
        }
    }

    public IReadOnlyList<Plant> Plants { get; private set; } = [];

    public IReadOnlyList<Dweller> Dwellers { get; private set; } = [];

    /// <summary>Sobe a cada vez que as plantas mudam, para quem as desenha saber que precisa refazer.</summary>
    public int Version { get; private set; }

    /// <summary>Refaz tudo se surgiu construção ou trilha. <paramref name="isKept"/> diz onde nada pode nascer.</summary>
    public void Update(Colony colony, Func<GridPosition, bool> isKept)
    {
        var now = (colony.Buildings.Count, colony.TrailVersion, colony.Camp);
        if (ReferenceEquals(colony, _colony) && now == _seen)
        {
            if (_isUnsettled)
            {
                Dwellers = [.. Settle()];
                _isUnsettled = false;
            }

            return;
        }

        // Com a partida andando, os bichos ficam para o quadro seguinte: tudo em um só daria um tranco na ilha maior.
        _isUnsettled = ReferenceEquals(colony, _colony);

        (_colony, _seen, _isKept) = (colony, now, isKept);
        Array.Clear(_bare);
        Array.Clear(_open);
        Plants = [.. Scatter()];
        _windTrees = [.. Plants.Where(p => p.Model.StartsWith("wind_tree", StringComparison.Ordinal)).Select(p => p.Cell)];
        _logs = [.. Plants.Where(p => p.Model == "fallen_log").Select(p => p.Cell)];
        if (!_isUnsettled)
        {
            Dwellers = [.. Settle()];
        }

        Version++;
    }

    /// <summary>Se há uma árvore torta na célula: quem passa dá a volta, como nas da mata.</summary>
    public bool IsWindTree(GridPosition cell) => _windTrees.Contains(cell);

    /// <summary>Para que lado abrir o passo na diagonal que cruza um tronco caído, que fica na quina de cima da célula dele; zero sem tronco.</summary>
    public Vector2 AwayFromLog(GridPosition from, GridPosition to)
    {
        // A quina que a diagonal cruza é a de cima da célula de maiores coordenadas entre as quatro.
        if (!_logs.Contains(new GridPosition(Math.Max(from.X, to.X), Math.Max(from.Y, to.Y))))
        {
            return Vector2.Zero;
        }

        return (to.X - from.X) * (to.Y - from.Y) < 0 ? -Vector2.One.Normalized() : new Vector2(1f, -1f).Normalized();
    }

    private static float Roll(GridPosition cell, int salt) => Sprites.Vary(cell.X, cell.Y, salt, 1000) / 1000f;

    private static Vector2 Center(GridPosition cell) => new(cell.X, cell.Y);

    private static GridPosition CellAt(Vector2 at) => new(Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y));

    private bool Is(GridPosition cell, TerrainType terrain) => _map.Contains(cell) && _map.GetTerrain(cell) == terrain;

    private static bool Touches(GridPosition cell, Func<GridPosition, bool> isIt) => Lagoons.NeighborsOf(cell).Any(isIt);

    private bool IsBySea(GridPosition cell) => Touches(cell, c => !_map.Contains(c) || (Is(c, TerrainType.Water) && !_lagoonCells.Contains(c)));

    /// <summary>Chão sem construção, trilha, nada da história nem o acampamento.</summary>
    private bool IsBare(GridPosition cell) => _map.Contains(cell) && Remember(_bare, cell, c =>
        !_isKept(c) && !_colony.IsTrail(c) && _colony.BuildingAt(c) is null && c.DistanceTo(_colony.Camp) > CampClearing);

    /// <summary>Chão livre também de árvore, arbusto e pedra.</summary>
    private bool IsOpen(GridPosition cell) => IsBare(cell) && Remember(_open, cell, c => _colony.NodeAt(c) is null);

    /// <summary>A mesma célula é perguntada muitas vezes em cada conta: a resposta vale até a próxima.</summary>
    private bool Remember(bool?[] answers, GridPosition cell, Func<GridPosition, bool> ask) => answers[(cell.Y * _map.Width) + cell.X] ??= ask(cell);

    private IEnumerable<Plant> Scatter()
    {
        foreach (var cell in _sand.Where(c => Roll(c, 201) < 0.75f && !IsBySea(c) && IsOpen(c)))
        {
            // O capim segura a areia do alto da praia; a árvore torta é rara e fica longe de outra e de construções.
            if (Roll(cell, 202) < 0.13f && !Around(cell).Any(c => Is(c, TerrainType.Sand) && Roll(c, 202) < Roll(cell, 202)) && Around(cell).All(IsOpen))
            {
                yield return Put(Roll(cell, 203) < 0.5f ? "wind_tree_a" : "wind_tree_b", cell, 0, 0.2f, 0.85f, 1.15f, false) with
                {
                    // Todas deitadas para o mesmo lado, que é o do vento.
                    Yaw = Mathf.DegToRad(135f + ((Roll(cell, 204) - 0.5f) * 30f)),
                };
                continue;
            }

            for (var i = 0; i < 1 + (int)(Roll(cell, 205) * 2.99f); i++)
            {
                yield return Put(Roll(cell, 206 + i) < 0.5f ? "dune_grass_a" : "dune_grass_b", cell, 1 + i, 0.42f, 0.8f, 1.25f, true);
            }
        }

        foreach (var cell in _forest.Where(IsBare))
        {
            if (Roll(cell, 211) < 0.62f)
            {
                for (var i = 0; i < 1 + (int)(Roll(cell, 212) * 1.99f); i++)
                {
                    yield return Put(Roll(cell, 213 + i) < 0.5f ? "fern_a" : "fern_b", cell, 4 + i, 0.45f, 0.75f, 1.2f, true);
                }
            }

            if (Roll(cell, 215) < 0.17f)
            {
                yield return Put(Roll(cell, 216) < 0.7f ? "mushrooms_a" : "mushrooms_b", cell, 6, 0.4f, 0.8f, 1.15f, true);
            }

            if (Roll(cell, 217) < 0.08f)
            {
                // Atrás da árvore da célula, onde ninguém passa.
                yield return Put("fallen_log", cell, 7, 0f, 0.85f, 1.1f, false) with { At = Center(cell) + new Vector2(-0.34f, -0.36f) };
            }
        }

        foreach (var cell in _forestEdge.Where(c => Roll(c, 218) < 0.22f && IsBare(c)))
        {
            yield return Put(Roll(cell, 219) < 0.5f ? "fern_a" : "fern_b", cell, 8, 0.42f, 0.6f, 0.95f, true);
        }

        foreach (var water in _lagoonCells)
        {
            var side = 0;
            var share = _pondCells.Contains(water) ? 0.45f : 0.14f;
            foreach (var land in Lagoons.NeighborsOf(water))
            {
                side++;

                // Sobram vãos para quem vem buscar água, e no riacho as moitas são raras.
                if (_lagoonCells.Contains(land) || Is(land, TerrainType.Ford) || _colony.BuildingAt(land) is not null || Roll(water, 220 + side) > (_colony.IsTrail(land) ? share * 0.55f : share))
                {
                    continue;
                }

                var outward = Center(land) - Center(water);
                for (var i = 0; i < 2 + (int)(Roll(water, 225 + side) * 1.99f); i++)
                {
                    var salt = 230 + (side * 4) + i;
                    var along = -0.34f + (i * 0.3f) + (Roll(water, salt) * 0.16f);
                    var at = Center(water) + (outward * (0.36f + (0.1f * Roll(water, salt + 20)))) + (new Vector2(outward.Y, outward.X) * along);
                    yield return new Plant(
                        Roll(water, salt + 40) < 0.5f ? "reeds_a" : "reeds_b", at, water, Roll(water, salt + 60) * Mathf.Tau, 0.75f + (0.4f * Roll(water, salt + 80)), false);
                }
            }
        }
    }

    private static Plant Put(string model, GridPosition cell, int index, float spread, float least, float most, bool isLow)
    {
        var salt = 300 + (index * 4);
        var at = Center(cell) + (new Vector2(Roll(cell, salt) - 0.5f, Roll(cell, salt + 1) - 0.5f) * 2f * spread);
        return new Plant(model, at, cell, Roll(cell, salt + 2) * Mathf.Tau, Mathf.Lerp(least, most, Roll(cell, salt + 3)), isLow);
    }

    private static IEnumerable<GridPosition> Around(GridPosition cell)
    {
        for (var i = 0; i < 9; i++)
        {
            if (i != 4)
            {
                yield return new GridPosition(cell.X + (i % 3) - 1, cell.Y + (i / 3) - 1);
            }
        }
    }

    private IEnumerable<Dweller> Settle()
    {
        bool IsBeach(GridPosition cell) => Is(cell, TerrainType.Sand) && IsOpen(cell);
        foreach (var cell in _sand.Where(c => Roll(c, 240) < 0.13f && IsBeach(c)))
        {
            yield return new Dweller(CreatureKind.Crab, SeedOf(cell, 1), 0, RangeFrom(cell, 2, IsBeach));
        }

        // O bando ocupa mais que uma célula: em volta dele também não há construção.
        bool IsWide(GridPosition cell) => IsBeach(cell) && Around(cell).All(c => _colony.BuildingAt(c) is null);
        foreach (var cell in _sand.Where(c => Roll(c, 241) < 0.035f && IsBySea(c) && IsWide(c)))
        {
            for (var i = 0; i < 2 + (int)(Roll(cell, 242) * 1.99f); i++)
            {
                yield return new Dweller(CreatureKind.Wader, SeedOf(cell, 2), i, RangeFrom(cell, Roam, IsWide));
            }
        }

        bool IsClearing(GridPosition cell) => (Is(cell, TerrainType.Grass) || Is(cell, TerrainType.Forest)) && IsOpen(cell);
        foreach (var cell in _forestEdge.Concat(_forest).Where(c => Roll(c, 243) < 0.09f && IsClearing(c)))
        {
            yield return new Dweller(CreatureKind.Songbird, SeedOf(cell, 3), 0, RangeFrom(cell, Roam, IsClearing));
        }

        foreach (var cell in _forestEdge.Where(c => Roll(c, 244) < 0.16f && IsClearing(c)))
        {
            yield return new Dweller(CreatureKind.Butterfly, SeedOf(cell, 4), 0, [cell]);
        }

        foreach (var pond in _ponds)
        {
            for (var i = 0; i < (pond.Count < 3 ? 0 : Math.Min(5, 1 + (pond.Count / 3))); i++)
            {
                yield return new Dweller(CreatureKind.Duck, SeedOf(pond[0], 5), i, RangeFrom(pond[0], Roam, pond.Contains));
            }

            for (var i = 0; i < Math.Min(18, pond.Count * 2); i++)
            {
                yield return new Dweller(CreatureKind.Fish, SeedOf(pond[0], 6) + i, i, [pond[i % pond.Count]]);
            }
        }

        bool IsBank(GridPosition cell) =>
            _map.Contains(cell) && _map.GetTerrain(cell) is not (TerrainType.Water or TerrainType.Ford) && Pathfinder.IsWalkable(_map, cell) && IsOpen(cell);
        foreach (var water in _lagoonCells)
        {
            var share = _pondCells.Contains(water) ? 0.45f : 0.1f;
            foreach (var land in Lagoons.NeighborsOf(water).Where(c => Roll(c, 245) < share && !_lagoonCells.Contains(c) && IsBank(c)))
            {
                // A rã fica do lado da água, com o pulo pronto.
                yield return new Dweller(CreatureKind.Frog, SeedOf(land, 7), 0, RangeFrom(land, 1, c => IsBank(c) && Touches(c, _lagoonCells.Contains)), Center(water));
            }
        }
    }

    private static int SeedOf(GridPosition cell, int kind) => Sprites.Vary(cell.X, cell.Y, 260 + kind, 100000);

    /// <summary>Células perto de <paramref name="home"/> que se ligam entre si, duas a duas, sem sair do lugar permitido.</summary>
    private static List<GridPosition> RangeFrom(GridPosition home, int reach, Func<GridPosition, bool> isAllowed)
    {
        var stops = new List<GridPosition> { home };
        var near = new List<GridPosition>();
        for (var y = -reach; y <= reach; y++)
        {
            for (var x = -reach; x <= reach; x++)
            {
                near.Add(new GridPosition(home.X + x, home.Y + y));
            }
        }

        foreach (var cell in near.Where(c => c != home && isAllowed(c)).OrderBy(c => Roll(c, 250)))
        {
            if (stops.Count == MaxStops)
            {
                break;
            }

            if (stops.TrueForAll(stop => IsClear(stop, cell, isAllowed)))
            {
                stops.Add(cell);
            }
        }

        return stops;
    }

    private static bool IsClear(GridPosition from, GridPosition to, Func<GridPosition, bool> isAllowed)
    {
        var steps = from.DistanceTo(to) * 4;
        for (var i = 1; i < steps; i++)
        {
            if (!isAllowed(CellAt(Center(from).Lerp(Center(to), (float)i / steps))))
            {
                return false;
            }
        }

        return true;
    }
}
