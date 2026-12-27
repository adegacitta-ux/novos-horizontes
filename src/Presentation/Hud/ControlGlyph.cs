using Godot;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Parte do mouse que uma dica pede, ou a seta do mapa.</summary>
public enum Gesture
{
    Click,
    Wheel,
    DragRight,
    DragMiddle,
    Arrow,
}

/// <summary>Desenho pequeno de um gesto: um mouse com a parte certa acesa, ou a seta amarela do próximo passo.</summary>
public partial class ControlGlyph : Control
{
    private static readonly Color Ink = new("cdbf9f");
    private static readonly Color Lit = new("ecc873");
    private static readonly Color Body = new("2b2721");

    private readonly Gesture _gesture;

    public ControlGlyph(Gesture gesture)
    {
        _gesture = gesture;
        CustomMinimumSize = new Vector2(gesture is Gesture.DragRight or Gesture.DragMiddle ? 50 : 34, 44);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var middle = Size / 2;
        if (_gesture == Gesture.Arrow)
        {
            DrawRect(new Rect2(middle.X - 4, 6, 8, 16), Lit);
            DrawColoredPolygon([new(middle.X - 12, 21), new(middle.X + 12, 21), new(middle.X, 38)], Lit);
            return;
        }

        // O corpo do mouse, com os dois botões em cima.
        var body = new Rect2(middle.X - 13, 3, 26, 38);
        var shape = new StyleBoxFlat { BgColor = Body, BorderColor = Ink, AntiAliasing = true };
        shape.SetBorderWidthAll(2);
        shape.SetCornerRadiusAll(12);
        DrawStyleBox(shape, body);
        if (_gesture is Gesture.Click or Gesture.DragRight)
        {
            var isRight = _gesture == Gesture.DragRight;
            var button = new StyleBoxFlat { BgColor = Lit, AntiAliasing = true, CornerRadiusTopLeft = isRight ? 0 : 10, CornerRadiusTopRight = isRight ? 10 : 0 };
            DrawStyleBox(button, new Rect2(isRight ? middle.X + 1 : body.Position.X + 2, body.Position.Y + 2, 10, 15));
        }

        DrawLine(new Vector2(body.Position.X + 1, 20), new Vector2(body.End.X - 1, 20), Ink, 1.5f);
        DrawLine(new Vector2(middle.X, 4), new Vector2(middle.X, 20), Ink, 1.5f);
        var isWheel = _gesture is Gesture.Wheel or Gesture.DragMiddle;
        var wheel = new StyleBoxFlat { BgColor = isWheel ? Lit : Ink, AntiAliasing = true };
        wheel.SetCornerRadiusAll(3);
        DrawStyleBox(wheel, isWheel ? new Rect2(middle.X - 3.5f, 7, 7, 13) : new Rect2(middle.X - 2, 9, 4, 8));
        if (_gesture == Gesture.Wheel)
        {
            DrawColoredPolygon([new(middle.X - 5, 29), new(middle.X + 5, 29), new(middle.X, 24)], Lit);
            DrawColoredPolygon([new(middle.X - 5, 32), new(middle.X + 5, 32), new(middle.X, 37)], Lit);
        }
        else if (_gesture is Gesture.DragRight or Gesture.DragMiddle)
        {
            DrawColoredPolygon([new(7, 17), new(7, 27), new(0, 22)], Lit);
            DrawColoredPolygon([new(Size.X - 7, 17), new(Size.X - 7, 27), new(Size.X, 22)], Lit);
        }
    }
}
