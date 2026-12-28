using System;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>A prateleira de um recurso: a pilha cresce com o estoque, e embaixo ficam o nome e a quantidade.</summary>
internal sealed partial class StockShelf : Button
{
    public const int Wide = 105;
    private const int PileHeight = 66;
    private const int Side = 32;
    private const int PerRow = 4;
    private const int Rows = 3;

    private readonly Texture2D _picture;
    private readonly Label _amount = new() { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
    private int _pieces;

    public StockShelf(ResourceKind resource)
    {
        ToggleMode = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        CustomMinimumSize = new Vector2(Wide, PileHeight + 48);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Text = Texts.Name(resource);
        _picture = Picture.TextureOf(resource);
        HudStyle.Write(this, 15, HudStyle.Text);
        foreach (var (state, opacity) in new[] { ("normal", 0f), ("hover", 0.10f), ("pressed", 0.18f), ("hover_pressed", 0.24f) })
        {
            var style = new StyleBoxFlat { BgColor = MenuStyle.Gold with { A = opacity } };
            style.SetCornerRadiusAll(4);
            (style.ContentMarginTop, style.ContentMarginBottom) = (PileHeight + 8, 20);
            AddThemeStyleboxOverride(state, style);
        }

        AddChild(_amount);
        _amount.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (_amount.OffsetTop, _amount.OffsetBottom) = (-23, -1);
    }

    /// <param name="isShort">Está acabando: ganha sinal, além da cor.</param>
    public void Refresh(int amount, int capacity, bool isShort)
    {
        _amount.Text = isShort ? $"! {amount}" : $"{amount}";
        HudStyle.Write(_amount, 17, isShort ? HudStyle.Warning : MenuStyle.Gold, isBold: true);
        TooltipText = $"{Text}: {amount} de {capacity}";
        var pieces = amount == 0 ? 0 : Math.Clamp((int)Math.Ceiling((double)PerRow * Rows * amount / Math.Max(1, capacity)), 1, PerRow * Rows);
        if (pieces != _pieces)
        {
            _pieces = pieces;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        // De cima para baixo, para cada peça se apoiar na de baixo.
        for (var row = Rows - 1; row >= 0; row--)
        {
            var count = Math.Clamp(_pieces - (row * PerRow), 0, PerRow);
            var step = (Wide - 12f - Side) / (PerRow - 1);
            var left = (Wide - Side - (step * (count - 1))) / 2;
            for (var i = 0; i < count; i++)
            {
                DrawTextureRect(_picture, new Rect2(left + (i * step), PileHeight - Side + 3 - (row * 16), Side, Side), false);
            }
        }

        var plank = new Color("7a5533");
        DrawRect(new Rect2(4, PileHeight, Wide - 8, 6), ButtonPressed ? MenuStyle.Gold : plank);
        DrawRect(new Rect2(4, PileHeight + 4, Wide - 8, 2), new Color(0, 0, 0, 0.35f));
    }
}
