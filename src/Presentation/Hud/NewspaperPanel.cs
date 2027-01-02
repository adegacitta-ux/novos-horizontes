using System;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// Uma folha do jornal: manchete e notícias à esquerda, os números do período à direita. Cada notícia leva a quem ou ao
/// que ela conta, e as folhas antigas ficam a um clique.
/// </summary>
public partial class NewspaperPanel : VBoxContainer
{
    private const float NewsWidth = 440;
    private const float FiguresWidth = 220;
    private const float SheetHeight = 268;

    private static readonly Color Ink = new("2c251c");
    private static readonly Color FadedInk = new("5f5340");
    private static readonly Color Rust = new("7a3323");

    private readonly Label _line = Written("", 12, FadedInk);
    private readonly Label _note = Written("", 11, FadedInk);
    private readonly VBoxContainer _news = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly VBoxContainer _figures = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _scroll;
    private readonly ScrollContainer _figuresScroll;
    private readonly Button _older = PaperButton("Anterior");
    private readonly Button _newer = PaperButton("Seguinte");

    /// <summary>A folha aberta; nulo segue a mais nova.</summary>
    private int? _number;
    private int _last;
    private string _shown = "";

    public NewspaperPanel()
    {
        Name = "Newspaper";
        AddThemeConstantOverride("separation", 4);
        var top = new HBoxContainer();
        (_older.Name, _newer.Name) = ("OlderEdition", "NewerEdition");
        _older.Pressed += () => Turn(-1);
        _newer.Pressed += () => Turn(1);
        var title = Written(Texts.NewspaperName, 30, Ink);
        title.AddThemeFontOverride("font", GD.Load<Font>("res://assets/fonts/cinzel_600.woff2"));
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var close = PaperButton("Fechar");
        close.Name = "CloseNewspaper";
        close.Pressed += () => Closed?.Invoke();
        top.AddChild(_older);
        top.AddChild(_newer);
        top.AddChild(title);
        top.AddChild(close);
        AddChild(top);
        AddChild(Rule(2));
        _line.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_line);
        AddChild(Rule(1));

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 14);
        _scroll = Column(_news, NewsWidth);
        _news.AddThemeConstantOverride("separation", 7);
        _figures.AddThemeConstantOverride("separation", 3);
        columns.AddChild(_scroll);
        columns.AddChild(new ColorRect { Color = FadedInk with { A = 0.6f }, CustomMinimumSize = new Vector2(1, 0) });
        _figuresScroll = Column(_figures, FiguresWidth);
        columns.AddChild(_figuresScroll);
        AddChild(columns);
        AddChild(Rule(1));
        AddChild(_note);
    }

    public event Action? Closed;

    /// <summary>O jogador clicou em uma notícia e quer ver de quem ou do que ela fala.</summary>
    public event Action<NewsItem>? NewsChosen;

    /// <summary>Volta à folha mais nova.</summary>
    public void Reset() => (_number, _shown) = (null, "");

    /// <summary>Com o texto grande sobra menos altura: a folha encurta e rola, em vez de sair da tela.</summary>
    public void Fit(float room)
    {
        var rest = GetCombinedMinimumSize().Y - _scroll.CustomMinimumSize.Y;
        var height = Mathf.Clamp(room - rest, 80, SheetHeight);
        _scroll.CustomMinimumSize = new Vector2(NewsWidth, height);
        _figuresScroll.CustomMinimumSize = new Vector2(FiguresWidth, height);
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

    /// <summary>A folha de papel em que o painel é escrito.</summary>
    internal static StyleBoxFlat Paper()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color("d6c8a2"),
            BorderColor = new Color("a8956a"),
            ShadowColor = new Color(0, 0, 0, 0.45f),
            ShadowSize = 7,
        };
        style.SetBorderWidthAll(1);
        style.SetContentMarginAll(13);
        return style;
    }

    private void Turn(int step) => _number = Math.Clamp((_number ?? _last) + step, 1, _last) is var number && number == _last ? null : number;

    private void ShowNews(Edition edition, Colony colony)
    {
        StorageParts.Clear(_news);
        var isLead = true;
        foreach (var item in Texts.NewsOf(edition, colony))
        {
            var story = new VBoxContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = "Ver no jogo" };
            story.Name = isLead ? "Headline" : $"Story{_news.GetChildCount()}";
            story.AddThemeConstantOverride("separation", 0);
            story.AddChild(Passing(Written(item.Subject.ToUpperInvariant(), 10, Rust)));
            var sentence = Passing(Wrapped(isLead ? item.Sentence.TrimEnd('.') : item.Sentence, isLead ? 21 : 14, Ink));
            story.AddChild(sentence);
            story.GuiInput += input =>
            {
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    NewsChosen?.Invoke(item);
                }
            };
            story.MouseEntered += () => sentence.AddThemeColorOverride("font_color", Rust);
            story.MouseExited += () => sentence.AddThemeColorOverride("font_color", Ink);
            _news.AddChild(story);
            isLead = false;
        }

        if (edition.IsCensored)
        {
            var frame = new StyleBoxFlat { BgColor = new Color("e0d4b2"), BorderColor = FadedInk };
            frame.SetBorderWidthAll(1);
            frame.SetContentMarginAll(14);
            var blank = new PanelContainer();
            blank.AddThemeStyleboxOverride("panel", frame);
            var words = Wrapped(Texts.BlankNews, 12, FadedInk);
            words.HorizontalAlignment = HorizontalAlignment.Center;
            blank.AddChild(words);
            _news.AddChild(blank);
        }
    }

    private void ShowFigures(Edition edition, Colony colony)
    {
        StorageParts.Clear(_figures);
        if (edition.Prices.Count > 0)
        {
            Heading("Na banca");
            foreach (var price in edition.Prices)
            {
                Figure(Sprites.Icon(price.Good), Texts.Name(price.Good), Texts.PriceLine(price));
            }
        }

        Heading("No estoque");
        foreach (var stock in edition.Stock)
        {
            Figure(Sprites.Icon(stock.Resource), Texts.Name(stock.Resource), Texts.StockLine(stock));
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

        _figures.AddChild(Written(text.ToUpperInvariant(), 10, Rust));
    }

    private void Figure(Texture2D? icon, string name, string numbers)
    {
        var row = new HBoxContainer();
        if (icon is not null)
        {
            row.AddChild(new TextureRect
            {
                Texture = icon,
                CustomMinimumSize = new Vector2(20, 20),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = SizeFlags.ShrinkBegin,
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            });
        }

        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 0);
        words.AddChild(Wrapped(name, 13, Ink));
        words.AddChild(Wrapped(numbers, 11, FadedInk));
        row.AddChild(words);
        _figures.AddChild(row);
    }

    private static ScrollContainer Column(Control content, float width)
    {
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(width, SheetHeight) };
        scroll.AddChild(content);
        return scroll;
    }

    private static ColorRect Rule(float height) => new() { Color = Ink with { A = 0.75f }, CustomMinimumSize = new Vector2(0, height) };

    private static Label Written(string text, int size, Color color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static Label Wrapped(string text, int size, Color color)
    {
        var label = Written(text, size, color);
        (label.AutowrapMode, label.SizeFlagsHorizontal) = (TextServer.AutowrapMode.WordSmart, SizeFlags.ExpandFill);
        label.AddThemeConstantOverride("line_spacing", 0);
        return label;
    }

    /// <summary>Deixa o clique chegar à notícia inteira.</summary>
    private static Label Passing(Label label)
    {
        label.MouseFilter = MouseFilterEnum.Ignore;
        return label;
    }

    private static Button PaperButton(string text)
    {
        var button = GameHud.CreateButton(text);
        button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return button;
    }
}
