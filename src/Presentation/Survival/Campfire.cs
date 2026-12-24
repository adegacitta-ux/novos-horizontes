using Godot;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>Luz da fogueira: ilumina o entorno à noite e oscila como fogo.</summary>
public partial class Campfire : PointLight2D
{
    private double _clock;

    /// <summary>Alcance em relação ao da fogueira.</summary>
    public float Reach { get; init; } = 1f;

    /// <summary>Força em relação à da fogueira; as luzes próximas se somam.</summary>
    public float Strength { get; init; } = 1f;

    public override void _Ready()
    {
        var gradient = new Gradient
        {
            Offsets = [0f, 0.25f, 0.6f, 1f],
            Colors = [Colors.White, new Color(0.62f, 0.62f, 0.62f), new Color(0.18f, 0.18f, 0.18f), Colors.Black],
        };
        Texture = new GradientTexture2D
        {
            Width = 256,
            Height = 256,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Gradient = gradient,
        };
        Color = new Color("ff9a45");
    }

    /// <summary>Ajusta a luz; <paramref name="night"/> vai de 0, dia claro, a 1, noite fechada.</summary>
    /// <param name="snow">Neve no chão, de 0 a 1; ela reflete a luz, que precisa ser mais fraca.</param>
    public void Refresh(float night, float snow, double delta)
    {
        _clock += delta;
        var time = (float)_clock;
        var flicker = (Mathf.Sin(time * 9f) * 0.05f) + (Mathf.Sin(time * 15.7f) * 0.035f);

        // Achatada, para acompanhar o chão da projeção isométrica.
        Scale = new Vector2(3.9f, 2.1f) * Reach * (1f + (flicker * 0.35f));
        Energy = night * Strength * (1.9f + (flicker * 1.4f)) * (1f - (snow * 0.5f));
        Visible = night > 0.01f;
    }
}
