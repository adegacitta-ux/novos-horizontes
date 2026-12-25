using Godot;

namespace NovosHorizontes.Presentation.Title;

/// <summary>Cenário da tela de abertura: o pôr do sol no mar, a serra e a ilha, o barco do grupo chegando e um galho de outono.</summary>
public partial class TitleScreen : Control
{
    /// <summary>Linha do horizonte e lugar do sol, em alturas da tela.</summary>
    private const float Horizon = 0.6f;
    private const float SunHeight = 0.545f;

    private const double FadeSeconds = 2.5;

    /// <summary>Quanto o barco leva para se aproximar da ilha; depois ele só balança.</summary>
    private const double ApproachSeconds = 70;

    private TextureRect _range = null!;
    private TextureRect _rangeReflection = null!;
    private TextureRect _branch = null!;
    private TextureRect _island = null!;
    private TextureRect _islandReflection = null!;
    private TextureRect _boat = null!;
    private TextureRect _boatReflection = null!;
    private ShaderMaterial _sky = null!;
    private ShaderMaterial _veil = null!;
    private Control _gulls = null!;
    private double _clock;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _range = GetNode<TextureRect>("Range");
        _rangeReflection = GetNode<TextureRect>("RangeReflection");
        _branch = GetNode<TextureRect>("Branch");
        _island = GetNode<TextureRect>("Island");
        _islandReflection = GetNode<TextureRect>("IslandReflection");
        _boat = GetNode<TextureRect>("Boat");
        _boatReflection = GetNode<TextureRect>("BoatReflection");
        _gulls = GetNode<Control>("Gulls");
        _gulls.Draw += DrawGulls;
        _sky = (ShaderMaterial)GetNode<ColorRect>("Sky").Material;
        _veil = (ShaderMaterial)GetNode<ColorRect>("Veil").Material;

        // Semente fixa: a abertura tem sempre o mesmo céu.
        var noise = new FastNoiseLite { Seed = 11, Frequency = 0.012f, FractalOctaves = 5 };
        var image = noise.GetSeamlessImage(512, 512);
        image.GenerateMipmaps();
        var texture = ImageTexture.CreateFromImage(image);
        _sky.SetShaderParameter("noise", texture);
        ((ShaderMaterial)_boatReflection.Material).SetShaderParameter("noise", texture);
        ((ShaderMaterial)_islandReflection.Material).SetShaderParameter("noise", texture);
        Visible = false;
    }

    /// <summary>Começa do escuro.</summary>
    public void Open()
    {
        _clock = 0;
        Visible = true;
        Arrange();
    }

    public void Close() => Visible = false;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            _clock += delta;
            Arrange();
        }
    }

    /// <summary>Tudo se mede pela altura da tela e se prende ao lado direito, para o menu caber à esquerda em qualquer largura.</summary>
    private void Arrange()
    {
        var height = Size.Y;
        var time = (float)_clock;
        var approach = 1f - Mathf.Pow(1f - (float)Mathf.Min(_clock / ApproachSeconds, 1), 2f);
        // Em janelas quase quadradas a ilha sai um pouco pela direita, para o barco não ficar atrás do menu.
        var middle = Mathf.Max(height * 0.74f, Size.X - (height * 0.62f));
        var sun = new Vector2((middle / height) - 0.17f, SunHeight - (0.012f * approach));
        _sky.SetShaderParameter("size", Size);
        _sky.SetShaderParameter("horizon", Horizon);
        _sky.SetShaderParameter("sun", sun);
        _veil.SetShaderParameter("fade", 1f - Mathf.SmoothStep(0f, 1f, (float)(_clock / FadeSeconds)));

        // A serra fica parada no fundo: é a ilha, mais perto, que cresce, e daí vem a sensação de distância.
        Place(_range, _rangeReflection, new Vector2(middle - (height * 0.02f), height * (Horizon + 0.003f)), height * 1.75f, 0.35f);

        // A ilha cresce muito devagar, como para quem se aproxima dela.
        var islandWidth = height * (1.02f + (0.05f * approach));
        var islandAt = new Vector2(middle + (height * 0.21f), height * (Horizon + 0.006f));
        Place(_island, _islandReflection, islandAt, islandWidth, 0.32f);

        var swell = new Vector2(Mathf.Sin(time * 0.31f) * 0.004f, Mathf.Sin(time * 0.9f) * 0.004f) * height;
        var boatAt = new Vector2(
            middle + (height * Mathf.Lerp(-0.17f, -0.10f, approach)), height * Mathf.Lerp(0.88f, 0.835f, approach)) + swell;
        Place(_boat, _boatReflection, boatAt, height * Mathf.Lerp(0.28f, 0.23f, approach), 0.5f);
        _boat.PivotOffset = new Vector2(_boat.Size.X * 0.5f, _boat.Size.Y);
        _boat.Rotation = (Mathf.Sin(time * 0.83f) * 0.014f) + (Mathf.Sin(time * 1.37f) * 0.006f);
        _boatReflection.PivotOffset = new Vector2(_boat.Size.X * 0.5f, 0);
        _boatReflection.Rotation = -_boat.Rotation;
        _gulls.QueueRedraw();

        // O galho entra pelo canto de cima, preso fora da tela, e balança com a brisa.
        var branch = _branch.Texture.GetSize();
        _branch.Size = new Vector2(height * 0.56f, height * 0.56f * branch.Y / branch.X);
        _branch.Position = new Vector2(Size.X - (_branch.Size.X * 0.9f), -_branch.Size.Y * 0.14f);
        _branch.PivotOffset = new Vector2(_branch.Size.X, 0);
        _branch.Rotation = (Mathf.Sin(time * 0.47f) * 0.010f) + (Mathf.Sin(time * 1.13f) * 0.004f);
    }

    /// <param name="waterline">Meio da base do desenho, sobre a linha d'água.</param>
    /// <param name="reach">Altura do reflexo em relação ao desenho.</param>
    private static void Place(TextureRect picture, TextureRect reflection, Vector2 waterline, float width, float reach)
    {
        var source = picture.Texture.GetSize();
        picture.Size = new Vector2(width, width * source.Y / source.X);
        picture.Position = waterline - new Vector2(width * 0.5f, picture.Size.Y);
        reflection.Size = picture.Size * new Vector2(1f, reach);
        reflection.Position = new Vector2(picture.Position.X, waterline.Y);
    }

    private void DrawGulls()
    {
        var height = Size.Y;
        for (var i = 0; i < 6; i++)
        {
            var time = (float)_clock + (i * 7.3f);
            var middle = _island.Position + (_island.Size * new Vector2(0.38f, 0.1f));
            var at = middle + (new Vector2(
                Mathf.Sin(time * (0.07f + (i * 0.006f))) * 0.42f, (Mathf.Sin(time * 0.17f) * 0.05f) - 0.04f - (i * 0.016f)) * height);
            var span = height * (0.007f + (i % 3 * 0.0022f));
            var flap = Mathf.Sin(time * 6.5f) * (Mathf.Sin(time * 0.7f) > -0.1f ? 0.5f : 0.08f);
            _gulls.DrawPolyline(
                [
                    at + new Vector2(-span, -flap * span * 0.5f), at + new Vector2(-span * 0.45f, -span * (0.25f + (flap * 0.7f))), at,
                    at + new Vector2(span * 0.45f, -span * (0.25f + (flap * 0.7f))), at + new Vector2(span, -flap * span * 0.5f),
                ],
                new Color(0.09f, 0.09f, 0.1f, 0.85f), Mathf.Max(1f, height * 0.0016f), true);
        }
    }
}
