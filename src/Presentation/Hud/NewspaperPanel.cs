using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Uma folha do jornal: manchete, gravura e notícias à esquerda, os números do período à direita. Cada notícia leva a quem
/// ou ao que ela conta, e as folhas antigas ficam a um clique.
/// </summary>
public partial class NewspaperPanel : PanelContainer
{
    private const float WideSheet = 880;
    private const float TallSheet = 566;
    private const float FiguresShare = 0.62f;

    /// <summary>Com pouca altura, as notícias valem mais do que a gravura.</summary>
    private const float LowSheet = 440;
    private const int TitleSize = 40;
    private const int LowTitleSize = 24;

    private static readonly Color Ink = new("2a2118");
    private static readonly Color FadedInk = new("544632");

    private readonly Texture2D _paper = BookParts.Paper;
    private readonly Label _title = BookParts.Title(Texts.NewspaperName, TitleSize);
    private readonly Label _line = BookParts.Wrapped("", 15, FadedInk);
    private readonly Label _note = BookParts.Wrapped("", 15, FadedInk);
    private readonly VBoxContainer _news = new();
    private readonly VBoxContainer _figures = new();
    private readonly ScrollContainer _scroll;
    private readonly Button _older = BookParts.Link("‹ Folha anterior");
    private readonly Button _newer = BookParts.Link("Folha seguinte ›");
    private BookPicture? _picture;

    /// <summary>A folha aberta; nulo segue a mais nova.</summary>
    private int? _number;
    private int _last;
    private string _shown = "";

    public NewspaperPanel()
    {
        Name = "Newspaper";
        AddThemeStyleboxOverride("panel", Paper());
        var stains = new Control { MouseFilter = MouseFilterEnum.Ignore, TextureRepeat = TextureRepeatEnum.Enabled };
        stains.Draw += () => stains.DrawTextureRect(_paper, new Rect2(new Vector2(-Margin, -Margin), stains.Size + new Vector2(2 * Margin, 2 * Margin)), true);
        AddChild(stains);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        AddChild(column);
        (_older.Name, _newer.Name) = ("OlderEdition", "NewerEdition");
        _older.Pressed += () => Turn(-1);
        _newer.Pressed += () => Turn(1);
        _title.AddThemeColorOverride("font_color", Ink);
        _title.AddThemeConstantOverride("line_spacing", 0);
        column.AddChild(_title);
        column.AddChild(BookParts.Rule(3, 0.9f));
        _line.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(_line);
        column.AddChild(BookParts.Rule());

        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 16);
        _news.AddThemeConstantOverride("separation", 7);
        _figures.AddThemeConstantOverride("separation", 4);
        _scroll = BookParts.Scroll(_news);
        columns.AddChild(_scroll);
        columns.AddChild(new ColorRect { Color = FadedInk with { A = 0.6f }, CustomMinimumSize = new Vector2(1, 0) });
        var figures = BookParts.Scroll(_figures);
        figures.SizeFlagsStretchRatio = FiguresShare;
        columns.AddChild(figures);
        column.AddChild(columns);
        column.AddChild(BookParts.Rule());
        var foot = new HBoxContainer();
        _note.HorizontalAlignment = HorizontalAlignment.Center;
        _note.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_older);
        foot.AddChild(_note);
        foot.AddChild(_newer);
        column.AddChild(foot);
    }

    /// <summary>O jogador clicou em uma notícia e quer ver de quem ou do que ela fala.</summary>
    public event Action<NewsItem>? NewsChosen;

    /// <summary>Volta à folha mais nova.</summary>
    public void Reset() => (_number, _shown) = (null, "");

    /// <summary>Com o texto grande sobra menos espaço: a folha encolhe e rola, em vez de sair da tela.</summary>
    public void Fit(Vector2 room)
    {
        CustomMinimumSize = new Vector2(2 * Mathf.Floor(Mathf.Min(WideSheet, room.X) / 2), Mathf.Floor(Mathf.Min(TallSheet, room.Y)));
        _title.AddThemeFontSizeOverride("font_size", room.Y >= LowSheet ? TitleSize : LowTitleSize);
        if (_picture is not null)
        {
            _picture.Visible = room.Y >= LowSheet;
        }
    }

    public void Refresh(Colony colony)
    {
        _last = colony.Editions.Count;
        var edition = colony.Editions[Math.Clamp(_number ?? _last, 1, _last) - 1];
        _note.Text = Texts.EditionNote(edition, colony);
        var shown = $"{edition.Number}:{_last}";
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        _scroll.ScrollVertical = 0;
        _line.Text = Texts.EditionLine(edition, colony);
        (_older.Disabled, _newer.Disabled) = (edition.Number == 1, edition.Number == _last);
        ShowNews(edition, colony);
        ShowFigures(edition, colony);
    }

    private const int Margin = 18;

    /// <summary>A folha de papel em que o painel é escrito.</summary>
    private static StyleBoxFlat Paper()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color("e3d5b0"),
            BorderColor = new Color("a8956a"),
            ShadowColor = new Color(0, 0, 0, 0.5f),
            ShadowSize = 14,
        };
        style.SetBorderWidthAll(1);
        style.SetContentMarginAll(Margin);
        return style;
    }

    private void Turn(int step) => _number = Math.Clamp((_number ?? _last) + step, 1, _last) is var number && number == _last ? null : number;

    private void ShowNews(Edition edition, Colony colony)
    {
        StorageParts.Clear(_news);
        _picture = null;
        var others = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        others.AddThemeConstantOverride("h_separation", 18);
        others.AddThemeConstantOverride("v_separation", 8);
        foreach (var item in Texts.NewsOf(edition, colony))
        {
            var isLead = _picture is null;
            var story = new VBoxContainer
            {
                Name = isLead ? "Headline" : $"Story{others.GetChildCount() + 1}",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Stop,
                MouseDefaultCursorShape = CursorShape.PointingHand,
                TooltipText = "Ver no jogo",
            };
            story.AddThemeConstantOverride("separation", isLead ? 2 : 3);
            var sentence = Passing(BookParts.Wrapped(isLead ? item.Sentence.TrimEnd('.') : item.Sentence, isLead ? 25 : 16, Ink, isLead));
            if (isLead)
            {
                story.AddChild(Subject(item));
                story.AddChild(sentence);
                _picture = BookParts.Engraving(PictureOf(item.Subject), 0.4f);
                _picture.Material = Engraved;
                story.AddChild(_picture);
                _news.AddChild(story);
                _news.AddChild(others);
            }
            else
            {
                story.AddChild(BookParts.Rule());
                var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
                row.AddThemeConstantOverride("separation", 8);
                if (item.PersonId is { } id && colony.FindPerson(id) is { } person)
                {
                    var face = new Portrait(34, 36);
                    face.Show(colony, person);
                    row.AddChild(face);
                }

                var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
                words.AddThemeConstantOverride("separation", -2);
                words.AddChild(Subject(item));
                words.AddChild(sentence);
                row.AddChild(words);
                story.AddChild(row);
                others.AddChild(story);
            }

            story.GuiInput += input =>
            {
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    NewsChosen?.Invoke(item);
                }
            };
            story.MouseEntered += () => sentence.AddThemeColorOverride("font_color", BookParts.Rust);
            story.MouseExited += () => sentence.AddThemeColorOverride("font_color", Ink);
        }

        if (edition.IsCensored)
        {
            var frame = new StyleBoxFlat { BgColor = new Color("ece1c2"), BorderColor = FadedInk };
            frame.SetBorderWidthAll(1);
            frame.SetContentMarginAll(14);
            var blank = new PanelContainer();
            blank.AddThemeStyleboxOverride("panel", frame);
            var words = BookParts.Wrapped(Texts.BlankNews, 15, FadedInk);
            words.HorizontalAlignment = HorizontalAlignment.Center;
            blank.AddChild(words);
            _news.AddChild(blank);
        }
    }

    private static Label Subject(NewsItem item) => Passing(BookParts.Written(item.Subject.ToUpperInvariant(), 12, BookParts.Rust, isBold: true));

    private static string PictureOf(string subject) => subject switch
    {
        "Gente nova" or "Partida" => "wreck",
        "Nascimento" or "Família" or "Casamento" or "Casal" or "Amizade" or "Festa" => "fire",
        "Luto" or "Nova liderança" or "Sucessão" or "Briga" => "dusk",
        "Lavoura" => "crop",
        "Bichos" => "fields",
        "Estação" => "winter",
        "Banca" or "Negócios" or "Banco" or "Moedas" or "Ofício" => "market",
        "Mata" or "Lugares" or "Memória" => "isle",
        _ => "houses",
    };

    /// <summary>Uma só tinta, como se a gravura tivesse sido impressa.</summary>
    private static ShaderMaterial Engraved => new() { Shader = GD.Load<Shader>("res://assets/shaders/engraving.gdshader") };

    private void ShowFigures(Edition edition, Colony colony)
    {
        StorageParts.Clear(_figures);
        if (edition.Prices.Count > 0)
        {
            Heading("Na banca");
            foreach (var price in edition.Prices)
            {
                Figure(Picture.TextureOf(price.Good), Texts.Name(price.Good), Texts.PriceLine(price));
            }
        }

        Heading("No estoque");
        foreach (var stock in edition.Stock)
        {
            Figure(Picture.TextureOf(stock.Resource), Texts.Name(stock.Resource), Texts.StockLine(stock));
        }

        if (edition.Businesses.Count > 0)
        {
            Heading("Negócios");
            foreach (var business in edition.Businesses)
            {
                Figure(null, Texts.PressName(colony, business), Texts.BusinessLine(business));
            }
        }
    }

    private void Heading(string text)
    {
        if (_figures.GetChildCount() > 0)
        {
            _figures.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        }

        _figures.AddChild(BookParts.Heading(text));
    }

    private void Figure(Texture2D? icon, string name, string numbers)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        if (icon is not null)
        {
            row.AddChild(new TextureRect
            {
                Texture = icon,
                CustomMinimumSize = new Vector2(34, 32),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            });
        }

        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", -3);
        words.AddChild(BookParts.Wrapped(name, 16, Ink));
        words.AddChild(BookParts.Wrapped(numbers, 14, FadedInk));
        row.AddChild(words);
        _figures.AddChild(row);
    }

    /// <summary>Deixa o clique chegar à notícia inteira.</summary>
    private static Label Passing(Label label)
    {
        label.MouseFilter = MouseFilterEnum.Ignore;
        return label;
    }
}
