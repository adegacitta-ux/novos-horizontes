using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NovosHorizontes.Domain.Rules;
using NovosHorizontes.Domain.Survival;

namespace NovosHorizontes.Presentation.Hud;

/// <summary>
/// A vila na noite mais fria: cada pessoa como está vestida, a lenha e a comida. Fica embaixo, para o fogo e as
/// barracas aparecerem acima, e só tem perguntas quando falta alguma coisa.
/// </summary>
public sealed partial class ColdNightPanel : VBoxContainer
{
    private const float FigureHeight = 92;
    private static readonly Color Lacking = new("e59a72");

    private readonly HFlowContainer _people = new() { Alignment = FlowContainer.AlignmentMode.Center };
    private readonly HFlowContainer _stores = new() { Alignment = FlowContainer.AlignmentMode.Center };
    private readonly HFlowContainer _buttons = new() { Alignment = FlowContainer.AlignmentMode.Center };
    private readonly Label _title = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _when = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _question = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        HorizontalAlignment = HorizontalAlignment.Center,
        CustomMinimumSize = new Vector2(770, 0),
    };

    public ColdNightPanel()
    {
        AddThemeConstantOverride("separation", 7);
        _title.AddThemeFontOverride("font", MenuStyle.TitleFont(1));
        _title.AddThemeFontSizeOverride("font_size", 19);
        _title.AddThemeColorOverride("font_color", MenuStyle.Gold);
        HudStyle.Write(_when, 15, HudStyle.Muted);
        HudStyle.Write(_question, 16, HudStyle.Text);
        _buttons.AddThemeConstantOverride("h_separation", 10);
        _buttons.AddThemeConstantOverride("v_separation", 8);
        _people.AddThemeConstantOverride("h_separation", 12);
        _stores.AddThemeConstantOverride("h_separation", 26);
        foreach (var part in new Control[] { _title, _when, _people, _stores, _question, _buttons })
        {
            AddChild(part);
        }
    }

    /// <summary>As respostas à vista, na ordem.</summary>
    public IEnumerable<Button> Answers => _buttons.GetChildren().OfType<Button>();

    /// <param name="lookOf">Folha de desenho de cada pessoa.</param>
    public void Open(Colony colony, ColdNight night, Func<Person, int> lookOf, IEnumerable<(string Text, Action Action)> answers)
    {
        Clear();
        var title = Texts.ColdNightTitle(colony);
        var cut = title.IndexOf(" · ", StringComparison.Ordinal);
        (_title.Text, _when.Text) = (title[..cut], title[(cut + 3)..]);
        foreach (var person in colony.People.Where(p => p.IsAlive))
        {
            _people.AddChild(CreatePerson(colony, night, person, lookOf(person)));
        }

        AddStore(ResourceKind.Wood, Texts.ColdNightWood(night), night.IsWoodShort);
        AddStore(ResourceKind.Food, Texts.ColdNightFood(night), night.IsFoodShort);
        _question.Text = Texts.ColdNightQuestion(colony, night) ?? "";
        _question.Visible = _question.Text != "";
        foreach (var (text, action) in answers)
        {
            var button = GameHud.CreateAnswer(text);
            button.Pressed += action;
            _buttons.AddChild(button);
        }
    }

    public void Clear()
    {
        foreach (var row in new[] { _people, _stores, _buttons })
        {
            foreach (var child in row.GetChildren())
            {
                row.RemoveChild(child);
                child.QueueFree();
            }
        }
    }

    private void AddStore(ResourceKind resource, string text, bool isShort)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(new TextureRect
        {
            Texture = Sprites.Icon(resource),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(16, 16),
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        row.AddChild(CreateLabel(text, isShort, 15));
        _stores.AddChild(row);
    }

    private static VBoxContainer CreatePerson(Colony colony, ColdNight night, Person person, int look)
    {
        var box = new VBoxContainer { Name = $"Cold{person.Id}", CustomMinimumSize = new Vector2(108, 0) };
        box.AddThemeConstantOverride("separation", 1);
        var hasCoat = !night.WithoutCoat.Contains(person.Id);
        box.AddChild(new TextureRect
        {
            Texture = new AtlasTexture
            {
                Atlas = Sprites.Get($"people_{look}").Texture,
                Region = Sprites.PersonFrame("people", "stand", hasCoat, isBack: false).Region,
            },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(0, FigureHeight),
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        box.AddChild(CreateLabel(person.Name, false, 15));
        box.AddChild(CreateLabel(hasCoat ? "roupa de pele" : "sem roupa de pele", !hasCoat, 13));
        if (Texts.FrailtyOf(colony, night, person) is { } frailty)
        {
            box.AddChild(CreateLabel(frailty, true, 13));
        }

        return box;
    }

    private static Label CreateLabel(string text, bool isBad, int size)
    {
        var label = new Label { Text = isBad ? $"! {text}" : text, HorizontalAlignment = HorizontalAlignment.Center };
        HudStyle.Write(label, size, isBad ? Lacking : HudStyle.Text, isBad);

        return label;
    }
}
