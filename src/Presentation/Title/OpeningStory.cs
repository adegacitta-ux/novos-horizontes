using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Presentation.Audio;

namespace NovosHorizontes.Presentation.Title;

/// <summary>
/// A abertura, antes da chegada. Com quatro textos, mostra os quatro quadros do naufrágio, que é o que a partida nova usa. Com cinco ou
/// mais, conta a história antiga: a tela escura, o cais, o papel, o mar aberto e a tempestade, com figuras de tools/art/render_opening.py
/// e o céu, a água, a chuva, a luz e o movimento feitos aqui. Só mostra e avisa: a partida nem começou.
/// </summary>
public sealed partial class OpeningStory : Control
{
    private const float FadeSeconds = 0.9f;

    /// <summary>Quanto a cena fica depois de o texto acabar.</summary>
    private const float RestSeconds = 2.4f;

    /// <summary>Altura da linha d'água nas cenas do barco, em alturas da tela: o texto fica abaixo dela.</summary>
    private const float Waterline = 0.7f;

    // Lugares medidos nos próprios desenhos, em partes da largura e da altura de cada um.
    private static readonly Vector2 Door = new(0.0462f, 0.7127f);
    private static readonly Vector2 Lantern = new(0.9294f, 0.6807f);
    private static readonly Vector2 QuayBoatWater = new(0.6719f, 0.8853f);
    private static readonly Vector2[] Mouths =
        [new(0.3124f, 0.5794f), new(0.3999f, 0.5783f), new(0.4802f, 0.5777f), new(0.5581f, 0.577f), new(0.6294f, 0.5763f), new(0.7186f, 0.5758f)];
    private const float QuayHorizon = 0.5513f;
    private static readonly Vector2 NameFrom = new(0.4128f, 0.6675f);
    private static readonly Vector2 NameTo = new(0.6047f, 0.6983f);
    private static readonly Vector2 BoatWater = new(0.4758f, 0.827f);
    private const float BoatHorizon = 0.44f;
    private static readonly Vector2 StormWater = new(0.475f, 0.8363f);
    private static readonly Vector2 MastFoot = new(0.5563f, 0.6528f);
    private const float StormHorizon = 0.5f;

    /// <summary>Segundos da cena da tempestade em que o raio clareia tudo; no último, já são quatro.</summary>
    private static readonly float[] Bolts = [1.3f, 4.4f, 8.6f];
    private const float MastBreaks = 4.6f;
    private const float FallSeconds = 1.9f;

    private const float QuayZoom = 1.09f;

    /// <summary>Quanto dura cada um dos quatro quadros: a queda, o que sobrou, a contagem e a primeira ameaça.</summary>
    private static readonly float[] FrameSeconds = [5f, 6f, 6f, 5f];

    /// <summary>Quando a pena começa e termina o nome.</summary>
    private const float SignFrom = 5.2f;
    private const float SignTo = 10.4f;

    private readonly ShaderMaterial _sky = Shaded("sunset");
    private readonly ShaderMaterial _back = Shaded("swell");
    private readonly ShaderMaterial _front = Shaded("swell");
    private readonly ShaderMaterial _rain = Shaded("rain");
    private readonly Control[] _scenes = [New("Dark"), New("Quay"), New("Paper"), New("Sea"), New("Storm")];
    private readonly ColorRect _skyRect;
    private readonly ColorRect _backWave;
    private readonly ColorRect _frontWave;
    private readonly ColorRect _rainRect;
    private readonly ColorRect _flash = new() { Color = new Color("cfe0f5"), MouseFilter = MouseFilterEnum.Ignore };
    private readonly ColorRect _dark = new() { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
    private readonly TextureRect _quay = Picture("quay.webp");
    private readonly TextureRect _quayBoat = Picture("quay_boat.webp");
    private readonly TextureRect _doorGlow = Glow(new Color(1f, 0.45f, 0.14f));
    private readonly TextureRect _lanternGlow = Glow(new Color(1f, 0.62f, 0.28f));
    private readonly Control _breath = New("Breath");
    private readonly TextureRect _paper = Picture("paper.webp");
    private readonly TextureRect _hand = Picture("hand.webp");
    private readonly Control _ink = New("Ink");
    private readonly TextureRect _boat = Picture("sail.webp");
    private readonly TextureRect _twelve = Picture("storm_twelve.webp");
    private readonly TextureRect _four = Picture("storm_four.webp");
    private readonly TextureRect _mast = Picture("storm_mast.webp");
    private readonly HashSet<string> _sounded = [];
    private readonly TextureRect[] _frames =
        [Picture("01_a_queda.png"), Picture("02_o_que_sobrou.png"), Picture("03_a_contagem.png"), Picture("04_a_primeira_ameaca.png")];
    private bool _fourFrameMode;
    private readonly GradientTexture2D _puff = Radial(new Color(0.8f, 0.86f, 0.95f));
    private IReadOnlyList<string> _texts = [];
    private double _leaving = -1;

    public OpeningStory()
    {
        Name = "Story";
        MouseFilter = MouseFilterEnum.Ignore;
        (_skyRect, _backWave, _frontWave, _rainRect) = (Cover(_sky), Cover(_back), Cover(_front), Cover(_rain));
    }

    /// <summary>Um som da cena, pelo nome do arquivo.</summary>
    public event Action<string>? Sounded;

    /// <summary>Verdadeiro até a última cena sumir no escuro.</summary>
    public bool IsTelling { get; private set; } = true;

    /// <summary>A cena de agora, a partir de 0. A do barco que bate nas pedras é da chegada.</summary>
    public int Scene { get; private set; }

    /// <summary>Segundos desde o começo da cena.</summary>
    public double Elapsed { get; private set; }

    public string Text => _texts[Scene];

    /// <summary>Quanto da cena se vê, de 0 a 1: ela nasce do escuro e volta para ele.</summary>
    public float Level
    {
        get
        {
            var start = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((float)Elapsed / FadeSeconds, 0f, 1f));
            return _leaving < 0 ? start : start * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp((float)_leaving / FadeSeconds, 0f, 1f)));
        }
    }

    public StoryMood Mood => _fourFrameMode ? FrameMood : Scene switch
    {
        0 => new StoryMood(0.5f, 0f, 0.05f),
        1 => new StoryMood(0.2f, 0f, 0.3f),
        2 => new StoryMood(0.06f, 0f, 0.1f),
        3 => new StoryMood(0.5f, 0f, 0.14f),
        _ => new StoryMood(0.75f, 0.75f, 0.7f),
    };

    /// <summary>Verdadeiro quando não há desenho para ver, só a voz no escuro.</summary>
    public bool IsDark => !_fourFrameMode && Scene == 0;

    /// <summary>A tempestade abre a história, recua na praia e deixa só o vento frio na mata.</summary>
    private StoryMood FrameMood => Scene switch
    {
        0 => new StoryMood(0.75f, 0.75f, 0.7f),
        1 => new StoryMood(0.5f, 0.12f, 0.3f),
        2 => new StoryMood(0.35f, 0f, 0.16f),
        _ => new StoryMood(0.1f, 0f, 0.4f),
    };

    private float SceneSeconds => _fourFrameMode ? FrameSeconds[Scene] : Texts.ReadingSeconds(Text) + RestSeconds;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var noise = new FastNoiseLite { Seed = 23, Frequency = 0.012f, FractalOctaves = 5 };
        var image = noise.GetSeamlessImage(512, 512);
        image.GenerateMipmaps();
        var texture = ImageTexture.CreateFromImage(image);
        foreach (var material in new[] { _sky, _back, _front })
        {
            material.SetShaderParameter("noise", texture);
        }

        AddChild(new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore });
        ((Control)GetChild(0)).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_skyRect);
        AddChild(_backWave);
        foreach (var scene in _scenes)
        {
            AddChild(scene);
            scene.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        Fill(_scenes[1], _quayBoat, _quay, _doorGlow, _lanternGlow, _breath);
        Fill(_scenes[2], _paper, _ink, _hand);
        Fill(_scenes[3], _boat);
        Fill(_scenes[4], _mast, _twelve, _four);
        _breath.Draw += DrawBreath;
        _ink.Draw += DrawName;
        foreach (var frame in _frames)
        {
            AddChild(frame);
            frame.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
            frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            frame.Visible = false;
        }

        foreach (var layer in new[] { _frontWave, _rainRect, _flash, _dark })
        {
            AddChild(layer);
            layer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        static void Fill(Control scene, params Control[] children) => Array.ForEach(children, c => scene.AddChild(c));
    }

    /// <summary>Começa do escuro.</summary>
    public void Open(IReadOnlyList<string> texts)
    {
        _texts = texts;
        _fourFrameMode = texts.Count == 4;
        Show(0);
    }

    /// <summary>Passa para a cena seguinte, pelo escuro.</summary>
    public void Next()
    {
        if (_leaving < 0)
        {
            _leaving = 0;
        }
    }

    public void Advance(double delta)
    {
        Elapsed += delta;
        if (_leaving >= 0)
        {
            _leaving += delta;
        }
        else if (Elapsed >= SceneSeconds)
        {
            _leaving = 0;
        }

        if (_leaving >= FadeSeconds)
        {
            if (Scene == (_fourFrameMode ? _frames.Length : _scenes.Length) - 1)
            {
                IsTelling = false;
                return;
            }

            Show(Scene + 1);
        }

        Arrange();
    }

    private void Show(int scene)
    {
        (Scene, Elapsed, _leaving) = (scene, 0, -1);
        _sounded.Clear();
        for (var i = 0; i < _scenes.Length; i++)
        {
            _scenes[i].Visible = !_fourFrameMode && i == scene;
        }

        for (var i = 0; i < _frames.Length; i++)
        {
            _frames[i].Visible = _fourFrameMode && i == scene;
        }

        if (_fourFrameMode)
        {
            _skyRect.Visible = _backWave.Visible = _frontWave.Visible = _rainRect.Visible = _flash.Visible = false;
            Arrange();
            return;
        }

        _skyRect.Visible = scene is 1 or 3 or 4;
        _backWave.Visible = _frontWave.Visible = scene is 3 or 4;
        _rainRect.Visible = scene is 1 or 4;
        _flash.Visible = scene == 4;
        Paint(scene);
        Arrange();
    }

    /// <summary>As cores do céu e da água de cada cena.</summary>
    private void Paint(int scene)
    {
        switch (scene)
        {
            case 1:
                SetSky(new(0.035f, 0.05f, 0.1f), new(0.1f, 0.13f, 0.21f), new(0.36f, 0.31f, 0.33f), new(0.75f, 0.42f, 0.28f), new(0.03f, 0.045f, 0.07f),
                    new(0.07f, 0.08f, 0.13f), new(0.42f, 0.3f, 0.3f), new(0.38f, 0.34f, 0.37f), cover: 0.02f, haste: 1f);
                break;
            case 3:
                SetSky(new(0.3f, 0.37f, 0.45f), new(0.46f, 0.52f, 0.58f), new(0.68f, 0.7f, 0.7f), new(0.5f, 0.46f, 0.38f), new(0.09f, 0.16f, 0.2f),
                    new(0.4f, 0.45f, 0.5f), new(0.78f, 0.78f, 0.76f), new(0.7f, 0.72f, 0.73f), cover: 0.06f, haste: 2f);
                SetWave(_back, new(0.07f, 0.14f, 0.18f), new(0.3f, 0.41f, 0.46f), new(0.75f, 0.82f, 0.84f), 0.5f, 0.02f, 0.8f, 2f);
                SetWave(_front, new(0.035f, 0.085f, 0.115f), new(0.22f, 0.34f, 0.39f), new(0.78f, 0.85f, 0.87f), 0.65f, 0.016f, 0.9f, 0f);
                break;
            case 4:
                SetSky(new(0.015f, 0.022f, 0.036f), new(0.035f, 0.05f, 0.075f), new(0.075f, 0.1f, 0.135f), new(0.05f, 0.07f, 0.1f), new(0.008f, 0.014f, 0.022f),
                    new(0.02f, 0.028f, 0.042f), new(0.1f, 0.13f, 0.17f), new(0.07f, 0.095f, 0.125f), cover: 0.14f, haste: 9f);
                SetWave(_back, new(0.01f, 0.022f, 0.034f), new(0.075f, 0.12f, 0.155f), new(0.42f, 0.52f, 0.58f), 0.85f, 0.075f, 1.7f, 2f);
                SetWave(_front, new(0.006f, 0.014f, 0.022f), new(0.06f, 0.1f, 0.13f), new(0.5f, 0.6f, 0.66f), 0.9f, 0.06f, 1.9f, 0f);
                break;
        }

        void SetSky(Vector3 zenith, Vector3 upper, Vector3 lower, Vector3 glow, Vector3 sea, Vector3 cloudDark, Vector3 cloudLit, Vector3 haze, float cover, float haste)
        {
            foreach (var (name, value) in new (string, Variant)[]
            {
                ("zenith", zenith), ("upper", upper), ("lower", lower), ("glow", glow), ("sea", sea), ("cloud_dark", cloudDark), ("cloud_lit", cloudLit),
                ("haze", haze), ("cover", cover), ("haste", haste), ("disk", 0f),
            })
            {
                _sky.SetShaderParameter(name, value);
            }
        }

        static void SetWave(ShaderMaterial wave, Vector3 deep, Vector3 crest, Vector3 foam, float froth, float amplitude, float pace, float phase)
        {
            foreach (var (name, value) in new (string, Variant)[]
            {
                ("deep", deep), ("crest", crest), ("foam", foam), ("froth", froth), ("amplitude", amplitude), ("pace", pace), ("phase", phase),
            })
            {
                wave.SetShaderParameter(name, value);
            }
        }
    }

    private void Arrange()
    {
        _dark.Color = new Color(0, 0, 0, 1f - Level);
        if (_fourFrameMode)
        {
            SoundFrame();
            return;
        }

        _sky.SetShaderParameter("size", Size);
        _rain.SetShaderParameter("screen", Size);
        foreach (var wave in new[] { _back, _front })
        {
            wave.SetShaderParameter("aspect", Size.X / Size.Y);
            wave.SetShaderParameter("time", (float)Elapsed);
        }

        switch (Scene)
        {
            case 0:
                Sound("creak_0", 2.2f);
                Sound("creak_2", 5.6f);
                break;
            case 1:
                ArrangeQuay();
                break;
            case 2:
                ArrangePaper();
                break;
            case 3:
                ArrangeSea();
                break;
            default:
                ArrangeStorm();
                break;
        }
    }

    /// <summary>Na queda, a madeira parte sob o trovão; na praia só os destroços rangem, e depois nada.</summary>
    private void SoundFrame()
    {
        switch (Scene)
        {
            case 0:
                Sound("thunder_0", 0.3f);
                Sound("crack", 1.8f);
                Sound("thunder_1", 2.6f);
                break;
            case 1:
                Sound("creak_1", 2.2f);
                break;
        }
    }

    private void ArrangeQuay()
    {
        var time = (float)Elapsed;
        Sound("music", 0f);
        Sound("creak_1", 4.5f);

        // A câmera anda devagar da casa para o barco: em tela estreita, mais longe, para a porta e a mesa aparecerem inteiras.
        var half = Size.X / Around(_quay, QuayZoom, Vector2.Zero).Size.X / 2;
        var frame = Around(_quay, QuayZoom, new Vector2(Mathf.Lerp(half, 1f - half, Ease(time / SceneSeconds)), 0.54f));
        Put(_quay, frame);
        var bob = Mathf.Sin(time * 0.8f) * 0.0035f;
        Put(_quayBoat, frame with { Position = frame.Position + (new Vector2(0, bob) * frame.Size) });
        Turn(_quayBoat, QuayBoatWater, Mathf.Sin((time * 0.63f) + 1f) * 0.009f);
        _sky.SetShaderParameter("horizon", (frame.Position.Y + (QuayHorizon * frame.Size.Y)) / Size.Y);
        _sky.SetShaderParameter("sun", new Vector2((frame.Position.X + (0.56f * frame.Size.X)) / Size.Y, 0.66f));
        PutGlow(_doorGlow, frame, Door, 0.42f, 0.34f + (0.16f * Flicker(time * 1.3f)));
        PutGlow(_lanternGlow, frame, Lantern, 0.24f, 0.38f + (0.08f * Flicker((time * 0.8f) + 9f)));

        // Um pouco de neve fina, que a madrugada traz do mar.
        _rain.SetShaderParameter("is_snow", true);
        _rain.SetShaderParameter("strength", 0.16f);
        _breath.QueueRedraw();
    }

    /// <summary>O ar da respiração de quem espera no frio.</summary>
    private void DrawBreath()
    {
        for (var i = 0; i < Mouths.Length; i++)
        {
            var phase = (((float)Elapsed * 0.31f) + (i * 0.37f)) % 1f;
            if (phase > 0.55f)
            {
                continue;
            }

            var age = phase / 0.55f;
            var size = _quay.Size.Y * (0.018f + (0.05f * age));
            var at = _quay.Position + (Mouths[i] * _quay.Size) + (new Vector2(0.03f * age, -0.022f * age) * _quay.Size.Y);
            _breath.DrawTextureRect(_puff, new Rect2(at - (Vector2.One * size / 2), Vector2.One * size), false, new Color(1, 1, 1, 0.34f * Mathf.Sin(age * Mathf.Pi)));
        }
    }

    private void ArrangePaper()
    {
        var time = (float)Elapsed;
        Sound("write_2", SignFrom);
        Sound("write_1", SignFrom + 1.1f);
        Sound("write_0", SignFrom + 2.2f);
        Sound("write_2 ", SignFrom + 3.3f);
        Sound("write_1 ", SignFrom + 4.4f);

        // Chega perto do lugar do nome; a vela, fora da cena, treme.
        var close = Ease(time / SceneSeconds);
        // Em tela larga o desenho cresce: chega menos perto e deixa o nome mais alto, livre do texto.
        var wide = Mathf.Clamp((Size.X / Size.Y * _paper.Texture.GetHeight() / _paper.Texture.GetWidth()) - 1f, 0f, 0.4f) / 0.4f;
        var frame = Around(_paper, Mathf.Lerp(1.06f, Mathf.Lerp(1.3f, 1.16f, wide), close), new Vector2(0.5f, Mathf.Lerp(0.5f, Mathf.Lerp(0.58f, 0.68f, wide), close)));
        Put(_paper, frame);
        Put(_ink, frame);
        var candle = 0.9f + (0.12f * Flicker(time));
        _scenes[2].Modulate = new Color(candle, candle * 0.985f, candle * 0.96f);

        // A mão entra de baixo, escreve e se recolhe.
        var pen = time < SignFrom
            ? NameTo.Lerp(NameAt(0), Ease((time - 2.2f) / (SignFrom - 2.2f))) + (new Vector2(0.16f, 0.5f) * (1f - Ease((time - 1.4f) / (SignFrom - 1.8f))))
            : NameAt((time - SignFrom) / (SignTo - SignFrom)) + (new Vector2(0.14f, 0.42f) * Ease((time - SignTo - 0.4f) / 2.6f));
        Put(_hand, frame with { Position = frame.Position + ((pen - (Vector2.One * 0.5f)) * frame.Size) });
        _ink.QueueRedraw();
    }

    /// <summary>Onde está a pena em cada parte da assinatura: um nome que não se lê, em letra corrida.</summary>
    private static Vector2 NameAt(float part)
    {
        part = Mathf.Clamp(part, 0f, 1f);
        var along = NameTo - NameFrom;
        var turn = part * Mathf.Tau * 8.5f;
        var tall = 0.011f + (0.02f * Mathf.Exp(-part * 16f)) + (0.013f * Mathf.Exp(-Mathf.Pow((part - 0.56f) * 22f, 2f)));
        var x = 0.08f + (0.8f * part) + (0.024f * Mathf.Sin(turn));
        var y = -tall * (0.55f + (0.5f * Mathf.Cos(turn + 0.6f + (0.9f * Mathf.Sin(turn * 0.37f)))));
        return NameFrom + (along * x) + new Vector2(0, y);
    }

    private void DrawName()
    {
        var written = Mathf.Clamp(((float)Elapsed - SignFrom) / (SignTo - SignFrom), 0f, 1f);
        const int Steps = 420;
        var last = NameAt(0) * _ink.Size;
        for (var i = 1; i <= Steps * written; i++)
        {
            var next = NameAt(i / (float)Steps) * _ink.Size;
            // A pena engrossa quando desce.
            var width = _ink.Size.Y * (0.0016f + (0.0016f * Mathf.Clamp((next.Y - last.Y) / Mathf.Max(0.01f, next.DistanceTo(last)), 0f, 1f)));
            _ink.DrawLine(last, next, new Color(0.07f, 0.05f, 0.05f, 0.9f), width, true);
            last = next;
        }
    }

    private void ArrangeSea()
    {
        var time = (float)Elapsed;
        Sound("creak_2", 1.5f);
        Sound("creak_0", 7f);
        Sound("creak_1", 12.5f);
        var across = Mathf.Lerp(0.44f, 0.54f, time / SceneSeconds);
        Float(_boat, BoatWater, 0.92f, across, _front, 0.016f, 0.9f, 0.5f);
        SetHorizon(Waterline - ((BoatWater.Y - BoatHorizon) * 0.92f), new Vector2(0.35f * Size.X / Size.Y, 0.2f));
    }

    private void ArrangeStorm()
    {
        var time = (float)Elapsed;
        Sound("thunder_0", Bolts[0] + 0.25f);
        Sound("creak_1", 3.2f);
        Sound("crack", MastBreaks - 0.2f);
        Sound("thunder_1", Bolts[1] + 0.5f);
        Sound("thunder_0 ", Bolts[2] + 0.1f);
        var light = 0f;
        foreach (var bolt in Bolts)
        {
            var since = time - bolt;
            // O raio pisca duas vezes antes de sumir.
            light = Mathf.Max(light, since < 0 ? 0f : since < 0.09f ? 1f : since < 0.16f ? 0.25f : Mathf.Exp(-(since - 0.16f) * 4.2f) * 0.85f);
        }

        var isAfter = time >= Bolts[2] + 0.04f;
        (_twelve.Visible, _four.Visible) = (!isAfter, isAfter);
        foreach (var hull in new[] { _twelve, _four })
        {
            Float(hull, StormWater, 0.98f, 0.5f, _front, 0.06f, 1.9f, 1.5f);
        }

        // O mastro parte no pé, cai para o mar e a água o leva.
        var fall = Mathf.Clamp((time - MastBreaks) / FallSeconds, 0f, 1f);
        var tilt = (Mathf.Sin(time * 5.1f) * 0.012f * (1f - fall)) + (1.75f * Mathf.Pow(fall, 2.2f));
        _mast.Size = _twelve.Size;
        _mast.Position = _twelve.Position;
        _mast.PivotOffset = _twelve.PivotOffset;
        _mast.Rotation = _twelve.Rotation;
        var foot = _twelve.Position + _twelve.PivotOffset + (((MastFoot * _twelve.Size) - _twelve.PivotOffset).Rotated(_twelve.Rotation));
        _mast.PivotOffset = MastFoot * _mast.Size;
        var sunk = Mathf.Max(0f, time - MastBreaks - FallSeconds);
        _mast.Position = foot - _mast.PivotOffset + (new Vector2(0.05f * sunk, 0.05f * sunk * sunk) * Size.Y);
        _mast.Rotation = _twelve.Rotation + tilt;
        _mast.Modulate = new Color(1, 1, 1, 1f - Mathf.Clamp((sunk - 1.2f) / 1.4f, 0f, 1f));

        // Fora do raio o mar e o céu seguem escuros, mas quem está a bordo se lê, e quem corta as cordas mais ainda.
        var seen = 1.15f + (0.72f * light);
        _scenes[4].Modulate = new Color(seen, seen, seen * 1.04f);
        _skyRect.Modulate = _backWave.Modulate = _frontWave.Modulate = Colors.White;
        _flash.Color = _flash.Color with { A = 0.3f * light };
        _sky.SetShaderParameter("glow", new Vector3(0.05f, 0.07f, 0.1f) + (new Vector3(0.5f, 0.6f, 0.75f) * light));
        SetHorizon(Waterline - ((StormWater.Y - StormHorizon) * 0.98f), new Vector2(0.62f * Size.X / Size.Y, 0.16f));
        _rain.SetShaderParameter("is_snow", false);
        _rain.SetShaderParameter("strength", 0.5f + (0.3f * light));
    }

    private void SetHorizon(float horizon, Vector2 sun)
    {
        _sky.SetShaderParameter("horizon", horizon);
        _sky.SetShaderParameter("sun", sun);
        _back.SetShaderParameter("base", Waterline - 0.045f);
        _front.SetShaderParameter("base", Waterline - 0.012f);
    }

    /// <summary>Altura da água, a mesma conta de swell.gdshader. A onda tem o comprimento de vários barcos.</summary>
    private static float WaveAt(float x, float time) =>
        (Mathf.Sin((x * 2.9f) - time) * 0.6f) + (Mathf.Sin((x * 5.3f) - (time * 1.7f) + 1.3f) * 0.28f) + (Mathf.Sin((x * 9.7f) - (time * 2.3f) + 0.4f) * 0.12f);

    /// <summary>Põe um barco sobre a onda da frente: sobe e desce com ela e se inclina pela altura da água na proa e na popa.</summary>
    /// <param name="tall">Altura do desenho, em alturas da tela.</param>
    /// <param name="across">Lugar do barco na largura da tela, de 0 a 1.</param>
    private void Float(TextureRect boat, Vector2 water, float tall, float across, ShaderMaterial wave, float amplitude, float pace, float pitch)
    {
        const float HalfLength = 0.42f;
        var source = boat.Texture.GetSize();
        var size = new Vector2(source.X / source.Y, 1f) * tall * Size.Y;
        var x = across * Size.X / Size.Y;
        var time = (float)Elapsed * pace;
        var (stern, bow) = (WaveAt(x - HalfLength, time), WaveAt(x + HalfLength, time));
        var rise = amplitude * ((stern + bow) * 0.35f + (WaveAt(x, time) * 0.3f));
        boat.Size = size;
        boat.PivotOffset = water * size;
        boat.Position = new Vector2(across * Size.X, (Waterline - rise) * Size.Y) - boat.PivotOffset;
        boat.Rotation = Mathf.Atan2((stern - bow) * amplitude, HalfLength * 2f) * pitch;
        wave.SetShaderParameter("base", Waterline - 0.012f);
    }

    private void Sound(string name, float at)
    {
        if (Elapsed >= at && _leaving < 0 && _sounded.Add(name))
        {
            Sounded?.Invoke(name.TrimEnd());
        }
    }

    /// <summary>Um desenho que cobre a tela inteira, com um ponto dele no meio sempre que as bordas deixam.</summary>
    private Rect2 Around(TextureRect picture, float zoom, Vector2 center)
    {
        var source = picture.Texture.GetSize();
        var size = source * Mathf.Max(Size.X / source.X, Size.Y / source.Y) * zoom;
        return new Rect2(((Size / 2) - (center * size)).Clamp(Size - size, Vector2.Zero), size);
    }

    private static void Put(Control thing, Rect2 frame) => (thing.Position, thing.Size) = (frame.Position, frame.Size);

    private static void Turn(TextureRect picture, Vector2 around, float angle) => (picture.PivotOffset, picture.Rotation) = (around * picture.Size, angle);

    private static void PutGlow(TextureRect glow, Rect2 frame, Vector2 at, float size, float strength)
    {
        glow.Size = Vector2.One * size * frame.Size.Y;
        glow.Position = frame.Position + (at * frame.Size) - (glow.Size / 2);
        glow.Modulate = new Color(1, 1, 1, strength);
    }

    private static float Flicker(float time) => (Mathf.Sin(time * 7.3f) * 0.4f) + (Mathf.Sin(time * 12.7f + 1f) * 0.3f) + (Mathf.Sin(time * 3.1f + 2f) * 0.3f);

    private static float Ease(float part) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp(part, 0f, 1f));

    private static ShaderMaterial Shaded(string name) => new() { Shader = GD.Load<Shader>($"res://assets/shaders/{name}.gdshader") };

    private static ColorRect Cover(ShaderMaterial material)
    {
        var rect = new ColorRect { Material = material, MouseFilter = MouseFilterEnum.Ignore };
        rect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return rect;
    }

    private static Control New(string name) => new() { Name = name, MouseFilter = MouseFilterEnum.Ignore };

    private static TextureRect Picture(string file) => new()
    {
        Name = file.GetBaseName().ToPascalCase(),
        Texture = GD.Load<Texture2D>($"res://assets/opening/{file}"),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private static TextureRect Glow(Color color) => new()
    {
        Texture = Radial(color),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private static GradientTexture2D Radial(Color color) => new()
    {
        Gradient = new Gradient { Offsets = [0f, 0.4f, 1f], Colors = [color, color with { A = 0.35f }, color with { A = 0f }] },
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1f, 0.5f),
        Width = 128,
        Height = 128,
    };
}
