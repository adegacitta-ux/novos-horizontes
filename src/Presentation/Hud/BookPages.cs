using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Um livro aberto: a capa de couro, as duas folhas de papel e a dobra no meio. A Crônica e o caderno moram nele.</summary>
internal sealed partial class BookPages : PanelContainer
{
    private const int EdgeLines = 3;

    /// <summary>Abaixo desta largura, as margens da folha cedem lugar ao texto.</summary>
    private const float WideBook = 860;

    private static readonly Color Leather = new("3a2415");
    private static readonly Color Sheet = new("ecdcb8");
    private static readonly Color Fold = new("8f774f");

    private readonly MarginContainer _left = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly MarginContainer _right = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Texture2D _paper = BookParts.Paper;
    private readonly GradientTexture2D _light = new()
    {
        Gradient = new Gradient
        {
            Offsets = [0f, 0.06f, 0.42f, 0.497f, 0.5f, 0.503f, 0.57f, 0.95f, 1f],
            Colors =
            [
                new("d9c69c"), new("efe1c0"), Sheet, new("bda678"), Fold, new("c9b286"), new("efe1c0"), Sheet, new("d5c196"),
            ],
        },
        Width = 512,
        Height = 1,
    };

    public BookPages()
    {
        var cover = new StyleBoxFlat
        {
            BgColor = Leather,
            BorderColor = MenuStyle.OldGold,
            ShadowColor = new Color(0, 0, 0, 0.5f),
            ShadowSize = 14,
        };
        cover.SetBorderWidthAll(1);
        cover.SetCornerRadiusAll(8);
        cover.SetContentMarginAll(11);
        AddThemeStyleboxOverride("panel", cover);

        var sheets = new Control { MouseFilter = MouseFilterEnum.Ignore, TextureRepeat = TextureRepeatEnum.Enabled };
        sheets.Draw += () => DrawSheets(sheets);
        AddChild(sheets);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 0);
        columns.AddChild(_left);
        columns.AddChild(_right);
        AddChild(columns);
        _left.AddChild(Left);
        _right.AddChild(Right);
        foreach (var page in new[] { Left, Right })
        {
            page.AddThemeConstantOverride("separation", 4);
        }

        Resized += FitMargins;
    }

    public VBoxContainer Left { get; } = new();

    public VBoxContainer Right { get; } = new();

    private void FitMargins()
    {
        var side = Size.X < WideBook ? 14 : 28;
        foreach (var (page, outer, inner) in new[] { (_left, "margin_left", "margin_right"), (_right, "margin_right", "margin_left") })
        {
            page.AddThemeConstantOverride(outer, side);
            page.AddThemeConstantOverride(inner, side + 4);
            page.AddThemeConstantOverride("margin_top", 12);
            page.AddThemeConstantOverride("margin_bottom", 8);
        }

        // As duas folhas têm sempre a mesma largura, com qualquer texto.
        var half = Mathf.Floor((Size.X - 22) / 2);
        (_left.CustomMinimumSize, _right.CustomMinimumSize) = (new Vector2(half - 1, 0), new Vector2(half - 1, 0));
    }

    private void DrawSheets(Control sheets)
    {
        var page = new Rect2(Vector2.Zero, sheets.Size);

        // As folhas de baixo aparecem na borda, e o livro parece ter muitas.
        for (var i = EdgeLines; i > 0; i--)
        {
            sheets.DrawRect(page.Grow(-EdgeLines + i), new Color("b7a174").Lightened(0.08f * i));
        }

        var top = page.Grow(-EdgeLines);
        sheets.DrawTextureRect(_light, top, false);
        sheets.DrawTextureRect(_paper, top, true);
    }
}
