using Godot;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>Gaivotas em voo largo em volta da ilha: planam, batem as asas de tempos em tempos e somem à noite e na chuva.</summary>
public partial class Gulls3D : Node3D
{
    private const int Count = 6;

    private readonly MeshInstance3D[] _birds = new MeshInstance3D[Count];
    private readonly ShaderMaterial[] _paints = new ShaderMaterial[Count];

    public override void _Ready()
    {
        for (var i = 0; i < Count; i++)
        {
            _paints[i] = (ShaderMaterial)Models3D.Material("gull").Duplicate();
            _birds[i] = new MeshInstance3D { Mesh = Models3D.Get("gull"), MaterialOverride = _paints[i], ExtraCullMargin = 1f };
            AddChild(_birds[i]);
        }
    }

    /// <param name="fair">De 0, noite ou chuva, a 1, dia claro.</param>
    public void Refresh(Vector3 center, float time, float fair)
    {
        for (var i = 0; i < Count; i++)
        {
            // Umas chegam e saem antes das outras, por cima do mar.
            var stay = Mathf.Clamp((fair * 2.2f) - 0.6f - (i * 0.12f), 0f, 1f);
            _birds[i].Visible = stay > 0f;
            if (!_birds[i].Visible)
            {
                continue;
            }

            var (at, before) = (PlaceOf(i, time, stay), PlaceOf(i, time - 0.05f, stay));
            var way = (at - before).Normalized();

            // Inclina-se para dentro da curva.
            var inward = new Vector3(-at.X, 0, -at.Z).Normalized();
            var up = (Vector3.Up + (inward * 0.32f)).Normalized();
            _birds[i].Transform = new Transform3D(new Basis(up.Cross(way).Normalized(), up, way).Orthonormalized().Scaled(Vector3.One * 1.25f), center + at);
            var effort = Mathf.SmoothStep(-0.25f, 0.25f, Mathf.Sin((time * 0.62f) + (i * 1.9f)));
            _paints[i].SetShaderParameter("beat", (time * 8.5f) + (i * 2f));
            _paints[i].SetShaderParameter("effort", effort);
        }
    }

    private static Vector3 PlaceOf(int bird, float time, float stay)
    {
        var turn = (time * (0.13f + (bird * 0.011f))) + (bird * 1.7f);
        var wide = 15f + (bird * 4.5f) + (3f * Mathf.Sin((time * 0.17f) + bird)) + ((1f - stay) * 130f);
        return new Vector3(Mathf.Cos(turn) * wide, 8.5f + (bird * 1.1f) + (1.3f * Mathf.Sin((time * 0.4f) + (bird * 2.3f))), Mathf.Sin(turn) * wide * 0.8f);
    }
}
