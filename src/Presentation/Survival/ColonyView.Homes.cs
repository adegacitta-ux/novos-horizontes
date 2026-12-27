using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Survival;

/// <summary>A moradia em cada etapa: barraca, cabana e casa, e a obra que sobe em volta de quem ainda dorme ali.</summary>
public partial class ColonyView
{
    /// <summary>Quantos desenhos tem a obra de cada etapa.</summary>
    public const int HomeWorks = 3;

    /// <summary>Folga da placa e do aviso acima da cumeeira, em pixels do jogo.</summary>
    private const float RoofGap = 14f;

    /// <summary>Dias de casa pronta até a palha dar lugar às tábuas, e as tábuas às telhas; e o estado de quem foi consertada há pouco.</summary>
    private const int BoardRoofDays = 12;
    private const int ShingleRoofDays = 36;
    private const int FreshRepair = 85;
    private const int BigFamily = 2;

    /// <summary>Brilho da camada pintada, que as imagens trazem em branco.</summary>
    private const float PaintLight = 1.15f;

    /// <summary>A cor da porta e das janelas de cada família, na ordem das cores das barracas.</summary>
    private static readonly Color[] HomePaints = [new("8f733c"), new("4c5f6e"), new("7a463b"), new("5d4f61"), new("54644f"), new("8a5d42")];

    private readonly Dictionary<int, (long Hour, Dwelling Look)> _dwellings = [];
    private readonly Dictionary<Dwelling, ImageTexture> _pictures = [];

    /// <summary>Barraca ou cabana, com a cor de quem mora nela.</summary>
    public string HomeLook(Building home) => $"{NameOf(home.Stage)}_{PaintOf(home)}";

    /// <summary>Medidas de cada forma de casa, em células a partir do centro (y para o fundo, z para cima); valem nos dois mundos.</summary>
    public readonly record struct DwellingShape(float Ridge, Vector3 Hook, Vector3 Chimney, Vector3 Window);

    public static DwellingShape ShapeOf(string form) => form switch
    {
        "family" => new(2.34f, new(0.73f, 0f, 2.24f), new(-0.33f, 0.17f, 2.66f), new(-0.03f, -0.6f, 0.75f)),
        "craft" => new(1.88f, new(0.73f, 0.22f, 1.78f), new(-0.33f, 0.38f, 2.2f), new(-0.31f, -0.17f, 0.8f)),
        _ => new(1.79f, new(0.71f, 0f, 1.69f), new(-0.33f, 0.17f, 2f), new(-0.05f, -0.56f, 0.71f)),
    };

    /// <summary>O ponto na tela de uma medida em células.</summary>
    private static Vector2 Lifted(Vector3 point) => Flat(point.X, point.Y) - new Vector2(0, point.Z * 39.2f);

    /// <summary>A cara de uma casa: a forma vem de quem mora nela, o telhado do tempo, e o remendo do último conserto.</summary>
    public readonly record struct Dwelling(string Form, string Roof, Color Paint, bool IsPatched);

    /// <summary>
    /// A casa pronta; nulo em barraca, cabana e obra. Dois filhos dão o andar de cima, que fica mesmo depois que eles crescem;
    /// o ofício dá o telheiro de trabalho. Conferida uma vez por hora do jogo, porque percorre as famílias.
    /// </summary>
    public Dwelling? DwellingOf(Building home)
    {
        if (home.Stage != HomeStage.House || home.Rebuild is not null)
        {
            return null;
        }

        var hour = _colony!.Time.TotalMinutes / 60;
        if (!_dwellings.TryGetValue(home.Id, out var known) || known.Hour != hour)
        {
            _dwellings[home.Id] = known = (hour, LookAt(home));
        }

        return known.Look;
    }

    private Dwelling LookAt(Building home)
    {
        var ready = _colony!.BuildingRecords.FirstOrDefault(r => r.Id == home.Id)?.Steps?.LastOrDefault()?.Minute ?? 0;
        var days = (_colony.Time.TotalMinutes - ready) / GameTime.MinutesPerDay;
        var roof = days >= ShingleRoofDays ? "shingle" : days >= BoardRoofDays ? "board" : "thatch";
        return new(FormOf(home), roof, HomePaints[PaintOf(home)], roof != "thatch" && home.Condition >= FreshRepair);
    }

    private string FormOf(Building home) =>
        _colony!.People.Count(p => _colony.ParentsOf(p).Any(q => home.Shelters(q.Id))) >= BigFamily ? "family"
        : TradeAt(home) is not null ? "craft" : "simple";

    private int PaintOf(Building home) => home.OwnerId is { } id && _colony!.FindPerson(id) is { } owner ? TentLookOf(owner) : 0;

    /// <summary>Desenho da moradia de uma pessoa, para os painéis; as crianças moram com os pais. Nulo para quem ainda não tem uma.</summary>
    public Texture2D? HomePictureOf(Person person) =>
        _colony!.Buildings.FirstOrDefault(b => b is { Kind: BuildingKind.Tent, IsComplete: true } && b.Shelters(person.Id)) is { } home
            ? DwellingOf(home) is { } dwelling ? PictureOf(dwelling) : Sprites.Get(HomeLook(home)).Texture : null;

    /// <summary>A casa em uma imagem só, com a pintura e o remendo, para os painéis. Guardada: as casas parecidas repetem a mesma.</summary>
    private ImageTexture PictureOf(Dwelling dwelling)
    {
        if (!_pictures.TryGetValue(dwelling, out var picture))
        {
            var name = $"dw_{dwelling.Form}_{dwelling.Roof}";
            var image = LayerImage(name, Colors.White);
            var frame = new Rect2I(Vector2I.Zero, image.GetSize());
            image.BlendRect(LayerImage($"{name}_trim", dwelling.Paint * PaintLight), frame, Vector2I.Zero);
            if (dwelling.IsPatched)
            {
                image.BlendRect(LayerImage($"{name}_patch", Colors.White), frame, Vector2I.Zero);
            }

            image.GenerateMipmaps();
            _pictures[dwelling] = picture = ImageTexture.CreateFromImage(image);
        }

        return picture;
    }

    private static Image LayerImage(string name, Color color)
    {
        var image = Sprites.Get(name).Texture.GetImage();
        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        if (color == Colors.White)
        {
            return image;
        }

        var pixels = image.GetData();
        for (var i = 0; i < pixels.Length; i++)
        {
            var part = (i % 4) switch { 0 => color.R, 1 => color.G, 2 => color.B, _ => 1f };
            pixels[i] = (byte)Math.Min(255f, pixels[i] * part);
        }

        return Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, pixels);
    }

    /// <summary>Desenho da obra em volta da moradia; nulo sem obra. A casa de ofício sobe como a simples: o telheiro se abre no fim.</summary>
    public string? HomeWorkLook(Building home) => home.Rebuild is { } next
        ? $"{(next == HomeStage.House ? FormOf(home) == "family" ? "dw_family" : "dw_simple" : NameOf(next))}_work_{Math.Min((int)((SiteOf(home).Raised ?? 0f) * HomeWorks), HomeWorks - 1)}"
        : null;

    /// <summary>Se há alguém dentro, dormindo ou se protegendo.</summary>
    public bool IsSleepingIn(Building home) => _colony!.People.Any(p => home.Shelters(p.Id) && IsInsideTent(p));

    /// <summary>A fumaça sai com gente em casa e frio lá fora: pela chaminé ou, onde não há uma, pelo alto do telhado e da lona.</summary>
    public bool HasChimneySmoke(Building home) => home.Rebuild is null && IsSleepingIn(home) && !_colony!.IsDark(home)
        && (_colony.IsHearthBurning(home) || (home.Stage == HomeStage.House && (_colony.IsNight || _colony.Season == Season.Winter)));

    /// <summary>Quem leva a lenha da noite para casa: um dos adultos, sempre o mesmo.</summary>
    private Person? FirewoodCarrierOf(Building home) => _colony!.IsHearthBurning(home)
        ? _colony.People.FirstOrDefault(p => p.IsAlive && _colony.CanWork(p) && _colony.TentOf(p) == home) : null;

    /// <summary>Se a pessoa vai para casa com a lenha da noite nos braços.</summary>
    private bool IsTakingFirewoodHome(Person person) =>
        person is { Cargo: null, StepTarget: not null, Order.Kind: OrderKind.Rest } && _colony!.Time.Hour >= _colony.Rules.NightStartHour
        && _colony.TentOf(person) is { } home && FirewoodCarrierOf(home) == person;

    /// <summary>Se a lenha da noite já está ao lado da porta: só depois que alguém chega com ela.</summary>
    public bool HasFirewoodPile(Building home) => home is { Kind: BuildingKind.Tent, IsComplete: true, Rebuild: null }
        && FirewoodCarrierOf(home) is { } carrier && IsInsideTent(carrier);

    /// <summary>Quanto da luz de dentro se vê: sem fogo, só um resto de vela.</summary>
    public float IndoorLight(Building home) => _colony!.IsDark(home) ? 0.25f : 1f;

    /// <summary>Onde fica a lenha da noite, em células a partir do centro: ao pé da parede da janela, ou debaixo do telheiro da casa de ofício.</summary>
    public Vector2 FirewoodPlaceOf(Building home) => DwellingOf(home) switch
    {
        { Form: "craft" } => new(0.08f, -0.68f),
        not null => new(-0.14f, -0.78f),
        _ => new(-0.14f, -0.7f),
    };

    private static string NameOf(HomeStage stage) => stage switch { HomeStage.House => "house", HomeStage.Cabin => "cabin", _ => "tent" };

    /// <summary>Altura do desenho, para o que fica acima dele.</summary>
    private static float TopOf(Building home) => Math.Max(TopOf(home.Stage), TopOf(home.Rebuild ?? HomeStage.Tent));

    private float RoofOf(Building home) => DwellingOf(home) is { } dwelling ? (ShapeOf(dwelling.Form).Ridge * 39.2f) + RoofGap : TopOf(home);

    private static float TopOf(HomeStage stage) => stage switch { HomeStage.House => 104f, HomeStage.Cabin => 82f, _ => 60f };

    /// <summary>De onde pende a placa do ofício: a ponta da cumeeira de cada etapa.</summary>
    private static Vector2 SignHookOf(HomeStage stage) => stage switch { HomeStage.Cabin => new(21, -62), _ => new(13, -48) };

    private void DrawHome(Building home, Vector2 at)
    {
        var work = HomeWorkLook(home);
        if (work is not null)
        {
            DrawSprite($"{work}_back", at);
        }

        if (DwellingOf(home) is { } dwelling)
        {
            DrawDwelling(dwelling, at, WearOf(home));
        }
        else
        {
            DrawSprite(HomeLook(home), at, 1f, WearOf(home));
        }

        if (IsSleepingIn(home))
        {
            DrawOccupied(home, at, IndoorLight(home));
        }

        if (HasFirewoodPile(home))
        {
            DrawSprite("logs", at + Lifted(new(FirewoodPlaceOf(home).X, FirewoodPlaceOf(home).Y, 0f)), 0.55f);
        }

        if (work is not null)
        {
            DrawSprite($"{work}_front", at);
            if (SiteOf(home).HasPile)
            {
                DrawSprite("logs", at + new Vector2(-34f, 6f), 0.8f);
            }

            var top = TopOf(home) + 6f;
            DrawWorkBadge(at + new Vector2(-27, 2 - top), at + new Vector2(-16, -top), (float)home.WorkDone / _colony!.WorkRuleOf(home).WorkMinutes);
            return;
        }

        DrawRepairSign(home, at - new Vector2(0, RoofOf(home)));
        if (HasChimneySmoke(home))
        {
            var chimney = DwellingOf(home) is { } house ? Lifted(ShapeOf(house.Form).Chimney) : new Vector2(0, home.Stage == HomeStage.Cabin ? -64 : -49);
            DrawChimneySmoke(at + chimney, home.Id, home.Stage == HomeStage.House ? 1f : 0.6f);
        }
    }

    /// <summary>A casa em camadas: o desenho dela, a pintura na cor da família e o remendo, que a neve cobre.</summary>
    private void DrawDwelling(Dwelling dwelling, Vector2 at, Color wear)
    {
        var name = $"dw_{dwelling.Form}_{dwelling.Roof}";
        DrawSprite(name, at, 1f, wear);
        var paint = dwelling.Paint * PaintLight * wear;
        DrawLayer($"{name}_trim", at, paint with { A = 1f });
        if (dwelling.IsPatched && _snow < 1f)
        {
            DrawLayer($"{name}_patch", at, wear with { A = 1f - _snow });
        }
    }

    /// <summary>Uma camada por cima de um desenho, sem sombra nem clique próprios.</summary>
    private void DrawLayer(string name, Vector2 at, Color color)
    {
        var sprite = Sprites.Get(name);
        DrawTextureRect(sprite.Texture, sprite.At(at), false, color with { A = color.A * _veil });
    }

    /// <summary>Luz de lanterna: pela abertura da barraca, ou pela janela e pelas frestas da porta.</summary>
    private void DrawOccupied(Building home, Vector2 at, float strength)
    {
        var stage = home.Stage;
        var flicker = 1f + (0.08f * Mathf.Sin((float)(_clock * 5) + at.X));

        // Perto da fogueira a luz dela já soma verde; ali o brilho é mais vermelho, para não sair amarelo.
        var green = Mathf.Lerp(0.34f, 0.72f, Mathf.Clamp(at.DistanceTo(_toWorld(_colony!.Camp)) / 300f, 0f, 1f));
        var glow = new Color(1.5f * flicker, green * flicker, 0.18f, (_colony!.IsNight ? 0.8f : 0.22f) * strength);
        if (stage == HomeStage.Tent)
        {
            DrawPolygon(
                [at + new Vector2(15, -24), at + new Vector2(12, 11), at + new Vector2(24, 4)],
                [glow with { A = glow.A * 0.15f }, glow, glow with { A = glow.A * 0.7f }]);
            return;
        }

        // Na casa de ofício a janela fica debaixo do telheiro, fora da vista: só a porta deixa sair luz.
        var dwelling = DwellingOf(home);
        if (dwelling?.Form != "craft")
        {
            var window = at + (dwelling is { } house ? Lifted(ShapeOf(house.Form).Window) : new Vector2(-20.5f, -18f));
            DrawPolygon(
                [window + new Vector2(-3.6f, -5.4f), window + new Vector2(3.6f, -1.8f), window + new Vector2(3.6f, 5.4f), window + new Vector2(-3.6f, 1.8f)],
                [glow, glow, glow with { A = glow.A * 0.8f }, glow with { A = glow.A * 0.8f }]);
        }

        // A porta da casa de ofício fica mais para o fundo, para dar lugar ao telheiro.
        var sill = at + (dwelling?.Form == "craft" ? new Vector2(21, 6.5f) : new Vector2(14, 10));
        DrawLine(sill, sill + new Vector2(8, -4), glow with { A = glow.A * 0.7f }, 1f, true);
    }

    private void DrawChimneySmoke(Vector2 chimney, int seed, float strength)
    {
        for (var i = 0; i < 4; i++)
        {
            var rise = (float)Mathf.PosMod((_clock * 0.13) + (i / 4.0) + (seed * 0.23), 1.0);
            var puff = chimney + new Vector2((rise * 11f) + (Mathf.Sin((rise * 6f) + i) * 2f), -rise * 34f);
            var size = 2.5f + (rise * 8f);
            DrawTextureRect(SoftDot, new Rect2(puff - (Vector2.One * size), Vector2.One * size * 2f), false, new Color(0.7f, 0.69f, 0.66f, 0.38f * strength * (1f - rise)));
        }
    }
}
