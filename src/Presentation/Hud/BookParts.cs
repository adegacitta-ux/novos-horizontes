using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A letra, a tinta e as peças que o livro, o jornal e o caderno repetem. Ver docs/UI_UX.md, seção 19.8.</summary>
internal static class BookParts
{
    public static readonly Color Ink = new("33261a");
    public static readonly Color Brown = new("4a2a16");
    public static readonly Color Rust = new("7a3323");
    public static readonly Color Faded = new("5a4630");
    public static readonly Color Cream = new("f7ead0");
    private const int FaceSide = 32;

    private static readonly Lazy<Font> Regular = new(() => Load("alegreya_400"));
    private static readonly Lazy<Font> Strong = new(() => Load("alegreya_700"));
    private static readonly Lazy<Font> Slanted = new(() => Load("alegreya_italic_400"));

    /// <summary>Alegreya, a letra dos livros; o que ela não tem vem da letra padrão.</summary>
    public static Font Font(bool isBold = false) => isBold ? Strong.Value : Regular.Value;

    /// <summary>Para o que alguém disse ou gravou.</summary>
    public static Font ItalicFont => Slanted.Value;

    private static FontVariation Load(string name) => new()
    {
        BaseFont = GD.Load<Font>($"res://assets/fonts/{name}.ttf"),
        Fallbacks = [ThemeDB.FallbackFont],
    };

    /// <summary>O grão do papel. Quem desenha com ele guarda a referência, para ele não sumir da memória entre dois quadros.</summary>
    public static Texture2D Paper => GD.Load<Texture2D>("res://assets/book/paper.webp");

    /// <summary>Uma linha que não quebra.</summary>
    public static Label Written(string text, int size, Color color, bool isBold = false)
    {
        var label = new Label { Text = text };
        label.AddThemeFontOverride("font", Font(isBold));
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("line_spacing", -2);
        return label;
    }

    /// <summary>Um texto que quebra na largura da página.</summary>
    public static Label Wrapped(string text, int size, Color color, bool isBold = false)
    {
        var label = Written(text, size, color, isBold);
        (label.AutowrapMode, label.SizeFlagsHorizontal) = (TextServer.AutowrapMode.WordSmart, Control.SizeFlags.ExpandFill);
        return label;
    }

    /// <summary>O título de uma página, na letra do nome do jogo.</summary>
    public static Label Title(string text = "", int size = 26)
    {
        var title = Wrapped(text, size, Brown);
        title.AddThemeFontOverride("font", MenuStyle.TitleFont());
        title.HorizontalAlignment = HorizontalAlignment.Center;
        return title;
    }

    /// <summary>A linha inclinada embaixo do título.</summary>
    public static Label Subtitle(string text = "")
    {
        var line = Wrapped(text, 16, Faded);
        line.AddThemeFontOverride("font", Slanted.Value);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        return line;
    }

    /// <summary>O nome de uma parte da página.</summary>
    public static Label Heading(string text)
    {
        var heading = Wrapped(text, 15, Rust);
        heading.AddThemeFontOverride("font", MenuStyle.TitleFont());
        return heading;
    }

    /// <summary>Texto com ligações, na tinta do livro.</summary>
    public static RichTextLabel Rich(string text, int size, Color color, Action<string> follow)
    {
        var label = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            Text = text,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,

            // A roda do mouse continua rolando a página por cima do texto.
            MouseFilter = Control.MouseFilterEnum.Pass,
            MetaUnderlined = false,
        };
        label.AddThemeFontOverride("normal_font", Font());
        label.AddThemeFontOverride("bold_font", Font(true));
        label.AddThemeFontSizeOverride("normal_font_size", size);
        label.AddThemeFontSizeOverride("bold_font_size", size);
        label.AddThemeColorOverride("default_color", color);
        label.AddThemeConstantOverride("line_separation", -2);
        label.MetaClicked += meta => follow(meta.AsString());
        return label;
    }

    /// <summary>Um botão escrito no papel, sem caixa até o mouse passar.</summary>
    public static Button Link(string text, int size = 15, bool isToggle = false)
    {
        var button = new Button { Text = text, ToggleMode = isToggle };
        WriteOnPaper(button, size);
        return button;
    }

    public static void WriteOnPaper(Button button, int size)
    {
        button.FocusMode = Control.FocusModeEnum.None;
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        button.AddThemeFontOverride("font", Font(true));
        button.AddThemeFontSizeOverride("font_size", size);
        foreach (var (state, color) in new[]
        {
            ("font_color", Rust), ("font_hover_color", Brown), ("font_pressed_color", Cream), ("font_hover_pressed_color", Cream),
            ("font_disabled_color", Faded with { A = 0.55f }), ("font_focus_color", Rust),
        })
        {
            button.AddThemeColorOverride(state, color);
        }

        foreach (var (state, color) in new[]
        {
            ("normal", Rust with { A = 0f }), ("hover", Rust with { A = 0.14f }), ("pressed", Rust), ("hover_pressed", Rust.Lightened(0.1f)),
            ("disabled", Rust with { A = 0f }),
        })
        {
            var style = new StyleBoxFlat { BgColor = color };
            style.SetCornerRadiusAll(3);
            (style.ContentMarginLeft, style.ContentMarginRight, style.ContentMarginTop, style.ContentMarginBottom) = (7, 7, 1, 1);
            button.AddThemeStyleboxOverride(state, style);
        }
    }

    /// <summary>O rosto de alguém, que leva à pessoa com um clique.</summary>
    public static Control Face(Colony colony, Person person, Action<int> choose, int side = FaceSide)
    {
        var face = new Portrait(side, side + 2)
        {
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            TooltipText = person.Name,
        };
        face.Show(colony, person);
        face.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                choose(person.Id);
            }
        };
        return face;
    }

    /// <summary>Uma gravura de assets/book, que ocupa a largura da página.</summary>
    /// <param name="shape">A altura em relação à largura.</param>
    public static BookPicture Engraving(string name, float shape = 0.52f) => new() { Texture = GD.Load<Texture2D>($"res://assets/book/{name}.webp"), Shape = shape };

    public static ScrollContainer Scroll(Control content)
    {
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        scroll.AddChild(content);
        var bar = scroll.GetVScrollBar();
        foreach (var (state, alpha) in new[] { ("scroll", 0.12f), ("grabber", 0.45f), ("grabber_highlight", 0.65f), ("grabber_pressed", 0.8f) })
        {
            var style = new StyleBoxFlat { BgColor = Faded with { A = alpha } };
            style.SetCornerRadiusAll(3);
            (style.ContentMarginLeft, style.ContentMarginRight) = (3, 3);
            bar.AddThemeStyleboxOverride(state, style);
        }

        return scroll;
    }

    public static ColorRect Rule(float height = 1, float opacity = 0.5f) => new() { Color = Faded with { A = opacity }, CustomMinimumSize = new Vector2(0, height), MouseFilter = Control.MouseFilterEnum.Ignore };
}

/// <summary>Uma gravura cuja altura acompanha a largura que a página lhe dá, sem deformar: o que não cabe fica de fora.</summary>
internal sealed partial class BookPicture : TextureRect
{
    public BookPicture()
    {
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCovered;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += () => CustomMinimumSize = new Vector2(0, Mathf.Round(Size.X * Shape));
    }

    public float Shape { get; init; }
}
