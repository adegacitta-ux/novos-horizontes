using System;
using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Cores, molduras e seleção dos itens do menu, iguais na abertura e na pausa.</summary>
internal static class MenuStyle
{
    public static readonly Color Gold = new("e3c98f");
    public static readonly Color OldGold = new("a8854a");
    public static readonly Color Parchment = new("ddd2ba");
    private static readonly Color Wood = new("261b12");

    private const double GlowSeconds = 0.14;

    /// <summary>Cinzel, a letra do título, com espaço entre as letras.</summary>
    public static Font TitleFont(int spacing = 0) =>
        new FontVariation { BaseFont = GD.Load<Font>("res://assets/fonts/cinzel_600.woff2"), SpacingGlyph = spacing };

    /// <summary>Placa de madeira escura com um fio dourado.</summary>
    public static StyleBoxFlat Plate(float opacity, Color border, int margin = 14)
    {
        var style = new StyleBoxFlat { BgColor = Wood with { A = opacity }, BorderColor = border };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(2);
        style.SetContentMarginAll(margin);
        style.ShadowColor = new Color(0, 0, 0, 0.35f);
        style.ShadowSize = 8;
        return style;
    }

    /// <summary>Uma linha que some nas pontas.</summary>
    public static TextureRect Rule(float width) => new()
    {
        Texture = Fade(Gold with { A = 0f }, Gold with { A = 0.8f }, Gold with { A = 0f }),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        CustomMinimumSize = new Vector2(width, 1),
        SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>
    /// Um botão que se alcança com o teclado e com o mouse. Só um fica escolhido por vez: passar o mouse também leva o foco,
    /// e a luz dourada acende e apaga sem salto.
    /// </summary>
    public static void MakeSelectable(BaseButton button, Action selected)
    {
        button.FocusMode = Control.FocusModeEnum.All;
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        var glow = new TextureRect
        {
            Texture = Fade(Gold with { A = 0f }, Gold with { A = 0.3f }, Gold with { A = 0f }),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Modulate = Colors.Transparent,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        button.AddChild(glow);
        glow.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        // O contorno mostra a seleção também para quem não distingue bem o brilho.
        var frame = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
        var line = new StyleBoxFlat { DrawCenter = false, BorderColor = Gold };
        line.BorderWidthTop = line.BorderWidthBottom = 1;
        frame.AddThemeStyleboxOverride("panel", line);
        glow.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        button.MouseEntered += () =>
        {
            if (!button.Disabled && !button.HasFocus())
            {
                button.GrabFocus();
            }
        };
        button.FocusEntered += () =>
        {
            Light(glow, 1f);
            selected();
        };
        button.FocusExited += () => Light(glow, 0f);
    }

    private static void Light(CanvasItem glow, float level)
    {
        if (glow.IsInsideTree())
        {
            glow.CreateTween().TweenProperty(glow, "modulate", new Color(1, 1, 1, level), Motion.IsReduced ? 0 : GlowSeconds);
        }
    }

    private static GradientTexture2D Fade(Color left, Color middle, Color right) => new()
    {
        Gradient = new Gradient { Offsets = [0f, 0.5f, 1f], Colors = [left, middle, right] },
        Width = 128,
        Height = 1,
    };
}
