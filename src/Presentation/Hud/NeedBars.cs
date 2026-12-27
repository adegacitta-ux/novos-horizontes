using System;
using System.Collections.Generic;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>Saúde, fôlego e cada necessidade que já começou, em barras com nome.</summary>
internal sealed partial class NeedBars : HBoxContainer
{
    /// <summary>O nome da barra, sem o sinal de falta.</summary>
    private const string NameMeta = "nome";

    private readonly Dictionary<NeedKind, ProgressBar> _needs = [];
    private readonly ProgressBar _health;
    private readonly ProgressBar _energy;
    private readonly float _width;

    public NeedBars(float width)
    {
        _width = width;
        _health = Add("Saúde");
        _energy = Add("Fôlego");
        foreach (var kind in Enum.GetValues<NeedKind>())
        {
            _needs[kind] = Add(Texts.Name(kind));
        }
    }

    public void Refresh(Colony colony, Person person)
    {
        Set(_health, person.Health);
        Set(_energy, person.Energy);
        foreach (var (kind, bar) in _needs)
        {
            // Um desafio só aparece depois de começar.
            bar.GetParent<Control>().Visible = colony.IsNeedActive(kind);
            Set(bar, person.GetNeed(kind).Value);
        }
    }

    private ProgressBar Add(string text)
    {
        var label = new Label();
        HudStyle.Write(label, 12, HudStyle.Text);
        label.SetMeta(NameMeta, text);
        var bar = new ProgressBar
        {
            MaxValue = GameRules.Full,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(_width, 4),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.16f) });
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Signals.Good });
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 0);
        column.AddChild(label);
        column.AddChild(bar);
        AddChild(column);
        return bar;
    }

    /// <summary>A cor e, no nome da barra, um ou dois sinais dizem quando falta.</summary>
    private static void Set(ProgressBar bar, int value)
    {
        bar.Value = value;
        var (color, sign) = value < GameRules.Full / 5 ? (Signals.Critical, " !!") : value < GameRules.Full / 2 ? (Signals.Low, " !") : (Signals.Good, "");
        ((StyleBoxFlat)bar.GetThemeStylebox("fill")).BgColor = color;
        var label = bar.GetParent().GetChild<Label>(0);
        label.Text = label.GetMeta(NameMeta).AsString() + sign;
        label.Modulate = new Color(1, 1, 1, sign == "" ? 0.7f : 1f);
    }
}
