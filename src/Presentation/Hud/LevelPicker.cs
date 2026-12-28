using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Um trilho com quatro pontos, do parado ao mais urgente. O nome embaixo do ponto é o botão.</summary>
internal sealed partial class LevelPicker : HBoxContainer
{
    private const float Step = 54;
    private const float TrackY = 9;

    private readonly List<(PriorityLevel Level, Button Button)> _levels = [];
    private PriorityLevel? _chosen;

    public LevelPicker(Goal goal)
    {
        AddThemeConstantOverride("separation", 0);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foreach (var level in Enum.GetValues<PriorityLevel>())
        {
            var button = new Button
            {
                Name = $"{goal}{level}",
                Text = Texts.Name(level),
                ToggleMode = true,
                FocusMode = FocusModeEnum.None,
                CustomMinimumSize = new Vector2(Step, 0),
                MouseDefaultCursorShape = CursorShape.PointingHand,
            };
            foreach (var (state, opacity) in new[] { ("normal", 0f), ("hover", 0.14f), ("pressed", 0f), ("hover_pressed", 0.08f) })
            {
                var style = new StyleBoxFlat { BgColor = MenuStyle.Gold with { A = opacity } };
                style.SetCornerRadiusAll(3);
                (style.ContentMarginTop, style.ContentMarginBottom) = (17, 1);
                button.AddThemeStyleboxOverride(state, style);
            }

            button.Pressed += () => Chosen?.Invoke(level);
            _levels.Add((level, button));
            AddChild(button);
        }
    }

    public event Action<PriorityLevel>? Chosen;

    public void Show(PriorityLevel chosen)
    {
        foreach (var (level, button) in _levels)
        {
            button.SetPressedNoSignal(level == chosen);
        }

        if (chosen == _chosen)
        {
            return;
        }

        _chosen = chosen;
        foreach (var (level, button) in _levels)
        {
            HudStyle.Write(button, 13, HudStyle.Muted, isBold: level == chosen);
            button.AddThemeColorOverride("font_pressed_color", MenuStyle.Gold);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var points = _levels.Select(l => new Vector2(l.Button.Position.X + (l.Button.Size.X / 2), TrackY)).ToList();
        DrawLine(points[0], points[^1], new Color(0, 0, 0, 0.55f), 5);
        DrawLine(points[0], points[^1], MenuStyle.OldGold with { A = 0.5f }, 1);
        for (var i = 0; i < points.Count; i++)
        {
            var isChosen = _levels[i].Level == _chosen;
            if (isChosen)
            {
                DrawCircle(points[i], 8, new Color(0, 0, 0, 0.5f), antialiased: true);
            }

            DrawCircle(points[i], isChosen ? 6.5f : 3, isChosen ? MenuStyle.Gold : MenuStyle.OldGold, antialiased: true);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            QueueRedraw();
        }
    }
}
