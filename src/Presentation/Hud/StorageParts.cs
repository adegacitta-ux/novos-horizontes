using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>As peças que as quatro páginas do Armazém repetem: o título, o número grande e a linha com um rosto e uma barra.</summary>
internal static class StorageParts
{
    /// <summary>A largura de todas as páginas, para a gaveta não mudar de tamanho ao trocar.</summary>
    public const int Width = 544;

    private const int FaceSide = 34;

    public static Label Title(string text)
    {
        var title = new Label { Text = text };
        title.AddThemeFontOverride("font", MenuStyle.TitleFont(1));
        title.AddThemeFontSizeOverride("font_size", 15);
        title.AddThemeColorOverride("font_color", MenuStyle.Gold);
        return title;
    }

    /// <summary>Um texto que quebra na largura da página.</summary>
    public static Label Line(string text = "", Color? color = null, float width = Width)
    {
        var line = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(width, 0) };
        HudStyle.Write(line, 14, color ?? HudStyle.Muted);
        return line;
    }

    /// <summary>Letra miúda, para os painéis das coisas do mundo.</summary>
    public static Label Small(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", new Color("ddd6c6"));
        return label;
    }

    public static StyleBoxFlat Plate(int margin = 8)
    {
        var plate = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.26f) };
        plate.SetCornerRadiusAll(4);
        plate.SetContentMarginAll(margin);
        return plate;
    }

    /// <summary>Números grandes lado a lado, cada um com o nome embaixo.</summary>
    public static HBoxContainer Figures(params (int Value, string Name)[] figures)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        foreach (var (value, name) in figures)
        {
            var box = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            box.AddThemeStyleboxOverride("panel", Plate(5));
            var words = new VBoxContainer();
            words.AddThemeConstantOverride("separation", -4);
            var number = new Label { Text = $"{value}", HorizontalAlignment = HorizontalAlignment.Center };
            number.AddThemeFontOverride("font", MenuStyle.TitleFont());
            number.AddThemeFontSizeOverride("font_size", 23);
            number.AddThemeColorOverride("font_color", MenuStyle.Gold);
            words.AddChild(number);
            var caption = new Label { Text = name, HorizontalAlignment = HorizontalAlignment.Center };
            HudStyle.Write(caption, 14, HudStyle.Muted);
            words.AddChild(caption);
            box.AddChild(words);
            row.AddChild(box);
        }

        return row;
    }

    /// <summary>O rosto de alguém; de quem já não está, ou da caixa comum, um desenho no lugar.</summary>
    public static Control Face(Colony colony, int? personId, string icon = "people", int side = FaceSide)
    {
        if (personId is not { } id || colony.FindPerson(id) is not { } person)
        {
            var sign = Picture.Of(Sprites.Icon(icon), new Vector2(side, side - 6));
            sign.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            return sign;
        }

        var face = new Portrait(side, side + 2) { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        face.Show(colony, person);
        return face;
    }

    /// <summary>Um rosto e o que se diz dele.</summary>
    public static HBoxContainer FaceLine(Control face, string text)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(face);
        var line = Line(text, HudStyle.Text, Width - face.CustomMinimumSize.X - 10);
        line.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(line);
        return row;
    }

    /// <summary>Um desenho, o nome e a quantidade, com uma barra embaixo que compara com as outras linhas.</summary>
    public static HBoxContainer BarLine(Control picture, string name, int amount, int most, float width, Color color)
    {
        var row = new HBoxContainer { TooltipText = $"{name}: {amount}" };
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(picture);
        var room = width - picture.CustomMinimumSize.X - 8;
        var words = new VBoxContainer { CustomMinimumSize = new Vector2(room, 0), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        words.AddThemeConstantOverride("separation", 0);
        var top = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var label = new Label { Text = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        HudStyle.Write(label, 14, HudStyle.Text);
        top.AddChild(label);
        var number = new Label { Text = $"{amount}" };
        HudStyle.Write(number, 14, HudStyle.Text, isBold: true);
        top.AddChild(number);
        words.AddChild(top);
        var bar = new ColorRect
        {
            Color = color,
            CustomMinimumSize = new Vector2(Math.Max(2f, room * amount / Math.Max(1, most)), 4),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        words.AddChild(bar);
        row.AddChild(words);
        return row;
    }

    public static void Clear(Container list)
    {
        foreach (var child in list.GetChildren())
        {
            list.RemoveChild(child);
            child.QueueFree();
        }
    }
}
