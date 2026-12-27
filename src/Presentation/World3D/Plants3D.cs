using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Presentation.World;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>As plantas de enfeite em 3D: uma malha múltipla por modelo em cada pedaço da ilha, que some com a distância.</summary>
public partial class Plants3D : Node3D
{
    /// <summary>Lado de cada pedaço, em células.</summary>
    private const int ChunkSize = 10;

    /// <summary>Até onde aparecem, em metros, em cada qualidade: as rentes ao chão e as altas.</summary>
    private static readonly float[] LowReach = [24f, 38f, 60f];
    private static readonly float[] TallReach = [60f, 95f, 150f];

    private readonly List<(MultiMeshInstance3D Node, bool IsLow)> _pieces = [];
    private Landscape? _shown;
    private int _version;
    private int _quality = 1;
    private bool _isSnowy;

    public void SetQuality(int quality)
    {
        _quality = quality;
        ApplyReach();
    }

    public void Refresh(Landscape landscape, Ground3D ground, float snow)
    {
        if (!ReferenceEquals(landscape, _shown) || landscape.Version != _version)
        {
            (_shown, _version) = (landscape, landscape.Version);
            Rebuild(landscape, ground);
            ApplyReach();
        }

        // Como o capim, as rentes ao chão somem sob a neve.
        if (_isSnowy != snow >= 0.6f)
        {
            _isSnowy = !_isSnowy;
            ApplyReach();
        }
    }

    private void ApplyReach()
    {
        foreach (var (node, isLow) in _pieces)
        {
            node.VisibilityRangeEnd = (isLow ? LowReach : TallReach)[_quality];
            node.Visible = !isLow || !_isSnowy;
        }
    }

    private void Rebuild(Landscape landscape, Ground3D ground)
    {
        foreach (var (node, _) in _pieces)
        {
            node.QueueFree();
        }

        _pieces.Clear();
        foreach (var group in landscape.Plants.GroupBy(p => (p.Model, p.IsLow, X: p.Cell.X / ChunkSize, Y: p.Cell.Y / ChunkSize)))
        {
            var plants = group.ToList();
            var middle = ground.OnGround((group.Key.X + 0.5f) * ChunkSize * Ground3D.Cell, (group.Key.Y + 0.5f) * ChunkSize * Ground3D.Cell);
            var multi = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = Models3D.Get(group.Key.Model),
                InstanceCount = plants.Count,
            };
            for (var i = 0; i < plants.Count; i++)
            {
                var at = ground.OnGround(plants[i].At.X * Ground3D.Cell, plants[i].At.Y * Ground3D.Cell, -0.02f);
                var tone = 0.88f + (Sprites.Vary(plants[i].Cell.X, plants[i].Cell.Y, 290 + (i % 7), 25) / 100f);
                multi.SetInstanceTransform(i, PropBatch.Standing(at - middle, plants[i].Yaw, plants[i].Size));
                multi.SetInstanceColor(i, new Color(tone, tone, tone));
            }

            var node = new MultiMeshInstance3D
            {
                Multimesh = multi,
                Position = middle,
                CastShadow = group.Key.IsLow ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
            };
            AddChild(node);
            _pieces.Add((node, group.Key.IsLow));
        }
    }
}
