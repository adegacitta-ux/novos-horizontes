using System.Collections.Generic;
using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Um botão com o desenho em cima, o nome e, embaixo, o que ele custa. Serve às obras e às ferramentas.</summary>
internal sealed partial class PictureCard : Button
{
    private const int NameHeight = 20;
    private const int CostHeight = 19;
    private const int IconSide = 15;
    private const int Margin = 5;

    private readonly HBoxContainer _cost = new() { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _tag = new() { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Right };
    private string _shown = "";

    /// <param name="extra">Espaço livre embaixo do custo, para o que cada painel acrescenta.</param>
    public PictureCard(TextureRect picture, float width, float extra = 0)
    {
        ToggleMode = false;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var top = picture.CustomMinimumSize.Y + (2 * Margin);
        CustomMinimumSize = new Vector2(width, top + NameHeight + CostHeight + Margin + extra);
        HudStyle.Write(this, 15, HudStyle.Text, isBold: true);
        AddThemeColorOverride("font_disabled_color", HudStyle.Muted);
        foreach (var (state, color, border) in new[]
        {
            ("normal", new Color(1, 1, 1, 0.05f), 0f), ("hover", new Color(1, 0.86f, 0.6f, 0.16f), 0.5f), ("pressed", new Color(1, 0.8f, 0.5f, 0.26f), 1f),
            ("hover_pressed", new Color(1, 0.8f, 0.5f, 0.32f), 1f), ("disabled", new Color(0, 0, 0, 0.22f), 0f),
        })
        {
            var style = new StyleBoxFlat { BgColor = color, BorderColor = MenuStyle.Gold with { A = border } };
            style.SetBorderWidthAll(1);
            style.SetCornerRadiusAll(3);
            (style.ContentMarginLeft, style.ContentMarginRight, style.ContentMarginTop, style.ContentMarginBottom) = (3, 3, top, CostHeight + Margin + extra);
            AddThemeStyleboxOverride(state, style);
        }

        Picture = picture;
        AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (picture.OffsetTop, picture.OffsetBottom) = (Margin, top - Margin);
        _cost.AddThemeConstantOverride("separation", 3);
        AddChild(_cost);
        _cost.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (_cost.OffsetTop, _cost.OffsetBottom) = (top + NameHeight, top + NameHeight + CostHeight);
        HudStyle.Write(_tag, 14, MenuStyle.Gold, isBold: true);
        HudStyle.Outline(_tag);
        AddChild(_tag);
        _tag.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (_tag.OffsetTop, _tag.OffsetRight) = (2, -6);
    }

    public TextureRect Picture { get; }

    /// <summary>Uma palavra ou um número curto no canto.</summary>
    public string Tag
    {
        set => _tag.Text = value;
    }

    /// <summary>O preço em desenhos e números. O que falta leva um sinal, além da cor.</summary>
    public void ShowCost(IReadOnlyList<(string Icon, int Amount, bool IsShort)> cost)
    {
        var shown = string.Join("|", cost);
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        foreach (var child in _cost.GetChildren())
        {
            _cost.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var (icon, amount, isShort) in cost)
        {
            _cost.AddChild(Hud.Picture.Of(Sprites.Icon(icon), new Vector2(IconSide, IconSide)));
            var number = new Label { Text = (isShort ? "!" : "") + amount, MouseFilter = MouseFilterEnum.Ignore };
            HudStyle.Write(number, 14, isShort ? HudStyle.Warning : HudStyle.Text, isBold: isShort);
            _cost.AddChild(number);
        }
    }

    /// <summary>O que não dá para fazer agora fica apagado, mas ainda se reconhece.</summary>
    public void SetReady(bool isReady)
    {
        Disabled = !isReady;
        Picture.Modulate = isReady ? Colors.White : new Color(1, 1, 1, 0.55f);
    }
}
