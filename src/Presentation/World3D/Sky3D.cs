using Godot;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>Sol, lua, céu e névoa conforme a hora e o tempo.</summary>
public partial class Sky3D : Node3D
{
    private static readonly Color Noon = new(1f, 0.94f, 0.84f);
    private static readonly Color LowSun = new(1f, 0.70f, 0.42f);
    private static readonly Color Moon = new(0.50f, 0.62f, 0.90f);

    private readonly DirectionalLight3D _sun = new();
    private readonly Environment _air = new();
    private readonly ProceduralSkyMaterial _paint = new();
    private int _quality = 1;

    /// <summary>Cor do céu perto do horizonte, que o mar reflete.</summary>
    public Color Horizon { get; private set; } = Colors.White;

    public override void _Ready()
    {
        _sun.ShadowEnabled = true;
        _sun.DirectionalShadowBlendSplits = true;
        _sun.DirectionalShadowSplit1 = 0.22f;
        _sun.DirectionalShadowSplit2 = 0.4f;
        _sun.DirectionalShadowSplit3 = 0.62f;
        AddChild(_sun);
        _air.BackgroundMode = Environment.BGMode.Sky;
        _air.Sky = new Sky { SkyMaterial = _paint, ProcessMode = Sky.ProcessModeEnum.Incremental, RadianceSize = Sky.RadianceSizeEnum.Size64 };
        _air.AmbientLightSource = Environment.AmbientSource.Color;
        _air.ReflectedLightSource = Environment.ReflectionSource.Disabled;
        _air.TonemapMode = Environment.ToneMapper.Filmic;
        _air.FogEnabled = true;
        _air.FogMode = Environment.FogModeEnum.Depth;
        _air.FogDepthCurve = 0.9f;
        _air.FogDensity = 0.92f;
        _air.FogSkyAffect = 0.35f;
        _air.AdjustmentEnabled = true;
        AddChild(new WorldEnvironment { Environment = _air });
        SetTime(0.2f, 0f, 0f, 0f);
    }

    /// <summary>0: computador simples; 1: médio; 2: tudo ligado.</summary>
    public void SetQuality(int level)
    {
        _quality = level;
        _sun.DirectionalShadowMode = level > 0
            ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits;
        _sun.ShadowBias = level > 0 ? 0.03f : 0.08f;
        _sun.ShadowNormalBias = level > 0 ? 0.7f : 1.8f;
        RenderingServer.DirectionalShadowAtlasSetSize(1024 << level, level == 0);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(level switch
        {
            0 => RenderingServer.ShadowQuality.Hard,
            1 => RenderingServer.ShadowQuality.SoftLow,
            _ => RenderingServer.ShadowQuality.SoftMedium,
        });
    }

    /// <summary>De perto, a mesma sombra cobre menos chão e fica mais nítida.</summary>
    public void SetReach(float cameraDistance) =>
        _sun.DirectionalShadowMaxDistance = Mathf.Clamp(cameraDistance * 2.8f, 24f, _quality > 0 ? 150f : 90f);

    /// <param name="day">De 0, amanhecer, a 1, anoitecer.</param>
    /// <param name="night">De 0, dia claro, a 1, noite fechada.</param>
    /// <param name="overcast">De 0, céu limpo, a 1, chuva.</param>
    /// <param name="snow">Neve no chão, que devolve luz para todos os lados.</param>
    public void SetTime(float day, float night, float overcast, float snow)
    {
        var low = Mathf.Pow(Mathf.Abs((2f * day) - 1f), 2.2f);
        var clear = 1f - overcast;

        // O sol nasce de um lado, passa alto e se põe do outro; à noite a lua fica parada no alto.
        var isMoon = night > 0.5f;
        var height = isMoon ? 52f : Mathf.Lerp(60f, 14f, low);
        var side = isMoon ? -40f : Mathf.Lerp(150f, -10f, day);
        _sun.RotationDegrees = new Vector3(-height, side, 0);
        _sun.LightColor = isMoon ? Moon : Noon.Lerp(LowSun, low);
        _sun.LightEnergy = isMoon
            ? 0.95f * ((night * 2f) - 1f) * (1f - (overcast * 0.6f))
            : Mathf.Lerp(1.6f, 1.4f, low) * (1f - (night * 2f)) * Mathf.Lerp(1f, 0.22f, overcast);
        _sun.ShadowOpacity = Mathf.Lerp(1f, 0.55f, overcast);

        var top = new Color(0.27f, 0.45f, 0.68f).Lerp(new Color(0.36f, 0.42f, 0.58f), low);
        var horizon = new Color(0.68f, 0.76f, 0.80f).Lerp(new Color(0.92f, 0.70f, 0.50f), low);
        (top, horizon) = (top.Lerp(new Color(0.40f, 0.44f, 0.49f), overcast), horizon.Lerp(new Color(0.52f, 0.56f, 0.60f), overcast));
        (top, horizon) = (top.Lerp(new Color(0.010f, 0.018f, 0.045f), night), horizon.Lerp(new Color(0.035f, 0.055f, 0.105f), night));
        _paint.SkyTopColor = top;
        _paint.SkyHorizonColor = horizon;
        _paint.GroundHorizonColor = horizon;
        _paint.GroundBottomColor = horizon.Darkened(0.4f);
        _paint.SunAngleMax = 12f * clear;
        Horizon = horizon;

        _air.AmbientLightColor = new Color(0.62f, 0.72f, 0.86f).Lerp(new Color(0.80f, 0.70f, 0.66f), low * 0.7f).Lerp(new Color(0.66f, 0.71f, 0.78f), overcast)
            .Lerp(new Color(0.22f, 0.32f, 0.62f), night);
        // Com o sol rente ao chão, quase tudo está na sombra: o céu claro da manhã é que mostra o cenário.
        var dawn = Mathf.Clamp(1f - (day * 5f), 0f, 1f) * (1f - night);
        _air.AmbientLightEnergy = Mathf.Lerp(Mathf.Lerp(1.05f, 1.3f, overcast), 1.1f, night) * (1f + (snow * 0.25f)) * (1f + (dawn * 0.7f));
        _air.TonemapExposure = Mathf.Lerp(1f + (overcast * 0.4f), 1.6f, night);
        _air.TonemapWhite = 2.4f;
        _air.AdjustmentSaturation = Mathf.Lerp(0.8f, 0.66f, Mathf.Max(overcast, night * 0.5f));
        _air.FogLightColor = horizon;
        _air.FogLightEnergy = 1f;
        _air.FogDensity = Mathf.Lerp(0.92f, 1f, overcast);
        _air.FogDepthBegin = Mathf.Lerp(70f, 30f, overcast);
        _air.FogDepthEnd = Mathf.Lerp(520f, 260f, overcast);
    }
}
