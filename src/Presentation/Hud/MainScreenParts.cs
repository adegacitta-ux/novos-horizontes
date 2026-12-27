using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A letra e os fundos da tela principal. Ver docs/UI_UX.md, seção 19.</summary>
internal static class HudStyle
{
    public static readonly Color Text = new("efe5cf");
    public static readonly Color Muted = new("d3c5a8");
    public static readonly Color Warning = new("f0b65c");
    private static readonly Color Ink = new("150e08");

    /// <summary>Alegreya Sans; o que ela não tem, como setas e sinais, vem da letra padrão.</summary>
    public static Font Font(bool isBold = false) => isBold ? Bold.Value : Regular.Value;

    private static readonly Lazy<Font> Regular = new(() => Load("alegreya_sans_400"));
    private static readonly Lazy<Font> Bold = new(() => Load("alegreya_sans_700"));

    private static FontVariation Load(string name) => new()
    {
        BaseFont = GD.Load<Font>($"res://assets/fonts/{name}.ttf"),
        Fallbacks = [ThemeDB.FallbackFont],
    };

    public static void Write(Control label, int size, Color color, bool isBold = false)
    {
        label.AddThemeFontOverride("font", Font(isBold));
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
    }

    /// <summary>Letra direto sobre o mundo: um contorno escuro garante a leitura em cima da neve e da areia.</summary>
    public static void Outline(Control label)
    {
        label.AddThemeColorOverride("font_outline_color", Ink with { A = 0.85f });
        label.AddThemeConstantOverride("outline_size", 5);
    }

    /// <summary>Uma faixa escura no alto, que some para baixo.</summary>
    public static StyleBox TopBand() => new StyleBoxTexture
    {
        Texture = new GradientTexture2D
        {
            Gradient = new Gradient
            {
                Offsets = [0f, 0.7f, 1f],
                Colors = [Ink with { A = 0.93f }, Ink with { A = 0.72f }, Ink with { A = 0f }],
            },
            FillTo = new Vector2(0, 1),
            Width = 4,
            Height = 64,
        },
        ContentMarginLeft = 12,
        ContentMarginRight = 10,
        ContentMarginTop = 3,
        ContentMarginBottom = 9,
    };

    /// <summary>Um aviso ou uma informação curta, com as pontas redondas.</summary>
    public static StyleBoxFlat Pill(float opacity = 0.87f)
    {
        var style = new StyleBoxFlat { BgColor = new Color("1b120b") with { A = opacity } };
        style.SetCornerRadiusAll(15);
        (style.ContentMarginLeft, style.ContentMarginRight, style.ContentMarginTop, style.ContentMarginBottom) = (14, 14, 5, 5);
        return style;
    }

    /// <summary>Um botão que só mostra fundo com o mouse em cima ou quando está ligado.</summary>
    public static void MakeQuiet(Button button, int margin = 5)
    {
        foreach (var (state, opacity) in new[] { ("normal", 0f), ("hover", 0.2f), ("pressed", 0.3f), ("hover_pressed", 0.38f), ("disabled", 0f) })
        {
            var style = new StyleBoxFlat { BgColor = MenuStyle.Gold with { A = opacity } };
            style.SetCornerRadiusAll(15);
            style.SetContentMarginAll(margin);
            button.AddThemeStyleboxOverride(state, style);
        }
    }
}

/// <summary>As quatro estações em volta, com um ponteiro no dia do ano.</summary>
internal sealed partial class SeasonDial : Control
{
    private static readonly Color[] Seasons = [new("8aa86a"), new("e3b04f"), new("b8693a"), new("a9c0cc")];
    private float _year;

    public SeasonDial()
    {
        CustomMinimumSize = new Vector2(34, 34);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    /// <summary>Quanto do ano já passou, de 0 a 1.</summary>
    public void Show(float year)
    {
        if (Math.Abs(year - _year) > 0.002f)
        {
            _year = year;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var center = Size / 2;
        for (var i = 0; i < Seasons.Length; i++)
        {
            var from = (i * Mathf.Pi / 2) - (Mathf.Pi / 2);
            var isNow = (int)(_year * 4) == i;
            DrawArc(center, 14, from + 0.07f, from + (Mathf.Pi / 2) - 0.07f, 12, Seasons[i] with { A = isNow ? 1f : 0.42f }, isNow ? 5 : 3.5f, true);
        }

        var tip = center + (Vector2.Up.Rotated(_year * Mathf.Tau) * 14);
        DrawLine(center, tip, HudStyle.Text, 2, true);
        DrawCircle(center, 2.6f, MenuStyle.Gold);
    }
}

/// <summary>Quanto falta para a meta: um anel que se fecha, com o número no meio.</summary>
internal sealed partial class AimRing : Control
{
    private float _done;
    private string _text = "";

    public AimRing()
    {
        CustomMinimumSize = new Vector2(46, 46);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Show(float done, string text)
    {
        done = Mathf.Clamp(done, 0, 1);
        if (!Mathf.IsEqualApprox(done, _done) || text != _text)
        {
            (_done, _text) = (done, text);
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var center = Size / 2;
        DrawArc(center, 19, 0, Mathf.Tau, 48, new Color(0, 0, 0, 0.55f), 5, true);
        if (_done > 0)
        {
            DrawArc(center, 19, -Mathf.Pi / 2, (-Mathf.Pi / 2) + (_done * Mathf.Tau), 48, MenuStyle.Gold, 5, true);
        }

        var font = HudStyle.Font(true);
        DrawString(font, new Vector2(0, center.Y + 5), _text, HorizontalAlignment.Center, Size.X, 13, HudStyle.Text);
    }
}

/// <summary>O céu de agora em um desenho pequeno; a palavra fica na explicação.</summary>
internal sealed partial class SkyGlyph : Control
{
    private string _sky = "";

    public SkyGlyph()
    {
        CustomMinimumSize = new Vector2(24, 24);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public void Show(Colony colony)
    {
        var sky = Texts.Sky(colony);
        if (sky != _sky)
        {
            _sky = sky;
            TooltipText = $"Céu: {sky}";
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var center = Size / 2;
        var sun = new Color("f3c766");
        var cloud = new Color("c9ced0");
        switch (_sky)
        {
            case "sol":
                DrawCircle(center, 5, sun);
                for (var i = 0; i < 8; i++)
                {
                    var ray = Vector2.Up.Rotated(i * Mathf.Pi / 4);
                    DrawLine(center + (ray * 7.5f), center + (ray * 11), sun, 2, true);
                }

                break;
            case "noite":
                // Dois arcos que se encontram nas pontas: o de fora, com raio 9, e o de dentro, com raio 8, 5 para o lado.
                var moon = new List<Vector2>();
                for (var i = -8; i <= 8; i++)
                {
                    moon.Add(center + (Vector2.Left.Rotated(2.056f * i / 8) * 9));
                }

                for (var i = 7; i >= -7; i--)
                {
                    moon.Add(center + new Vector2(5, 0) + (Vector2.Left.Rotated(1.471f * i / 8) * 8));
                }

                DrawColoredPolygon([.. moon], new Color("d9dfe8"));
                break;
            default:
                DrawCircle(center + new Vector2(-4, -3), 5, cloud);
                DrawCircle(center + new Vector2(3, -5), 6, cloud);
                DrawRect(new Rect2(center + new Vector2(-8, -4), new Vector2(17, 6)), cloud);
                for (var i = -1; i <= 1; i++)
                {
                    var from = center + new Vector2(i * 5.5f, 5);
                    if (_sky == "neve")
                    {
                        DrawCircle(from + new Vector2(0, 2), 1.7f, Colors.White);
                    }
                    else
                    {
                        DrawLine(from, from + new Vector2(-2, 6), new Color("8fc1dd"), 2, true);
                    }
                }

                break;
        }
    }
}

internal enum Shape
{
    Pause,
    Normal,
    Fast,
    Fastest,
    Menu,
}

/// <summary>Um botão redondo só com um desenho; o nome fica na explicação e em <see cref="Node.Name"/>.</summary>
internal sealed partial class ShapeButton : Button
{
    private readonly Shape _shape;

    public ShapeButton(Shape shape, bool isToggle)
    {
        _shape = shape;
        ToggleMode = isToggle;
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = new Vector2(30, 30);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        HudStyle.MakeQuiet(this);
        foreach (var state in new[] { "pressed", "hover_pressed" })
        {
            ((StyleBoxFlat)GetThemeStylebox(state)).BgColor = MenuStyle.Gold;
        }
    }

    public override void _Draw()
    {
        var color = ButtonPressed && ToggleMode ? new Color("241910") : HudStyle.Muted;
        var c = Size / 2;
        switch (_shape)
        {
            case Shape.Pause:
                DrawRect(new Rect2(c.X - 5, c.Y - 6, 3.5f, 12), color);
                DrawRect(new Rect2(c.X + 1.5f, c.Y - 6, 3.5f, 12), color);
                break;
            case Shape.Menu:
                for (var i = -1; i <= 1; i++)
                {
                    DrawRect(new Rect2(c.X - 7, c.Y + (i * 5) - 1, 14, 2), color);
                }

                break;
            default:
                var count = _shape - Shape.Pause;
                var width = count == 1 ? 10f : count == 2 ? 8f : 6f;
                for (var i = 0; i < count; i++)
                {
                    var left = c.X - (count * width / 2) + (i * width) + 0.5f;
                    var half = count == 1 ? 6.5f : 5.5f;
                    DrawColoredPolygon([new(left, c.Y - half), new(left + width, c.Y), new(left, c.Y + half)], color);
                }

                break;
        }
    }
}

/// <summary>Um dos cinco grupos da barra de baixo: um medalhão de madeira com o desenho, e o nome embaixo.</summary>
internal sealed partial class DockButton : Button
{
    private readonly Medal _medal;
    private bool _isDrawnOpen;

    public DockButton(string name, string icon, string hint)
    {
        (Text, TooltipText, Name) = (name, hint, $"Dock_{icon}");
        (ToggleMode, FocusMode) = (true, FocusModeEnum.None);
        CustomMinimumSize = new Vector2(76, 72);
        HudStyle.Write(this, 14, HudStyle.Text, isBold: true);
        HudStyle.Outline(this);
        foreach (var state in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            AddThemeColorOverride(state, Colors.White);
        }

        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            AddThemeStyleboxOverride(state, new StyleBoxEmpty { ContentMarginTop = 53 });
        }

        _medal = new Medal(this);
        AddChild(_medal);
        _medal.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(new TextureRect
        {
            Texture = Sprites.Icon(icon),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore,
            Position = new Vector2((76 - 29) / 2f, 27 - 14.5f),
            Size = new Vector2(29, 29),
        });
        MouseEntered += _medal.QueueRedraw;
        MouseExited += _medal.QueueRedraw;
    }

    /// <summary>Um ponto claro: há algo novo lá dentro.</summary>
    public bool HasNews { get; private set; }

    public void Refresh(bool isOpen, bool hasNews)
    {
        // O clique já marca o botão antes daqui; por isso a comparação é com o que foi desenhado.
        SetPressedNoSignal(isOpen);
        if (isOpen != _isDrawnOpen || hasNews != HasNews)
        {
            (_isDrawnOpen, HasNews) = (isOpen, hasNews);
            _medal.QueueRedraw();
        }
    }

    private sealed partial class Medal : Control
    {
        private const float Radius = 25;
        private readonly DockButton _button;

        public Medal(DockButton button)
        {
            _button = button;
            ShowBehindParent = true;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw()
        {
            var center = new Vector2(Size.X / 2, 27);
            var isOpen = _button._isDrawnOpen;
            var isHovered = _button.IsHovered();
            DrawCircle(center + new Vector2(0, 2), Radius + 2.5f, new Color(0, 0, 0, 0.35f), true, -1, true);
            DrawCircle(center, Radius + 1.5f, isOpen ? new Color("ffe9b8") : MenuStyle.OldGold, true, -1, true);
            DrawCircle(center, Radius, new Color("17100a"), true, -1, true);
            var wood = isOpen ? new Color("c9a662") : isHovered ? new Color("5d4227") : new Color("3d2a1b");
            DrawCircle(center, Radius - 2, wood, true, -1, true);

            // A luz vem de cima, à esquerda, como no mundo.
            DrawCircle(center - new Vector2(3, 5), Radius - 9, wood.Lightened(0.09f), true, -1, true);
            if (_button.HasNews)
            {
                DrawCircle(center + new Vector2(18, -17), 6.5f, new Color("17100a"), true, -1, true);
                DrawCircle(center + new Vector2(18, -17), 5, HudStyle.Warning, true, -1, true);
            }
        }
    }
}
