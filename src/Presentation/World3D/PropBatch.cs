using System;
using System.Collections.Generic;
using Godot;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Desenha muitas cópias de poucos modelos com um Node por modelo, e não por objeto. Quem usa põe tudo de novo a cada quadro;
/// só o que mudou vai para a placa de vídeo.
/// </summary>
public partial class PropBatch : Node3D
{
    /// <summary>Números por cópia: a transformação, em três linhas, e a cor.</summary>
    private const int Stride = 16;

    private sealed class Group(MultiMeshInstance3D node)
    {
        public MultiMeshInstance3D Node { get; } = node;

        public List<float> Next { get; } = [];

        public float[] Shown { get; set; } = [];
    }

    private readonly Dictionary<string, Group> _groups = [];

    /// <summary>Modelo de cada nome; por padrão, os de <see cref="Models3D"/>.</summary>
    public Func<string, Mesh> MeshOf { get; init; } = Models3D.Get;

    public bool CastsShadow { get; init; } = true;

    public void Put(string model, Transform3D place) => Put(model, place, Colors.White);

    public void Put(string model, Transform3D place, Color color)
    {
        if (!_groups.TryGetValue(model, out var group))
        {
            var node = new MultiMeshInstance3D
            {
                Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = MeshOf(model) },
                CastShadow = CastsShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,

                // As cópias se espalham pela ilha inteira.
                CustomAabb = new Aabb(new Vector3(-60, -10, -60), new Vector3(220, 60, 220)),
            };
            AddChild(node);
            _groups[model] = group = new Group(node);
        }

        var (basis, origin) = (place.Basis, place.Origin);
        group.Next.AddRange(
        [
            basis.X.X, basis.Y.X, basis.Z.X, origin.X,
            basis.X.Y, basis.Y.Y, basis.Z.Y, origin.Y,
            basis.X.Z, basis.Y.Z, basis.Z.Z, origin.Z,
            color.R, color.G, color.B, color.A,
        ]);
    }

    /// <summary>Mostra o que foi posto desde a última vez.</summary>
    public void Flush()
    {
        foreach (var group in _groups.Values)
        {
            var next = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(group.Next);
            if (!next.SequenceEqual(group.Shown))
            {
                group.Shown = next.ToArray();
                var multi = group.Node.Multimesh;
                multi.InstanceCount = group.Shown.Length / Stride;
                if (group.Shown.Length > 0)
                {
                    multi.Buffer = group.Shown;
                }
            }

            group.Node.Visible = group.Shown.Length > 0;
            group.Next.Clear();
        }
    }

    /// <summary>De pé em um lugar, virado para <paramref name="yaw"/>.</summary>
    public static Transform3D Standing(Vector3 at, float yaw, float scale = 1f) => new(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * scale), at);
}
