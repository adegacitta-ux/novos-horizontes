using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.World;

/// <summary>Chuva e neve sobre a tela e as cores da estação no terreno. Só apresentação.</summary>
public partial class Weather : ColorRect
{
    private const float RainFadeSeconds = 2f;
    private const float SeasonFadeSeconds = 5f;

    private ShaderMaterial _rain = null!;
    private float _strength;
    private float _autumn;
    private float _snow;

    /// <summary>Se a chuva é desenhada sobre a tela. No mundo em 3D ela cai no espaço, e aqui só se conta a força dela.</summary>
    public bool IsFlat { get; set; } = true;

    /// <summary>De 0, céu limpo, a 1, chuva forte; escurece a luz do dia.</summary>
    public float Strength => _strength;

    /// <summary>Neve no chão, de 0 a 1.</summary>
    public float Snow => _snow;

    /// <summary>Cores do outono, de 0 a 1.</summary>
    public float Autumn => _autumn;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _rain = (ShaderMaterial)Material;
    }

    /// <summary>Aplica o tempo atual de uma vez, ao abrir uma partida.</summary>
    public void Show(Colony colony, WorldView world) => Refresh(colony, world, 1000);

    public void Refresh(Colony colony, WorldView world, double delta)
    {
        var step = (float)delta;
        _strength = Mathf.MoveToward(_strength, colony.IsRaining ? 1f : 0f, step / RainFadeSeconds);
        _autumn = Mathf.MoveToward(_autumn, colony.Season == Season.Autumn ? 1f : 0f, step / SeasonFadeSeconds);
        _snow = Mathf.MoveToward(_snow, colony.Season == Season.Winter ? 1f : 0f, step / SeasonFadeSeconds);
        world.SetSeason(_autumn, _snow);

        Visible = _strength > 0f && IsFlat;
        if (Visible)
        {
            _rain.SetShaderParameter("strength", _strength * (colony.IsNight ? 0.5f : 0.9f));
            _rain.SetShaderParameter("is_snow", colony.Season == Season.Winter);
            _rain.SetShaderParameter("screen", Size);
        }
    }
}
