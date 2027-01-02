using System;
using Godot;
using NovosHorizontes.Domain.Survival;
using NovosHorizontes.Domain.World;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// A última página da Crônica, ao lado da vila que ficou. Dali se lê o livro inteiro, se começa com outra família ou se
/// volta a um salvamento.
/// </summary>
public partial class EndingPage : PanelContainer
{
    private const float PageWidth = 430;
    private const float BookWidth = 1130;
    private const float Edge = 24;
    private const int PlateMargin = 24;
    private readonly Texture2D _paper = BookParts.Paper;

    /// <summary>A altura do botão embaixo do livro, com o respiro.</summary>
    private const float BookButtons = 44;

    /// <summary>Com o texto grande sobra pouca altura: os botões ficam lado a lado, e a história ganha o espaço.</summary>
    private const float LowScreen = 600;
    private const float LowPageWidth = 480;
    private const double OpenSeconds = 1.2;

    private readonly VBoxContainer _page = new();
    private readonly VBoxContainer _book = new() { Visible = false };
    private readonly VBoxContainer _lines = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _scroll = new()
    {
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        SizeFlagsVertical = SizeFlags.ExpandFill,
    };

    private readonly GridContainer _buttons = new() { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
    private readonly Label _span = BookParts.Subtitle();
    private readonly ChroniclePanel _chronicle = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly Control _sheet = new() { MouseFilter = MouseFilterEnum.Ignore, TextureRepeat = TextureRepeatEnum.Enabled };
    private readonly Button _restart;
    private Colony? _colony;

    public EndingPage()
    {
        Name = "EndingPage";
        Visible = false;

        // A folha do próprio livro. Com o livro inteiro aberto, a capa dele já é a moldura.
        _sheet.Draw += () => _sheet.DrawTextureRect(_paper, new Rect2(new Vector2(-PlateMargin, -PlateMargin), _sheet.Size + new Vector2(2 * PlateMargin, 2 * PlateMargin)), true);
        AddChild(_sheet);
        _chronicle.Name = "EndingChronicle";
        _chronicle.PlaceChosen += place =>
        {
            ShowBook(false);
            PlaceChosen?.Invoke(place);
        };
        _chronicle.PersonChosen += _chronicle.ShowPerson;

        // Cada um em uma linha só: sem largura ainda, um texto que quebra pediria a página mais alta que a tela.
        var title = BookParts.Title("A última página", 25);
        title.AutowrapMode = _span.AutowrapMode = TextServer.AutowrapMode.Off;
        _page.AddThemeConstantOverride("separation", 8);
        _page.AddChild(title);
        _page.AddChild(_span);
        _page.AddChild(BookParts.Rule());
        _lines.Name = "EndingLines";
        _lines.AddThemeConstantOverride("separation", 10);
        _scroll.AddChild(_lines);
        _page.AddChild(_scroll);
        _page.AddChild(_buttons);
        _restart = AddButton(_buttons, "Começar com outra família", () => NewFamilyChosen?.Invoke());
        AddButton(_buttons, "Ler a crônica inteira", () => ShowBook(true));
        AddButton(_buttons, "Voltar a um salvamento", () => LoadChosen?.Invoke());
        AddButton(_buttons, "Menu inicial", () => TitleChosen?.Invoke());
        AddChild(_page);

        _book.AddThemeConstantOverride("separation", 10);
        _book.AddChild(_chronicle);
        AddButton(_book, "Voltar à última página", () => ShowBook(false));
        AddChild(_book);
    }

    public event Action? NewFamilyChosen;

    public event Action? LoadChosen;

    public event Action? TitleChosen;

    /// <summary>O jogador clicou em um lugar da história.</summary>
    public event Action<GridPosition>? PlaceChosen;

    public void Open(Colony colony)
    {
        _colony = colony;
        foreach (var old in _lines.GetChildren())
        {
            _lines.RemoveChild(old);
            old.QueueFree();
        }

        _span.Text = Texts.EndingSpan(colony);
        foreach (var text in Texts.EndingPage(colony))
        {
            var line = BookParts.Wrapped(text, 18, BookParts.Ink);
            _lines.AddChild(line);
        }

        _chronicle.Reset();
        _scroll.ScrollVertical = 0;
        ShowBook(false);
        Visible = true;
        Motion.Appear(this, OpenSeconds);
        _restart.GrabFocus();
    }

    public void Close() => Visible = false;

    /// <summary>Com o livro aberto, o teclado anda por ele como pelos painéis da partida; a página tem foco próprio.</summary>
    public bool IsBookOpen => Visible && _book.Visible;

    /// <summary>Do livro, volta à página; falso se já estava nela.</summary>
    public bool GoBack()
    {
        var wasBook = _book.Visible;
        ShowBook(false);
        return wasBook;
    }

    public override void _Process(double delta)
    {
        if (Visible && _book.Visible && _colony is not null)
        {
            _chronicle.Refresh(_colony);
        }
    }

    /// <summary>A página fica à direita, para a vila aparecer; o livro ocupa o meio.</summary>
    public void Fit()
    {
        var space = GetParent<Control>().Size;
        var isLow = space.Y < LowScreen;
        _buttons.Columns = isLow ? 2 : 1;
        var width = Mathf.Min(_book.Visible ? BookWidth : isLow ? LowPageWidth : PageWidth, space.X - (2 * Edge));
        Size = new Vector2(width, space.Y - (2 * Edge));
        _chronicle.Fit(new Vector2(width - (2 * PlateMargin), Size.Y - BookButtons - (2 * PlateMargin)));
        Position = new Vector2(_book.Visible ? (space.X - Size.X) / 2 : space.X - Size.X - Edge, Edge);
    }

    private void ShowBook(bool isBook)
    {
        (_page.Visible, _sheet.Visible, _book.Visible) = (!isBook, !isBook, isBook);
        AddThemeStyleboxOverride("panel", isBook ? new StyleBoxEmpty() : Sheet());
        Callable.From(Fit).CallDeferred();
        if (Visible && !isBook)
        {
            _restart.GrabFocus();
        }
    }

    private static Button AddButton(Container box, string text, Action action)
    {
        var button = GameHud.CreateAnswer(text);
        button.CustomMinimumSize = new Vector2(212, 34);
        button.SizeFlagsHorizontal = SizeFlags.Fill;
        MenuStyle.MakeSelectable(button, () => { });
        button.Pressed += action;
        box.AddChild(button);
        return button;
    }

    private static StyleBoxFlat Sheet()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color("e3d5b0"),
            BorderColor = BookParts.Brown,
            ShadowColor = new Color(0, 0, 0, 0.5f),
            ShadowSize = 14,
        };
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(PlateMargin);
        return style;
    }
}
