using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>A neblina sobre a parte da ilha que ninguém viu, a mesma do 2D: uma malha só, deitada sobre o relevo.</summary>
public partial class Mist3D : MeshInstance3D
{
    /// <summary>Pontos da malha por célula, e até onde ela segue sobre o mar além do mapa, em células.</summary>
    private const int Detail = 2;
    private const float Horizon = 450f;

    private readonly ShaderMaterial _paint = new();

    public void Build(Ground3D ground, WorldView world, int width, int height)
    {
        // Fora do mapa bastam poucos pontos, cada vez mais longe.
        var (columns, rows) = (Lines(width), Lines(height));
        var points = new Vector3[columns.Count * rows.Count];
        var faces = new List<int>();
        for (var j = 0; j < rows.Count; j++)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                var (x, z) = (columns[i], rows[j]);

                // Na altura do ponto mais alto em volta, para nenhuma pedra furar o manto.
                var top = 0f;
                for (var k = 0; k < 9; k++)
                {
                    var (atX, atZ) = (x + (((k % 3) - 1) * 0.4f), z + (((k / 3) - 1) * 0.4f));
                    if (atX > -1f && atZ > -1f && atX < width && atZ < height)
                    {
                        top = Mathf.Max(top, ground.HeightAt(atX * Ground3D.Cell, atZ * Ground3D.Cell));
                    }
                }

                points[(j * columns.Count) + i] = new Vector3(x * Ground3D.Cell, top, z * Ground3D.Cell);
                if (i < columns.Count - 1 && j < rows.Count - 1)
                {
                    var index = (j * columns.Count) + i;
                    faces.AddRange([index, index + 1, index + columns.Count + 1, index, index + columns.Count + 1, index + columns.Count]);
                }
            }
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Index] = faces.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        Mesh = mesh;
        CastShadow = ShadowCastingSetting.Off;
        ExtraCullMargin = 4f;

        _paint.Shader = Models3D.Shader("mist");
        _paint.SetShaderParameter("noise", world.GroundParameter("noise"));
        _paint.SetShaderParameter("map_size", new Vector2(width, height));
        _paint.SetShaderParameter("cell_size", Ground3D.Cell);

        // Depois do mar, e antes da fumaça, do fogo e dos destaques, que ficam na frente dela.
        _paint.RenderPriority = -1;
        MaterialOverride = _paint;
    }

    public void Refresh(WorldView world, Vector2? boat)
    {
        Visible = !world.Veil.IsLifted;
        if (Visible)
        {
            _paint.SetShaderParameter("seen", world.Veil.Texture);
            _paint.SetShaderParameter("beyond", world.Veil.Beyond);
            _paint.SetShaderParameter("opening", world.OpeningAround(boat));
        }
    }

    private static List<float> Lines(int size)
    {
        var lines = new List<float>();
        for (var i = 0; i <= size * Detail; i++)
        {
            lines.Add(((float)i / Detail) - 0.5f);
        }

        foreach (var away in (ReadOnlySpan<float>)[3f, 7f, 12f, 20f, 60f, Horizon])
        {
            lines.Insert(0, -0.5f - away);
            lines.Add(size - 0.5f + away);
        }

        return lines;
    }
}
