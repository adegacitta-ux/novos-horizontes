using System;
using System.Collections.Generic;
using Godot;

namespace NovosHorizontes.Presentation.World3D;

/// <summary>Barras de obra e de saúde do mundo em 3D, desenhadas na tela sobre o lugar de cada uma.</summary>
public partial class Signs3D : Control
{
    private static readonly Color Back = new(0.06f, 0.08f, 0.07f, 0.55f);

    private IReadOnlyList<(Vector3 At, Sign3D Sign)> _signs = [];
    private Camera3D? _camera;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Show(IReadOnlyList<(Vector3 At, Sign3D Sign)> signs, Camera3D camera)
    {
        (_signs, _camera) = (signs, camera);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_camera is null)
        {
            return;
        }

        foreach (var (at, sign) in _signs)
        {
            if (_camera.IsPositionBehind(at))
            {
                continue;
            }

            // De longe os avisos encolhem, mas continuam legíveis.
            var size = Math.Clamp(24f / _camera.Position.DistanceTo(at), 0.55f, 1.3f);
            var place = _camera.UnprojectPosition(at);
            var width = (sign.IsHealth ? 24f : 40f) * size;
            if (sign.Icon is { } icon)
            {
                var side = 18f * size;
                DrawTextureRect(icon, new Rect2(place - new Vector2(sign.Progress is null ? side / 2f : (width / 2f) + side + 3f, side / 2f), new Vector2(side, side)), false);
            }

            if (sign.Progress is { } progress)
            {
                var bar = new Rect2(place - new Vector2(width / 2f, 2.5f * size), new Vector2(width, 5f * size));
                DrawRect(bar.Grow(1.5f), Back);
                DrawRect(bar with { Size = bar.Size * new Vector2(Math.Clamp(progress, 0f, 1f), 1f) }, new Color(sign.IsHealth ? "e5533d" : "f2d15c"));
            }
        }
    }
}
