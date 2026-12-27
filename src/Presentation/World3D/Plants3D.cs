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

    private readonly Dictionary<(string Model, bool IsLow, int X, int Y), (List<Plant> Plants, MultiMeshInstance3D Node)> _pieces = [];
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
        foreach (var ((_, isLow, _, _), (_, node)) in _pieces)
        {
            node.VisibilityRangeEnd = (isLow ? LowReach : TallReach)[_quality];
            node.Visible = !isLow || !_isSnowy;
        }
    }

    /// <summary>Refaz só os pedaços em que alguma planta mudou.</summary>
    private void Rebuild(Landscape landscape, Ground3D ground)
    {
        var groups = landscape.Plants.GroupBy(p => (p.Model, p.IsLow, X: p.Cell.X / ChunkSize, Y: p.Cell.Y / ChunkSize)).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var (key, piece) in _pieces.ToList())
        {
            if (!groups.TryGetValue(key, out var plants) || !plants.SequenceEqual(piece.Plants))
            {
                piece.Node.QueueFree();
                _pieces.Remove(key);
            }
        }

        foreach (var (key, plants) in groups.Where(g => !_pieces.ContainsKey(g.Key)))
        {
            var node = Build(key.Model, key.IsLow, plants, ground.OnGround((key.X + 0.5f) * ChunkSize * Ground3D.Cell, (key.Y + 0.5f) * ChunkSize * Ground3D.Cell), ground);
            AddChild(node);
            _pieces[key] = (plants, node);
        }
    }

    private static MultiMeshInstance3D Build(string model, bool isLow, List<Plant> plants, Vector3 middle, Ground3D ground)
    {
        var multi = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = Models3D.Get(model),
            InstanceCount = plants.Count,
        };
        for (var i = 0; i < plants.Count; i++)
        {
            var at = ground.OnGround(plants[i].At.X * Ground3D.Cell, plants[i].At.Y * Ground3D.Cell, -0.02f);
            var tone = 0.88f + (Sprites.Vary(plants[i].Cell.X, plants[i].Cell.Y, 290 + (i % 7), 25) / 100f);
            multi.SetInstanceTransform(i, PropBatch.Standing(at - middle, plants[i].Yaw, plants[i].Size));
            multi.SetInstanceColor(i, new Color(tone, tone, tone));
        }

        return new MultiMeshInstance3D
        {
            Multimesh = multi,
            Position = middle,
            CastShadow = isLow ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
        };
    }
}
