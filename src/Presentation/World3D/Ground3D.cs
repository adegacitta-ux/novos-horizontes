using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Relevo da ilha e passagem entre o plano do jogo, em pixels da projeção isométrica, e o espaço 3D, em metros.
/// O relevo é só aparência: nasce do mapa e do mesmo contorno da praia do 2D, e a simulação não sabe dele.
/// </summary>
public sealed class Ground3D
{
    /// <summary>Lado de uma célula, em metros; igual ao de tools/art3d/things.py.</summary>
    public const float Cell = 1.75f;

    /// <summary>Pontos do relevo por célula, e profundidade máxima do fundo perto da ilha.</summary>
    public const int Detail = 4;
    public const float Depth = 4f;

    /// <summary>Quanto o lugar alto sobe acima do chão em volta, e a água sobre um vau, em metros.</summary>
    private const float HillHeight = 2.5f;
    private const float FordDepth = 0.22f;

    private readonly WorldView _world;
    private readonly Vector2 _origin;
    private readonly float[] _heights;

    public Ground3D(WorldMap map, WorldView world)
    {
        _world = world;
        _origin = world.ToWorld(new GridPosition(0, 0));
        (Columns, Rows) = ((map.Width * Detail) + 1, (map.Height * Detail) + 1);
        _heights = Shape(map);
    }

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>Lugar, em células, de um ponto do plano; o centro de cada célula é um número inteiro.</summary>
    public Vector2 CellOf(Vector2 plane)
    {
        var from = plane - _origin;
        return new Vector2((from.X / 64f) + (from.Y / 32f), (from.Y / 32f) - (from.X / 64f));
    }

    public Vector2 PlaneOf(Vector2 cell) => _origin + new Vector2((cell.X - cell.Y) * 32f, (cell.X + cell.Y) * 16f);

    /// <summary>Ponto do plano em 3D, sobre o chão.</summary>
    public Vector3 At(Vector2 plane, float above = 0f)
    {
        var cell = CellOf(plane);
        return OnGround(cell.X * Cell, cell.Y * Cell, above);
    }

    public Vector3 At(GridPosition cell, float above = 0f) => OnGround(cell.X * Cell, cell.Y * Cell, above);

    public Vector3 OnGround(float x, float z, float above = 0f) => new(x, HeightAt(x, z) + above, z);

    public Vector2 PlaneOf(Vector3 place) => PlaneOf(new Vector2(place.X, place.Z) / Cell);

    /// <summary>Direção de um deslocamento no plano, já sem o achatamento da projeção.</summary>
    public static Vector3 DirectionOf(Vector2 plane)
    {
        var way = new Vector3((plane.X / 64f) + (plane.Y / 32f), 0, (plane.Y / 32f) - (plane.X / 64f));
        return way.LengthSquared() < 1e-8f ? Vector3.Back : way.Normalized();
    }

    /// <summary>Altura do chão em metros; o mar está em zero.</summary>
    public float HeightAt(float x, float z)
    {
        var column = Mathf.Clamp(((x / Cell) + 0.5f) * Detail, 0f, Columns - 1.001f);
        var row = Mathf.Clamp(((z / Cell) + 0.5f) * Detail, 0f, Rows - 1.001f);
        var (i, j) = ((int)column, (int)row);
        return Mathf.Lerp(
            Mathf.Lerp(Height(i, j), Height(i + 1, j), column - i), Mathf.Lerp(Height(i, j + 1), Height(i + 1, j + 1), column - i), row - j);
    }

    /// <summary>Altura em um ponto da malha.</summary>
    public float Height(int column, int row) => _heights[(Math.Clamp(row, 0, Rows - 1) * Columns) + Math.Clamp(column, 0, Columns - 1)];

    /// <summary>Pontos da malha mais perto do mar aberto que de uma lagoa.</summary>
    public bool[] OpenSea()
    {
        var sea = new bool[_heights.Length];
        var waiting = new Queue<(int X, int Y)>([(0, 0)]);
        while (waiting.TryDequeue(out var at))
        {
            if (at.X < 0 || at.Y < 0 || at.X >= Columns || at.Y >= Rows || sea[(at.Y * Columns) + at.X] || Height(at.X, at.Y) >= 0f)
            {
                continue;
            }

            sea[(at.Y * Columns) + at.X] = true;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                waiting.Enqueue((at.X + dx, at.Y + dy));
            }
        }

        var lake = new bool[_heights.Length];
        for (var i = 0; i < lake.Length; i++)
        {
            lake[i] = _heights[i] < 0f && !sea[i];
        }

        var (toSea, toLake) = (DistanceTo(sea, true), DistanceTo(lake, true));
        for (var i = 0; i < sea.Length; i++)
        {
            sea[i] = toSea[i] <= toLake[i];
        }

        return sea;
    }

    /// <summary>Lugar, em metros, de um ponto da malha.</summary>
    public Vector3 PointAt(int column, int row) => new(
        (((float)column / Detail) - 0.5f) * Cell, Height(column, row), (((float)row / Detail) - 0.5f) * Cell);

    /// <summary>Onde o raio toca o chão ou o mar; nulo se ele passa por cima de tudo.</summary>
    public Vector3? Hit(Vector3 from, Vector3 way, float reach = 400f)
    {
        var last = 0f;
        for (var far = 0f; far < reach; far += 0.35f)
        {
            var at = from + (way * far);
            if (at.Y > Mathf.Max(HeightAt(at.X, at.Z), 0f))
            {
                last = far;
                continue;
            }

            for (var i = 0; i < 6; i++)
            {
                var middle = (last + far) / 2f;
                at = from + (way * middle);
                (last, far) = at.Y > Mathf.Max(HeightAt(at.X, at.Z), 0f) ? (middle, far) : (last, middle);
            }

            return from + (way * far);
        }

        return null;
    }

    private float[] Shape(WorldMap map)
    {
        var land = new bool[Columns * Rows];
        var rock = new bool[Columns * Rows];
        for (var j = 0; j < Rows; j++)
        {
            for (var i = 0; i < Columns; i++)
            {
                var cell = new Vector2(((float)i / Detail) - 0.5f, ((float)j / Detail) - 0.5f);
                land[(j * Columns) + i] = _world.LandAt(PlaneOf(cell)) > 0.5f;
                var at = new GridPosition(Mathf.RoundToInt(cell.X), Mathf.RoundToInt(cell.Y));
                rock[(j * Columns) + i] = map.Contains(at) && map.GetTerrain(at) == TerrainType.Rock;
            }
        }

        var toSea = Smooth(DistanceTo(land, false), 2);
        var toLand = Smooth(DistanceTo(land, true), 2);
        var intoRock = Smooth(DistanceTo(rock, false), 1);

        // Sementes fixas: a ilha tem sempre o mesmo relevo.
        var hills = new FastNoiseLite { Seed = 19, Frequency = 0.075f, FractalOctaves = 2 };
        var crags = new FastNoiseLite { Seed = 23, Frequency = 0.42f, FractalOctaves = 3 };
        var heights = new float[Columns * Rows];
        for (var j = 0; j < Rows; j++)
        {
            for (var i = 0; i < Columns; i++)
            {
                var index = (j * Columns) + i;
                var (x, z) = ((float)i / Detail, (float)j / Detail);
                var inland = toSea[index] - toLand[index];
                if (inland <= 0f)
                {
                    heights[index] = -Depth * (1f - Mathf.Exp(inland * 0.42f));
                    continue;
                }

                // Praia baixa, que sobe devagar para o meio da ilha.
                var shore = 0.5f * (1f - Mathf.Exp(-inland * 0.75f));
                var middle = Mathf.SmoothStep(1.5f, 9f, inland) * (0.95f + (0.75f * hills.GetNoise2D(x, z)));
                var crag = Mathf.Min(intoRock[index], 3.4f);
                heights[index] = shore + middle + (crag * (0.95f + (0.75f * crags.GetNoise2D(x, z))));
            }
        }

        Raise(map, heights);
        return heights;
    }

    /// <summary>O morro se ergue do chão em volta, com a encosta irregular; o riacho ganha leito, e o fundo do vau fica rente à água.</summary>
    private void Raise(WorldMap map, float[] heights)
    {
        var fords = map.Positions().Where(p => map.GetTerrain(p) == TerrainType.Ford).Select(p => new Vector2(p.X, p.Y)).ToList();
        var runs = fords.SelectMany(f => new Vector2[] { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) }.Select(way => (Ford: f, Next: f + way)))
            .Where(r => map.GetTerrain(new GridPosition((int)r.Next.X, (int)r.Next.Y)) == TerrainType.Water).ToList();
        var folds = new FastNoiseLite { Seed = 31, Frequency = 0.28f, FractalOctaves = 2 };
        for (var j = 0; j < Rows; j++)
        {
            for (var i = 0; i < Columns; i++)
            {
                var cell = new Vector2(((float)i / Detail) - 0.5f, ((float)j / Detail) - 0.5f);
                ref var here = ref heights[(j * Columns) + i];
                foreach (var hill in _world.Hills)
                {
                    var away = cell.DistanceTo(new Vector2(hill.X, hill.Y)) / (WorldView.HillReach * (1.1f + (0.3f * folds.GetNoise2D(cell.X, cell.Y))));
                    if (away < 1f && here > 0f)
                    {
                        // Perto da água a encosta acaba, para não barrar o riacho.
                        here += HillHeight * (1f - (away * away)) * (1f - (away * away)) * Mathf.Min(1f, here * 2f);
                    }
                }

                var at = new GridPosition(Mathf.RoundToInt(cell.X), Mathf.RoundToInt(cell.Y));
                foreach (var (ford, upstream) in runs)
                {
                    // A água rasa liga o vau aos dois lados do riacho, sem secar no meio.
                    var aside = cell.DistanceTo(Geometry2D.GetClosestPointToSegment(cell, ford, upstream));
                    here = aside < 0.6f ? Mathf.Min(here, -FordDepth + (Mathf.Max(0f, aside - 0.2f) * 0.9f)) : here;
                }

                if (here < 0f)
                {
                    here = IsNarrow(at) ? Mathf.Max(here * 2.2f, -0.95f) : here;
                    foreach (var ford in fords)
                    {
                        // O leito sobe em rampa até o vau.
                        here = Mathf.Max(here, -FordDepth - (Mathf.Max(0f, cell.DistanceTo(ford) - 0.4f) * 1.1f));
                    }
                }
            }
        }
    }

    /// <summary>Se é água estreita, com terra perto dos dois lados: sem isto, ela sairia rasa demais para parecer um riacho.</summary>
    private bool IsNarrow(GridPosition cell)
    {
        var land = 0;
        for (var k = 0; k < 9; k++)
        {
            land += _world.LandAt(PlaneOf(new Vector2(cell.X + (k % 3) - 1, cell.Y + (k / 3) - 1))) > 0.5f ? 1 : 0;
        }

        return land >= 4;
    }

    /// <summary>De cada ponto que não é <paramref name="target"/>, a distância em células até o mais próximo que é.</summary>
    private float[] DistanceTo(bool[] kind, bool target)
    {
        const float Straight = 1f / Detail;
        const float Diagonal = 1.4142f / Detail;
        var far = new float[kind.Length];
        for (var i = 0; i < far.Length; i++)
        {
            far[i] = kind[i] == target ? 0f : 1000f;
        }

        for (var j = 0; j < Rows; j++)
        {
            for (var i = 0; i < Columns; i++)
            {
                Reach(i, j, -1, 0, Straight);
                Reach(i, j, 0, -1, Straight);
                Reach(i, j, -1, -1, Diagonal);
                Reach(i, j, 1, -1, Diagonal);
            }
        }

        for (var j = Rows - 1; j >= 0; j--)
        {
            for (var i = Columns - 1; i >= 0; i--)
            {
                Reach(i, j, 1, 0, Straight);
                Reach(i, j, 0, 1, Straight);
                Reach(i, j, 1, 1, Diagonal);
                Reach(i, j, -1, 1, Diagonal);
            }
        }

        return far;

        void Reach(int i, int j, int dx, int dy, float step)
        {
            if (i + dx >= 0 && i + dx < Columns && j + dy >= 0 && j + dy < Rows)
            {
                ref var here = ref far[(j * Columns) + i];
                here = Mathf.Min(here, far[((j + dy) * Columns) + i + dx] + step);
            }
        }
    }

    private float[] Smooth(float[] values, int times)
    {
        for (var time = 0; time < times; time++)
        {
            var next = new float[values.Length];
            for (var j = 0; j < Rows; j++)
            {
                for (var i = 0; i < Columns; i++)
                {
                    var sum = 0f;
                    for (var k = 0; k < 9; k++)
                    {
                        sum += values[(Math.Clamp(j + (k / 3) - 1, 0, Rows - 1) * Columns) + Math.Clamp(i + (k % 3) - 1, 0, Columns - 1)];
                    }

                    next[(j * Columns) + i] = sum / 9f;
                }
            }

            values = next;
        }

        return values;
    }
}
