using System;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Presentation.Survival;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>
/// Chuva e neve caindo em volta do que a câmera olha. As gotas são cópias paradas que o desenhista move sozinho; aqui só vão
/// a hora e a força, e os respingos no chão.
/// </summary>
public partial class Rain3D : Node3D
{
    private const int Most = 3600;

    private readonly ShaderMaterial _paint = new();
    private readonly MultiMeshInstance3D _drops = new() { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
    private readonly PropBatch _splashes = new() { MeshOf = _ => Splash(), CastsShadow = false };
    private int _count = 2000;

    public override void _Ready()
    {
        var random = new Random(5);
        float Roll() => (float)random.NextDouble();
        _paint.Shader = Models3D.Shader("rain");
        var drops = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new QuadMesh { Size = Vector2.One, Material = _paint },
            InstanceCount = Most,
        };
        for (var i = 0; i < Most; i++)
        {
            drops.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3(Roll(), Roll(), Roll())));
            drops.SetInstanceColor(i, new Color(Roll(), 0, 0));
        }

        _drops.Multimesh = drops;
        _drops.CustomAabb = new Aabb(new Vector3(-100, -20, -100), new Vector3(300, 120, 300));
        AddChild(_drops);
        AddChild(_splashes);
    }

    public void SetQuality(int level) => _count = level switch { 0 => 1000, 1 => 2200, _ => Most };

    public void Refresh(Colony colony, ColonyView view, Ground3D ground, OrbitCamera camera, float strength, float night)
    {
        _drops.Visible = strength > 0f;
        var isSnow = colony.Season == Season.Winter;
        if (_drops.Visible)
        {
            // De longe, a mesma quantidade de gotas cobre mais espaço.
            var wide = Mathf.Clamp(camera.Distance * 1.5f, 16f, 80f);
            _drops.Multimesh.VisibleInstanceCount = _count;
            _paint.SetShaderParameter("center", camera.Focus);
            _paint.SetShaderParameter("box", new Vector3(wide, Mathf.Max(11f, wide * 0.55f), wide));
            _paint.SetShaderParameter("clock", (float)view.Clock);
            _paint.SetShaderParameter("strength", strength);
            _paint.SetShaderParameter("is_snow", isSnow);
            var light = Mathf.Lerp(1f, 0.32f, night);
            _paint.SetShaderParameter("color", (isSnow ? new Vector3(0.86f, 0.89f, 0.94f) : new Vector3(0.70f, 0.76f, 0.82f)) * light);
            if (!isSnow && view.IsNearEnough)
            {
                PutSplashes((float)view.Clock, ground, camera, strength, light);
            }
        }

        _splashes.Flush();
    }

    /// <summary>Anéis curtos onde as gotas batem, no chão e na água. Cada um dura um instante e muda de lugar.</summary>
    private void PutSplashes(float time, Ground3D ground, OrbitCamera camera, float strength, float light)
    {
        const float Life = 0.35f;
        var reach = camera.Distance * 0.5f;
        for (var i = 0; i < 110 * strength; i++)
        {
            var turns = (time / Life) + (i * 0.137f);
            var (turn, age) = (Mathf.FloorToInt(turns), turns - Mathf.Floor(turns));
            var roll = new Vector2(Mathf.PosMod(Mathf.Sin((turn * 12.99f) + (i * 78.23f)) * 4375.85f, 1f), Mathf.PosMod(Mathf.Sin((turn * 39.35f) + (i * 11.14f)) * 2341.42f, 1f));
            var at = ground.OnGround(camera.Focus.X + ((roll.X - 0.5f) * 2f * reach), camera.Focus.Z + ((roll.Y - 0.5f) * 2f * reach));
            at.Y = Mathf.Max(at.Y, 0f) + 0.03f;
            var size = 0.03f + (age * 0.13f);
            _splashes.Put("splash", new Transform3D(Basis.FromScale(new Vector3(size, 0.02f, size)), at), new Color(0.80f * light, 0.85f * light, 0.9f * light, 0.4f * (1f - age)));
        }
    }

    private static Mesh Splash() => new TorusMesh
    {
        InnerRadius = 0.8f,
        OuterRadius = 1f,
        Rings = 12,
        RingSegments = 3,
        Material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        },
    };
}
