using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.World;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>O chão, o mar, o capim e o destaque da célula sob o cursor.</summary>
public partial class Island3D : Node3D
{
    /// <summary>Lado, em células, de cada pedaço do chão e do capim.</summary>
    private const int ChunkSize = 10;

    /// <summary>Até onde o capim aparece, em metros, em cada qualidade, e quantos tufos por célula.</summary>
    private static readonly float[] GrassReach = [0f, 38f, 60f];
    private const int TuftsPerCell = 20;

    private static readonly string[] Tufts = ["grass_a", "grass_b", "flowers"];

    private readonly ShaderMaterial _soil = new();
    private readonly ShaderMaterial _water = new();
    private readonly Dictionary<(int X, int Y), List<MultiMeshInstance3D>> _grass = [];
    private readonly HashSet<GridPosition> _bare = [];
    private readonly ImmediateMesh _outline = new();
    private readonly ImmediateMesh _selection = new();
    private readonly ImmediateMesh _order = new();
    private readonly Mist3D _mist = new() { Name = "Mist" };
    private readonly MeshInstance3D _cursor;
    private WorldMap _map = null!;
    private WorldView _world = null!;
    private int _quality = 1;
    private Func<GridPosition, bool> _isTrail = _ => false;

    public Island3D() => _cursor = CreateOutline(_outline);

    public Ground3D Ground { get; private set; } = null!;

    public void Render(WorldMap map, WorldView world)
    {
        (_map, _world) = (map, world);
        Ground = new Ground3D(map, world);
        MakeSoil();
        MakeSea();
        MakeGrass();
        _mist.Build(Ground, world, map.Width, map.Height);
        AddChild(_mist);
        AddChild(_cursor);
        AddChild(CreateOutline(_selection));
        // Por cima de tudo: na mata fechada, o chão da árvore clicada fica atrás das copas.
        AddChild(CreateOutline(_order, isOnTop: true));
    }

    private static MeshInstance3D CreateOutline(ImmediateMesh mesh, bool isOnTop = false) => new()
    {
        Mesh = mesh,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        MaterialOverride = new StandardMaterial3D
        {
            NoDepthTest = isOnTop,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            RenderPriority = 1,
        },
    };

    public void SetQuality(int quality)
    {
        _quality = quality;
        foreach (var name in Tufts)
        {
            Models3D.Material(name).SetShaderParameter("fade", GrassReach[quality]);
        }

        foreach (var chunk in _grass.Values.SelectMany(c => c))
        {
            chunk.Visible = quality > 0;
            chunk.VisibilityRangeEnd = GrassReach[quality] + 14f;
        }
    }

    public void SetWeather(float autumn, float snow, float rain)
    {
        _soil.SetShaderParameter("autumn", autumn);
        _soil.SetShaderParameter("snow", snow);
        _soil.SetShaderParameter("wet", rain);
        _water.SetShaderParameter("storm", rain);
        foreach (var chunk in _grass.Values.SelectMany(c => c))
        {
            // Sob a neve o capim some.
            chunk.Visible = _quality > 0 && snow < 0.6f;
        }
    }

    public void SetSky(Color horizon) => _water.SetShaderParameter("sky", horizon);

    /// <summary>As trilhas são a mesma textura do 2D; onde se pisa não cresce capim.</summary>
    public void ShowTrails(Func<GridPosition, bool> isTrail)
    {
        _soil.SetShaderParameter("trails", _world.GroundParameter("trails"));
        _isTrail = isTrail;

        // Só os pedaços em que uma trilha surgiu ou sumiu são refeitos.
        var stale = new HashSet<(int X, int Y)>();
        foreach (var cell in _map.Positions().Where(c => isTrail(c) != _bare.Contains(c)))
        {
            stale.Add((cell.X / ChunkSize * ChunkSize, cell.Y / ChunkSize * ChunkSize));
            if (!_bare.Remove(cell))
            {
                _bare.Add(cell);
            }
        }

        foreach (var (x, y) in stale)
        {
            MakeGrass(x, y);
        }

        if (stale.Count > 0)
        {
            SetQuality(_quality);
        }
    }

    /// <summary>A neblina e tudo o que está parado nas células acompanham o que já se conhece.</summary>
    public void RefreshMist(Vector2? boat)
    {
        Models3D.SetVeil(_world.Veil.Texture);
        _mist.Refresh(_world, boat);
    }

    /// <summary>Contorno da célula, acompanhando o relevo; nulo esconde.</summary>
    public void ShowCursor(GridPosition? cell, Color color)
    {
        _outline.ClearSurfaces();
        if (cell is { } position)
        {
            // Na parte coberta o contorno fica por cima da neblina.
            ((StandardMaterial3D)_cursor.MaterialOverride).NoDepthTest = _world.Veil.SeenAt(position) < 0.9f;
            DrawOutline(_outline, Ground.At(position), Ground3D.Cell / 2f, 0.07f, color with { A = 0.85f });
        }
    }

    /// <summary>Destaque em volta do que o jogador escolheu, com meia largura em células; nulo esconde.</summary>
    public void ShowSelection((Vector2 At, float Half)? mark, Color color)
    {
        _selection.ClearSurfaces();
        if (mark is { } place)
        {
            DrawOutline(_selection, Ground.At(place.At), place.Half * Ground3D.Cell, 0.09f, color);
        }
    }

    /// <summary>Sinal da última ordem, no chão; nulo esconde.</summary>
    public void ShowOrder((Vector2 At, float Half, Color Color)? mark)
    {
        _order.ClearSurfaces();
        if (mark is { } place)
        {
            DrawOutline(_order, Ground.At(place.At), place.Half * Ground3D.Cell, 0.09f, place.Color);
        }
    }

    private void DrawOutline(ImmediateMesh mesh, Vector3 center, float half, float width, Color color)
    {
        const int Steps = 6;
        mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        for (var i = 0; i <= Steps * 4; i++)
        {
            var side = i / Steps % 4;
            var along = ((float)(i % Steps) / Steps * 2f) - 1f;
            var edge = side switch { 0 => new Vector2(along, -1), 1 => new Vector2(1, along), 2 => new Vector2(-along, 1), _ => new Vector2(-1, -along) };
            foreach (var reach in (ReadOnlySpan<float>)[half, half - width])
            {
                var place = Ground.OnGround(center.X + (edge.X * reach), center.Z + (edge.Y * reach));
                mesh.SurfaceSetColor(color);
                mesh.SurfaceAddVertex(place with { Y = Mathf.Max(place.Y, 0f) + 0.05f });
            }
        }

        mesh.SurfaceEnd();
    }

    private void MakeSoil()
    {
        _soil.Shader = Models3D.Shader("ground");
        foreach (var name in new[] { "noise", "grass", "dirt", "litter", "sand", "rock", "grass_n", "sand_n", "rock_n" })
        {
            _soil.SetShaderParameter(name, Models3D.Texture(name));
        }

        _soil.SetShaderParameter("cover", _world.GroundParameter("cover"));
        _soil.SetShaderParameter("edges", _world.GroundParameter("edges"));
        _soil.SetShaderParameter("bend", _world.GroundParameter("noise"));
        _soil.SetShaderParameter("map_size", new Vector2(_map.Width, _map.Height));
        _soil.SetShaderParameter("cell_size", Ground3D.Cell);
        const int Side = ChunkSize * Ground3D.Detail;
        for (var row = 0; row < Ground.Rows - 1; row += Side)
        {
            for (var column = 0; column < Ground.Columns - 1; column += Side)
            {
                AddChild(new MeshInstance3D { Mesh = MakePiece(column, row, Side), MaterialOverride = _soil });
            }
        }
    }

    private ArrayMesh MakePiece(int column, int row, int side)
    {
        var (wide, deep) = (Math.Min(side, Ground.Columns - 1 - column) + 1, Math.Min(side, Ground.Rows - 1 - row) + 1);
        var points = new Vector3[wide * deep];
        var normals = new Vector3[wide * deep];
        var tangents = new float[wide * deep * 4];
        var faces = new List<int>();
        const float Step = Ground3D.Cell / Ground3D.Detail;
        for (var j = 0; j < deep; j++)
        {
            for (var i = 0; i < wide; i++)
            {
                var (index, x, z) = ((j * wide) + i, column + i, row + j);
                points[index] = Ground.PointAt(x, z);
                normals[index] = new Vector3(
                    Ground.Height(x - 1, z) - Ground.Height(x + 1, z), 2f * Step, Ground.Height(x, z - 1) - Ground.Height(x, z + 1)).Normalized();
                (tangents[index * 4], tangents[(index * 4) + 3]) = (1f, -1f);
                if (i < wide - 1 && j < deep - 1)
                {
                    faces.AddRange([index, index + 1, index + wide + 1, index, index + wide + 1, index + wide]);
                }
            }
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Tangent] = tangents;
        arrays[(int)Mesh.ArrayType.Index] = faces.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    private void MakeSea()
    {
        var depth = Image.CreateEmpty(Ground.Columns, Ground.Rows, false, Image.Format.Rg8);
        var open = Ground.OpenSea();
        for (var j = 0; j < Ground.Rows; j++)
        {
            for (var i = 0; i < Ground.Columns; i++)
            {
                depth.SetPixel(i, j, new Color(Mathf.Clamp(1f + (Ground.Height(i, j) / Ground3D.Depth), 0f, 1f), open[(j * Ground.Columns) + i] ? 0f : 1f, 0));
            }
        }

        var step = Ground3D.Cell / Ground3D.Detail;
        _water.Shader = Models3D.Shader("sea");
        _water.RenderPriority = -2;
        _water.SetShaderParameter("waves", Models3D.Texture("water_n"));
        _water.SetShaderParameter("noise", Models3D.Texture("noise"));
        _water.SetShaderParameter("depth", ImageTexture.CreateFromImage(depth));
        _water.SetShaderParameter("corner", new Vector2(-Ground3D.Cell / 2f, -Ground3D.Cell / 2f) - (Vector2.One * step / 2f));
        _water.SetShaderParameter("extent", new Vector2(Ground.Columns, Ground.Rows) * step);
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(1600, 1600) },
            MaterialOverride = _water,
            Position = new Vector3(_map.Width / 2f, 0, _map.Height / 2f) * Ground3D.Cell,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    /// <summary>Tufos espalhados sobre o verde, em pedaços que somem com a distância.</summary>
    private void MakeGrass()
    {
        for (var y = 0; y < _map.Height; y += ChunkSize)
        {
            for (var x = 0; x < _map.Width; x += ChunkSize)
            {
                MakeGrass(x, y);
            }
        }

        SetQuality(_quality);
    }

    private void MakeGrass(int left, int top)
    {
        foreach (var old in _grass.GetValueOrDefault((left, top)) ?? [])
        {
            old.QueueFree();
        }

        var made = _grass[(left, top)] = [];
        var middle = Ground.OnGround((left + (ChunkSize / 2f)) * Ground3D.Cell, (top + (ChunkSize / 2f)) * Ground3D.Cell);
        var places = new List<(Transform3D Place, Color Tone)>[Tufts.Length];
        for (var kind = 0; kind < places.Length; kind++)
        {
            places[kind] = [];
        }

        for (var y = top; y < Math.Min(top + ChunkSize, _map.Height); y++)
        {
            for (var x = left; x < Math.Min(left + ChunkSize, _map.Width); x++)
            {
                var terrain = _map.GetTerrain(new GridPosition(x, y));
                var count = _isTrail(new GridPosition(x, y)) ? 0 : terrain switch { TerrainType.Grass => TuftsPerCell, TerrainType.Forest => TuftsPerCell / 2, _ => 0 };
                for (var i = 0; i < count; i++)
                {
                    float Roll(int salt) => Sprites.Vary((x * 31) + i, y, 60 + salt, 1000) / 1000f;
                    var at = Ground.OnGround((x + Roll(0) - 0.5f) * Ground3D.Cell, (y + Roll(1) - 0.5f) * Ground3D.Cell, -0.03f);
                    var kind = Roll(2) switch { < 0.70f => 0, < 0.965f => 1, _ => 2 };
                    var basis = new Basis(Vector3.Up, Roll(3) * Mathf.Tau).Scaled(Vector3.One * (0.5f + (0.6f * Roll(4))));
                    var tone = 0.85f + (0.4f * Roll(5));
                    places[kind].Add((new Transform3D(basis, at - middle), new Color(tone, tone, tone)));
                }
            }
        }

        for (var kind = 0; kind < places.Length; kind++)
        {
            if (places[kind].Count == 0)
            {
                continue;
            }

            var multi = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = Models3D.Get(Tufts[kind]),
                InstanceCount = places[kind].Count,
            };
            for (var i = 0; i < places[kind].Count; i++)
            {
                multi.SetInstanceTransform(i, places[kind][i].Place);
                multi.SetInstanceColor(i, places[kind][i].Tone);
            }

            var node = new MultiMeshInstance3D { Multimesh = multi, Position = middle, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(node);
            made.Add(node);
        }
    }
}
