using System;
using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A gaveta de um grupo: o nome, as páginas dele, o botão de fechar e o conteúdo, que rola quando não cabe.</summary>
internal sealed partial class Drawer : PanelContainer
{
    private const int ScrollBarWidth = 12;

    private readonly HBoxContainer _pages = new();
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly Control _content;

    public Drawer(string title, Control content)
    {
        var style = new StyleBoxFlat { BorderColor = MenuStyle.OldGold with { A = 0.6f } };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(3);
        style.SetContentMarginAll(9);
        AddThemeStyleboxOverride("panel", style);
        _content = content;
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 7);
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 12);
        var name = new Label { Text = title };
        name.AddThemeFontOverride("font", MenuStyle.TitleFont(1));
        name.AddThemeFontSizeOverride("font_size", 18);
        name.AddThemeColorOverride("font_color", MenuStyle.Gold);
        header.AddChild(name);
        header.AddChild(_pages);
        header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var close = GameHud.CreateButton("Fechar");
        close.Pressed += () => Closed?.Invoke();
        header.AddChild(close);
        column.AddChild(header);
        _scroll.AddChild(content);
        column.AddChild(_scroll);
        AddChild(column);
    }

    public event Action? Closed;

    /// <summary>Os botões das páginas do grupo ficam na gaveta que está aberta.</summary>
    public void TakePages(Control row)
    {
        if (row.GetParent() != _pages)
        {
            row.Reparent(_pages, keepGlobalTransform: false);
        }
    }

    /// <summary>Outra página começa do alto.</summary>
    public void ScrollToTop() => _scroll.ScrollVertical = 0;

    /// <param name="fills">Ocupa a altura toda, para os botões das páginas não saírem do lugar quando uma é mais curta.</param>
    public void Fit(float height, bool fills = false)
    {
        var rest = GetCombinedMinimumSize().Y - _scroll.CustomMinimumSize.Y;
        var wanted = _content.GetCombinedMinimumSize();
        var room = Mathf.Floor(Mathf.Max(80, height - rest));
        _scroll.CustomMinimumSize = new Vector2(wanted.X + (wanted.Y > room ? ScrollBarWidth : 0), fills ? room : Mathf.Min(wanted.Y, room));
        ResetSize();
    }
}
