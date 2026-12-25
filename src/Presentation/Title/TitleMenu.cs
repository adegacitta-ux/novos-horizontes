using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Presentation.Hud;

namespace NovosHorizontes.Presentation.Title;

/// <summary>O que a tela de abertura conta da partida mais recente, lido do próprio arquivo salvo.</summary>
/// <param name="Place">De qual salvamento se trata, como "Espaço 2".</param>
public sealed record SaveSummary(int Year, string Season, int Day, int Population, string Place, DateTime SavedAt);

/// <summary>Logotipo e itens do menu da tela de abertura. Só mostra e avisa.</summary>
public partial class TitleMenu : VBoxContainer
{
    /// <summary>A mesma largura das outras páginas, para o logotipo não andar de uma para outra.</summary>
    private const int ColumnWidth = 498;

    private readonly VBoxContainer _items = new() { Name = "Items" };
    private string? _lastChosen;

    public TitleMenu()
    {
        Name = "TitleMenu";
        CustomMinimumSize = new Vector2(ColumnWidth, 0);
        AddThemeConstantOverride("separation", 20);
        _items.AddThemeConstantOverride("separation", 3);
    }

    /// <summary>Um item ganhou o foco.</summary>
    public event Action? Selected;

    public override void _Ready()
    {
        AddChild(BuildLogo());
        AddChild(_items);
    }

    /// <summary>Se os itens aparecem; nas outras páginas da abertura fica só o logotipo.</summary>
    public void ShowItems(bool isVisible) => _items.Visible = isVisible;

    /// <summary>Monta os itens. "Continuar" só existe quando há uma partida que abre.</summary>
    public void Fill(SaveSummary? last, Action resume, IEnumerable<(string Text, bool IsEnabled, Action Chosen)> others)
    {
        foreach (var old in _items.GetChildren())
        {
            _items.RemoveChild(old);
            old.QueueFree();
        }

        if (last is not null)
        {
            AddItem("Continuar", true, resume, last);
            _items.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        }

        foreach (var (text, isEnabled, chosen) in others)
        {
            AddItem(text, isEnabled, chosen);
        }

        // Do último item a seta para baixo volta ao primeiro, e o contrário.
        var buttons = _items.GetChildren().OfType<Button>().Where(b => !b.Disabled).ToList();
        buttons[^1].FocusNeighborBottom = buttons[^1].GetPathTo(buttons[0]);
        buttons[0].FocusNeighborTop = buttons[0].GetPathTo(buttons[^1]);
    }

    /// <summary>Volta ao item de onde o jogador saiu; na abertura, ao primeiro.</summary>
    public void FocusItem()
    {
        var buttons = _items.GetChildren().OfType<Button>().Where(b => !b.Disabled).ToList();
        (buttons.Find(b => b.Text == _lastChosen) ?? buttons.FirstOrDefault())?.GrabFocus();
    }

    public void Forget() => _lastChosen = null;

    private void AddItem(string text, bool isEnabled, Action chosen, SaveSummary? about = null)
    {
        var button = new Button { Text = text, Disabled = !isEnabled };
        button.AddThemeFontOverride("font", MenuStyle.TitleFont(1));
        button.AddThemeFontSizeOverride("font_size", about is null ? 21 : 27);
        button.AddThemeColorOverride("font_color", about is null ? MenuStyle.Parchment : MenuStyle.Gold);
        foreach (var state in new[] { "font_hover_color", "font_focus_color", "font_hover_pressed_color", "font_pressed_color" })
        {
            button.AddThemeColorOverride(state, new Color("ffe3a6"));
        }

        button.AddThemeColorOverride("font_disabled_color", MenuStyle.Parchment with { A = 0.35f });
        button.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.4f));
        button.AddThemeConstantOverride("outline_size", 4);
        StyleBox style = new StyleBoxEmpty { ContentMarginTop = 7, ContentMarginBottom = 7 };
        if (about is not null)
        {
            // A placa deixa embaixo o lugar dos dados da partida.
            style = MenuStyle.Plate(0.78f, MenuStyle.OldGold);
            (style.ContentMarginTop, style.ContentMarginBottom) = (9, 58);
        }

        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            button.AddThemeStyleboxOverride(state, style);
        }

        MenuStyle.MakeSelectable(button, () => Selected?.Invoke());
        button.Pressed += () =>
        {
            _lastChosen = text;
            chosen();
        };
        if (about is not null)
        {
            button.AddChild(BuildSummary(about));
        }

        _items.AddChild(button);
    }

    private static VBoxContainer BuildSummary(SaveSummary save)
    {
        var lines = new VBoxContainer { Name = "Summary", MouseFilter = MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 1);
        lines.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        lines.GrowVertical = GrowDirection.Begin;
        lines.OffsetBottom = -10;
        var people = save.Population == 1 ? "1 habitante" : $"{save.Population} habitantes";
        AddLine($"Ano {save.Year}  ·  {save.Season}  ·  Dia {save.Day}  ·  {people}", 16, MenuStyle.Parchment);
        AddLine($"{save.Place}, {save.SavedAt:dd/MM/yyyy} às {save.SavedAt:HH:mm}", 14, MenuStyle.Parchment with { A = 0.75f });
        return lines;

        void AddLine(string text, int size, Color color)
        {
            var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            lines.AddChild(label);
        }
    }

    /// <summary>A bússola com as montanhas, o nome em duas linhas e um fio dourado.</summary>
    private static VBoxContainer BuildLogo()
    {
        var logo = new VBoxContainer { Name = "Logo", MouseFilter = MouseFilterEnum.Ignore };
        logo.AddThemeConstantOverride("separation", -8);
        logo.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://assets/title/emblem.svg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(0, 112),
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        foreach (var (text, size, spacing) in new[] { ("NOVOS", 34, 17), ("HORIZONTES", 56, 3) })
        {
            var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
            label.AddThemeFontOverride("font", MenuStyle.TitleFont(spacing));
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", MenuStyle.Gold);
            label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.55f));
            label.AddThemeConstantOverride("shadow_offset_x", 0);
            label.AddThemeConstantOverride("shadow_offset_y", 2);
            label.AddThemeConstantOverride("shadow_outline_size", 6);
            logo.AddChild(label);
        }

        logo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        logo.AddChild(MenuStyle.Rule(430));
        return logo;
    }
}
